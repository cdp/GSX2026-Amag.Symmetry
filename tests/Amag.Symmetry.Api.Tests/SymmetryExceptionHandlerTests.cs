using System.ServiceModel;
using System.Text.Json;
using Amag.Symmetry.Api.ErrorHandling;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Amag.Symmetry.Api.Tests;

public class SymmetryExceptionHandlerTests
{
    private static SymmetryExceptionHandler CreateHandler() =>
        new(NullLogger<SymmetryExceptionHandler>.Instance);

    private static DefaultHttpContext CreateContext(string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<ProblemDetails?> ReadProblemDetails(DefaultHttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(context.Response.Body);
        var json = await reader.ReadToEndAsync();
        return JsonSerializer.Deserialize<ProblemDetails>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }

    [Fact]
    public async Task FaultException_OnAuthPath_MapsTo401()
    {
        var handler = CreateHandler();
        var context = CreateContext("/api/health/auth");

        var handled = await handler.TryHandleAsync(context, new FaultException("bad credentials"), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        var problem = await ReadProblemDetails(context);
        Assert.Equal("Symmetry login failed", problem?.Title);
    }

    [Fact]
    public async Task FaultException_OnOtherPath_MapsTo502()
    {
        var handler = CreateHandler();
        var context = CreateContext("/api/devices");

        var handled = await handler.TryHandleAsync(context, new FaultException("some other fault"), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status502BadGateway, context.Response.StatusCode);
    }

    [Fact]
    public async Task TimeoutException_MapsTo504()
    {
        var handler = CreateHandler();
        var context = CreateContext("/api/devices");

        var handled = await handler.TryHandleAsync(context, new TimeoutException(), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status504GatewayTimeout, context.Response.StatusCode);
    }

    [Fact]
    public async Task CommunicationException_MapsTo503()
    {
        var handler = CreateHandler();
        var context = CreateContext("/api/devices");

        var handled = await handler.TryHandleAsync(context, new CommunicationException(), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.Response.StatusCode);
    }

    [Fact]
    public async Task UnrecognizedException_IsNotHandled()
    {
        var handler = CreateHandler();
        var context = CreateContext("/api/devices");

        var handled = await handler.TryHandleAsync(context, new InvalidOperationException("unexpected"), CancellationToken.None);

        Assert.False(handled);
    }
}
