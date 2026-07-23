namespace Amag.Symmetry.Api.ErrorHandling;

/// <summary>
/// Blocks a state-changing endpoint unless the caller explicitly opts in via ?confirm=true.
/// This is a structural safety rail for a live production access-control system - it must
/// never be silently removed or defaulted to true.
/// </summary>
public sealed class RequireConfirmationFilter : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var confirmed = bool.TryParse(context.HttpContext.Request.Query["confirm"], out var value) && value;
        if (!confirmed)
        {
            return ValueTask.FromResult<object?>(Results.Problem(
                statusCode: StatusCodes.Status428PreconditionRequired,
                title: "Confirmation required",
                detail: "This action changes state on a live production Symmetry system. Retry with ?confirm=true to proceed."));
        }

        return next(context);
    }
}
