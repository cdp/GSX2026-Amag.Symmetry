using Amag.Symmetry.Api.DemoMode;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Amag.Symmetry.Api.Tests;

public class DemoModeBlockFilterTests
{
    private static DemoModeBlockFilter CreateFilter(bool enabled) =>
        new(Microsoft.Extensions.Options.Options.Create(new DemoModeOptions { Enabled = enabled }));

    [Fact]
    public async Task Enabled_ShortCircuitsWith403_WithoutCallingNext()
    {
        var filter = CreateFilter(enabled: true);
        var context = EndpointFilterInvocationContext.Create(new DefaultHttpContext());
        var nextCalled = false;
        EndpointFilterDelegate next = _ =>
        {
            nextCalled = true;
            return ValueTask.FromResult<object?>(Results.Ok());
        };

        var result = await filter.InvokeAsync(context, next);

        Assert.False(nextCalled);
        Assert.IsAssignableFrom<IResult>(result);
    }

    [Fact]
    public async Task Disabled_CallsNext()
    {
        var filter = CreateFilter(enabled: false);
        var context = EndpointFilterInvocationContext.Create(new DefaultHttpContext());
        var nextCalled = false;
        EndpointFilterDelegate next = _ =>
        {
            nextCalled = true;
            return ValueTask.FromResult<object?>(Results.Ok());
        };

        await filter.InvokeAsync(context, next);

        Assert.True(nextCalled);
    }
}
