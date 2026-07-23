using Microsoft.Extensions.Options;

namespace Amag.Symmetry.Client.Internal;

/// <summary>
/// Creates a fresh SOAP client per call and closes/aborts it afterwards, since WCF
/// client channels move to a Faulted state on any exception and can't be reused.
/// </summary>
internal sealed class SymmetryOperationRunner
{
    private readonly SymmetryClientOptions _options;

    public SymmetryOperationRunner(IOptions<SymmetryClientOptions> options)
    {
        _options = options.Value;
    }

    public async Task<T> RunAsync<T>(Func<Generated.SMSXMLWebServiceClient, Task<T>> operation)
    {
        var client = SymmetryClientFactory.Create(_options);
        try
        {
            var result = await operation(client).ConfigureAwait(false);
            await client.CloseAsync().ConfigureAwait(false);
            return result;
        }
        catch
        {
            client.Abort();
            throw;
        }
    }

    public async Task RunAsync(Func<Generated.SMSXMLWebServiceClient, Task> operation)
    {
        var client = SymmetryClientFactory.Create(_options);
        try
        {
            await operation(client).ConfigureAwait(false);
            await client.CloseAsync().ConfigureAwait(false);
        }
        catch
        {
            client.Abort();
            throw;
        }
    }
}
