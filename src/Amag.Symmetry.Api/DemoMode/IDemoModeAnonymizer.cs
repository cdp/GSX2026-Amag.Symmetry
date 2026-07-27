using System.Text.Json.Nodes;

namespace Amag.Symmetry.Api.DemoMode;

public interface IDemoModeAnonymizer
{
    /// <summary>Recursively scrubs known PII field names in place. Root may be a JSON object or array.</summary>
    void Scrub(JsonNode? root);
}
