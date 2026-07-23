namespace Amag.Symmetry.Client;

public sealed class SymmetryClientOptions
{
    public const string SectionName = "Amag:Symmetry";

    /// <summary>
    /// Overrides the smsXMLWebService endpoint baked into the generated client.
    /// Leave null to use the default endpoint from the WSDL used to generate the client.
    /// </summary>
    public string? EndpointUrl { get; set; }

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
