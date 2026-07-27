using Amag.Symmetry.Api.DemoMode;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Xunit;

namespace Amag.Symmetry.Api.Tests;

public class DemoModeAnonymizingMiddlewareTests
{
    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static IOptions<DemoModeOptions> Options(bool enabled) =>
        Microsoft.Extensions.Options.Options.Create(new DemoModeOptions { Enabled = enabled });

    private static async Task<string> ReadBody(HttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(context.Response.Body);
        return await reader.ReadToEndAsync();
    }

    [Fact]
    public async Task Disabled_PassesThroughUnchanged_WithoutBuffering()
    {
        var context = CreateContext();
        var originalBody = context.Response.Body;
        var middleware = new DemoModeAnonymizingMiddleware(async ctx =>
        {
            // If demo mode is truly a no-op when disabled, the delegate should see the ORIGINAL
            // stream, not a buffer swapped in by the middleware.
            Assert.Same(originalBody, ctx.Response.Body);
            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsync("""{"firstName":"Aaron"}""");
        });

        await middleware.InvokeAsync(context, Options(enabled: false), new DemoModeAnonymizer());

        Assert.Equal("""{"firstName":"Aaron"}""", await ReadBody(context));
    }

    [Fact]
    public async Task Enabled_JsonBody_IsScrubbed()
    {
        var context = CreateContext();
        var middleware = new DemoModeAnonymizingMiddleware(async ctx =>
        {
            ctx.Response.ContentType = "application/json; charset=utf-8";
            await ctx.Response.WriteAsync("""{"firstName":"Aaron","lastName":"Smith"}""");
        });

        await middleware.InvokeAsync(context, Options(enabled: true), new DemoModeAnonymizer());

        var body = await ReadBody(context);
        Assert.DoesNotContain("Aaron", body);
        Assert.DoesNotContain("Smith", body);
    }

    [Fact]
    public async Task Enabled_NonJsonContentType_PassesThroughUnchanged()
    {
        var context = CreateContext();
        var middleware = new DemoModeAnonymizingMiddleware(async ctx =>
        {
            ctx.Response.ContentType = "application/problem+json";
            await ctx.Response.WriteAsync("""{"title":"Confirmation required"}""");
        });

        await middleware.InvokeAsync(context, Options(enabled: true), new DemoModeAnonymizer());

        Assert.Equal("""{"title":"Confirmation required"}""", await ReadBody(context));
    }

    [Fact]
    public async Task Enabled_EmptyBody_DoesNotThrow()
    {
        var context = CreateContext();
        var middleware = new DemoModeAnonymizingMiddleware(ctx =>
        {
            ctx.Response.ContentType = "application/json";
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context, Options(enabled: true), new DemoModeAnonymizer());

        Assert.Equal(string.Empty, await ReadBody(context));
    }

    [Fact]
    public async Task Enabled_DownstreamThrows_ResponseBodyIsRestoredBeforePropagating()
    {
        var context = CreateContext();
        var originalBody = context.Response.Body;
        var middleware = new DemoModeAnonymizingMiddleware(_ => throw new InvalidOperationException("simulated SOAP fault"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            middleware.InvokeAsync(context, Options(enabled: true), new DemoModeAnonymizer()));

        // The exception-handler middleware "above" this one in the real pipeline needs
        // Response.Body pointed at the real stream to write its ProblemDetails - if this
        // assertion fails, that write would silently vanish into an orphaned buffer instead.
        Assert.Same(originalBody, context.Response.Body);
    }
}
