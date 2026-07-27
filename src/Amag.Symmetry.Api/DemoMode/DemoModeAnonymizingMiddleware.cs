using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Amag.Symmetry.Api.DemoMode;

/// <summary>
/// Registered immediately after app.UseExceptionHandler() so it wraps every response, including
/// error bodies (which pass through untouched, see below). No-ops entirely (no buffering at all)
/// when demo mode is disabled, so normal operation has zero overhead from this.
///
/// The response Body is swapped for a buffer BEFORE calling next(), then restored in a
/// try/finally - not just on the happy path. If the downstream call throws, the exception
/// propagates through this middleware to app.UseExceptionHandler() above it, which writes a
/// ProblemDetails response directly to context.Response.Body; if that restoration didn't happen
/// first, that write would go into an orphaned buffer nobody ever flushes to the client instead
/// of reaching the caller.
/// </summary>
public sealed class DemoModeAnonymizingMiddleware
{
    private readonly RequestDelegate _next;

    public DemoModeAnonymizingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IOptions<DemoModeOptions> options, IDemoModeAnonymizer anonymizer)
    {
        if (!options.Value.Enabled)
        {
            await _next(context);
            return;
        }

        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);
        }
        finally
        {
            context.Response.Body = originalBody;
        }

        buffer.Seek(0, SeekOrigin.Begin);

        // Exact match, not StartsWith: application/problem+json (error responses from
        // SymmetryExceptionHandler/RequireConfirmationFilter/etc.) is deliberately excluded, and
        // an exact check is more robust against a "; charset=utf-8" suffix than StartsWith.
        var isJson = MediaTypeHeaderValue.TryParse(context.Response.ContentType, out var mediaType)
            && mediaType.MediaType == "application/json";

        if (!isJson || buffer.Length == 0)
        {
            await buffer.CopyToAsync(originalBody);
            return;
        }

        var root = JsonNode.Parse(buffer); // JsonNode.Parse("null") returns a C# null, not a node
        if (root is null)
        {
            buffer.Seek(0, SeekOrigin.Begin);
            await buffer.CopyToAsync(originalBody);
            return;
        }

        anonymizer.Scrub(root);
        var scrubbedBytes = Encoding.UTF8.GetBytes(root.ToJsonString());

        // The scrubbed body is a different length than the original (fake values, nulled image
        // blobs) - don't try to compute a new Content-Length, just clear it and let Kestrel chunk.
        context.Response.Headers.ContentLength = null;
        await originalBody.WriteAsync(scrubbedBytes);
    }
}
