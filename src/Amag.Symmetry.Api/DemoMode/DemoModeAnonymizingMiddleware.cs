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
    // Cardholder search is the one endpoint whose free-text input can legitimately BE a value
    // this same anonymizer already handed out in an earlier response - e.g. "look up the
    // cardholder with card number 384021", where 384021 is itself a fake number the model saw
    // from a prior activity/alarm query. Every other endpoint takes a real numeric ID (never
    // anonymized in the first place - see DemoModeAnonymizer's field inventory), so only this
    // path needs request-side translation.
    private static readonly HashSet<string> CardHolderSearchPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/api/cardholders/search",
        "/api/cardholders/search/document",
    };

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

        await UnscrubCardHolderSearchRequestAsync(context, anonymizer);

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

    /// <summary>
    /// Rewrites Arguments[0] of a cardholder-search request body in place, if it's a fake value
    /// this anonymizer previously issued for the given SearchMethod's field type. No-ops (leaves
    /// the request untouched) for any path outside CardHolderSearchPaths, any body that isn't
    /// valid JSON, or any value that isn't a recognized fake - all of those fall through to AMAG
    /// exactly as if demo mode were off, rather than failing the request.
    /// </summary>
    private static async Task UnscrubCardHolderSearchRequestAsync(HttpContext context, IDemoModeAnonymizer anonymizer)
    {
        // NOT gated on ContentLength - confirmed live that Amag.Symmetry.Web's HttpClient posts
        // this endpoint without a Content-Length header, so a null/0 check here silently skipped
        // every real call from the Web app while still passing raw curl tests that set the header
        // explicitly. An empty or non-JSON body is already handled safely below (JsonNode.Parse
        // returns null/throws on empty input, caught by the pattern-match failing).
        if (context.Request.Method != HttpMethods.Post
            || !CardHolderSearchPaths.Contains(context.Request.Path.Value ?? string.Empty))
        {
            return;
        }

        context.Request.EnableBuffering();
        string bodyText;
        using (var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true))
        {
            bodyText = await reader.ReadToEndAsync();
        }

        context.Request.Body.Position = 0;

        if (string.IsNullOrEmpty(bodyText) || JsonNode.Parse(bodyText) is not JsonObject root)
        {
            return;
        }

        // Case-insensitive property lookup - confirmed live the two known callers use different
        // casing: SymmetryMcpClient (and curl/anything posting the C# record shape verbatim)
        // sends PascalCase ("SearchMethod"/"Arguments"), but Amag.Symmetry.Web's HttpClient
        // serializes the exact same CardHolderSearchRequest record as camelCase
        // ("searchMethod"/"arguments") - some ASP.NET Core web-default JSON option is apparently
        // reaching its client-side System.Net.Http.Json calls too. An exact-case match here
        // silently no-op'd on every real request from the Web app while still passing curl tests
        // that used PascalCase by hand.
        var searchMethodNode = GetPropertyCaseInsensitive(root, "SearchMethod");
        var fieldType = searchMethodNode?.GetValue<string>()?.ToUpperInvariant() switch
        {
            "SEARCH_BY_LF_LASTNAME" => DemoSearchFieldType.LastName,
            "SEARCH_BY_LF_CARDNUMBER" => DemoSearchFieldType.CardNumber,
            "SEARCH_BY_LF_EMPLOYEEREF" => DemoSearchFieldType.EmployeeReference,
            _ => (DemoSearchFieldType?)null,
        };

        if (fieldType is null
            || GetPropertyCaseInsensitive(root, "Arguments") is not JsonArray { Count: > 0 } arguments
            || arguments[0] is not JsonValue firstArg
            || !firstArg.TryGetValue<string>(out var searchText))
        {
            return;
        }

        var realValue = anonymizer.UnscrubSearchValue(fieldType.Value, searchText);
        if (realValue == searchText)
        {
            return;
        }

        arguments[0] = realValue;
        var rewritten = Encoding.UTF8.GetBytes(root.ToJsonString());
        context.Request.Body = new MemoryStream(rewritten);
        context.Request.ContentLength = rewritten.Length;
    }

    private static JsonNode? GetPropertyCaseInsensitive(JsonObject obj, string propertyName) =>
        obj.FirstOrDefault(kv => string.Equals(kv.Key, propertyName, StringComparison.OrdinalIgnoreCase)).Value;
}
