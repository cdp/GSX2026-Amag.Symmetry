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
        var client = string.IsNullOrWhiteSpace(_options.EndpointUrl)
            ? new SMSXMLWebServiceClient()
            : new SMSXMLWebServiceClient(
                SMSXMLWebServiceClient.EndpointConfiguration.WSHttpBinding_ISMSXMLWebService,
                _options.EndpointUrl);

        var (username, password) = _credentialsProvider.GetCredentials();
        client.ClientCredentials.UserName.UserName = username;
        client.ClientCredentials.UserName.Password = password;
        return client;
    }
}
