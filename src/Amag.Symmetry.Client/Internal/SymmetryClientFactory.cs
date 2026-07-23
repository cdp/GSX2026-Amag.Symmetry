using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client.Internal;

internal static class SymmetryClientFactory
{
    public static SMSXMLWebServiceClient Create(SymmetryClientOptions options)
    {
        var client = string.IsNullOrWhiteSpace(options.EndpointUrl)
            ? new SMSXMLWebServiceClient()
            : new SMSXMLWebServiceClient(
                SMSXMLWebServiceClient.EndpointConfiguration.WSHttpBinding_ISMSXMLWebService,
                options.EndpointUrl);

        client.ClientCredentials.UserName.UserName = options.Username;
        client.ClientCredentials.UserName.Password = options.Password;
        return client;
    }
}
