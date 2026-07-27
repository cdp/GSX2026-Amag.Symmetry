using System.ServiceModel;
using Amag.Symmetry.Api.DemoMode;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Amag.Symmetry.Api.ErrorHandling;

/// <summary>
/// Maps SOAP/WCF exceptions from the Symmetry facade to ProblemDetails responses.
/// Faults are upstream-system errors (502), not this API's fault, unless the
/// fault occurs on the auth-check endpoint, which maps to 401.
/// </summary>
public sealed class SymmetryExceptionHandler : IExceptionHandler
{
    private readonly ILogger<SymmetryExceptionHandler> _logger;

    public SymmetryExceptionHandler(ILogger<SymmetryExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            // Should never actually fire - DemoModeBlockFilter catches every mutating request
            // first. This is only the structural backstop for a future endpoint that forgets it.
            DemoModeMutationBlockedException =>
                (StatusCodes.Status403Forbidden, "Demo mode active"),
            FaultException when httpContext.Request.Path.StartsWithSegments("/api/health/auth") =>
                (StatusCodes.Status401Unauthorized, "Symmetry login failed"),
            FaultException =>
                (StatusCodes.Status502BadGateway, "Symmetry returned a SOAP fault"),
            TimeoutException =>
                (StatusCodes.Status504GatewayTimeout, "Symmetry did not respond in time"),
            CommunicationException =>
                (StatusCodes.Status503ServiceUnavailable, "Could not reach the Symmetry server"),
            _ => (0, string.Empty),
        };

        if (status == 0)
        {
            return false;
        }

        _logger.LogError(exception, "Symmetry call failed with {Title}", title);

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = exception.Message,
        }, cancellationToken);

        return true;
    }
}
