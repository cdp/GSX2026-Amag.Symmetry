using Amag.Symmetry.Client.Generated;
using Microsoft.Extensions.Options;

namespace Amag.Symmetry.Client.Internal;

internal sealed class SymmetryClientFactory : ISymmetryChannelFactory
{
    private readonly SymmetryClientOptions _options;

    public SymmetryClientFactory(IOptions<SymmetryClientOptions> options)
    {
        _options = options.Value;
    }

    public ISymmetryChannel Create()
    {
        var client = string.IsNullOrWhiteSpace(_options.EndpointUrl)
            ? new SMSXMLWebServiceClient()
            : new SMSXMLWebServiceClient(
                SMSXMLWebServiceClient.EndpointConfiguration.WSHttpBinding_ISMSXMLWebService,
                _options.EndpointUrl);

        client.ClientCredentials.UserName.UserName = _options.Username;
        client.ClientCredentials.UserName.Password = _options.Password;
        return client;
    }
}
