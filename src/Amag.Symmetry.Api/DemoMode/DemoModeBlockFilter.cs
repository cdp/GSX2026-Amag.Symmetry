using Microsoft.Extensions.Options;

namespace Amag.Symmetry.Api.DemoMode;

/// <summary>
/// Hard-blocks a mutating endpoint when demo mode is enabled, regardless of ?confirm=true -
/// short-circuits before next(context) runs, so AMAG is never called. Attached before
/// RequireConfirmationFilter on every mutating route so a demo caller gets an unambiguous
/// "blocked: demo mode" response instead of a misleading "retry with ?confirm=true" that would
/// just fail again anyway. See DemoModeBlockedAlarmMutationClient/AccessManagementClient/
/// DeviceCommandClient for the structural DI-level backstop behind this filter.
/// </summary>
public sealed class DemoModeBlockFilter : IEndpointFilter
{
    private readonly IOptions<DemoModeOptions> _options;

    public DemoModeBlockFilter(IOptions<DemoModeOptions> options)
    {
        _options = options;
    }

    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (_options.Value.Enabled)
        {
            return ValueTask.FromResult<object?>(Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Demo mode active",
                detail: "Mutating actions are disabled while demo mode is enabled - AMAG is never called."));
        }

        return next(context);
    }
}
