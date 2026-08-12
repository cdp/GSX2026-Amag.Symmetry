namespace Amag.Symmetry.Client;

public sealed class SymmetryClientOptions
{
    public const string SectionName = "Amag:Symmetry";

    /// <summary>
    /// The smsXMLWebService endpoint to connect to. Required - <see cref="Internal.SymmetryClientFactory"/>
    /// throws if this is unset rather than silently falling back to the generated client's own
    /// built-in default endpoint (whatever real server was live when it was generated from the WSDL).
    /// </summary>
    public string? EndpointUrl { get; set; }

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
