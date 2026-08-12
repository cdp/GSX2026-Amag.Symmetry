using System.Text.Json.Nodes;

namespace Amag.Symmetry.Api.DemoMode;

/// <summary>
/// The AMAG search methods that take a free-text value which may itself be a fake value this
/// anonymizer previously handed out (e.g. a fake last name from an earlier activity query) - see
/// IDemoModeAnonymizer.UnscrubSearchValue.
/// </summary>
public enum DemoSearchFieldType
{
    LastName,
    CardNumber,
    EmployeeReference,
}

public interface IDemoModeAnonymizer
{
    /// <summary>Recursively scrubs known PII field names in place. Root may be a JSON object or array.</summary>
    void Scrub(JsonNode? root);

    /// <summary>
    /// Reverses a fake search value (last name, card number, or employee reference) back to the
    /// real value it was generated from, if this process previously issued it via Scrub. Returns
    /// the input unchanged if it isn't a recognized fake value - the caller should proceed with it
    /// as-is (e.g. it's a real value someone typed directly, or demo mode wasn't on when it was
    /// first seen), never treat an unrecognized value as an error.
    /// </summary>
    string UnscrubSearchValue(DemoSearchFieldType fieldType, string value);
}
