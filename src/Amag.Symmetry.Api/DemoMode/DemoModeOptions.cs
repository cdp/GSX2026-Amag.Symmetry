namespace Amag.Symmetry.Api.DemoMode;

/// <summary>
/// Startup-time-only flag - not runtime-changeable by design. When enabled, every read response
/// has PII scrubbed (see DemoModeAnonymizer) and every mutating endpoint is hard-blocked
/// regardless of ?confirm=true, so demos never show real cardholder data or write to AMAG.
/// </summary>
public sealed class DemoModeOptions
{
    public const string SectionName = "DemoMode";

    public bool Enabled { get; set; }
}
