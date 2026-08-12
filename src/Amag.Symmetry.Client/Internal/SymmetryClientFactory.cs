using Amag.Symmetry.Client.Generated;
using Microsoft.Extensions.Options;

namespace Amag.Symmetry.Client.Internal;

internal sealed class SymmetryClientFactory : ISymmetryChannelFactory
{
    private readonly SymmetryClientOptions _options;
    private readonly ISymmetryCredentialsProvider _credentialsProvider;

    public SymmetryClientFactory(IOptions<SymmetryClientOptions> options, ISymmetryCredentialsProvider credentialsProvider)
    {
        _options = options.Value;
        _credentialsProvider = credentialsProvider;
    }

    public ISymmetryChannel Create()
    {
        // Deliberately no fallback to SMSXMLWebServiceClient()'s parameterless constructor -
        // the generated client's default endpoint is whatever real server URL was live when
        // dotnet-svcutil generated it from the WSDL. Falling back to that silently would mean
        // an unconfigured deployment talks to that specific real production system instead of
        // failing loudly. EndpointUrl must be explicitly configured, every time.
        if (string.IsNullOrWhiteSpace(_options.EndpointUrl))
        {
            throw new InvalidOperationException(
                "SymmetryClientOptions.EndpointUrl is not configured. Set it explicitly (e.g. " +
                "via appsettings/user-secrets/environment) before creating a Symmetry client - " +
                "there is no safe default, since the generated client's own built-in endpoint " +
                "points at whatever real AMAG server was live when it was generated from the WSDL.");
        }

        var client = new SMSXMLWebServiceClient(
            SMSXMLWebServiceClient.EndpointConfiguration.WSHttpBinding_ISMSXMLWebService,
            _options.EndpointUrl);

        var (username, password) = _credentialsProvider.GetCredentials();
        client.ClientCredentials.UserName.UserName = username;
        client.ClientCredentials.UserName.Password = password;
        return client;
    }
}
