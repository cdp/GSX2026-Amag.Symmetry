namespace Amag.Symmetry.Client.Internal;

/// <summary>
/// Creates a fresh SOAP channel per call and closes/aborts it afterwards, since WCF
/// client channels move to a Faulted state on any exception and can't be reused.
/// </summary>
internal sealed class SymmetryOperationRunner
{
    private readonly ISymmetryChannelFactory _channelFactory;

    public SymmetryOperationRunner(ISymmetryChannelFactory channelFactory)
    {
        _channelFactory = channelFactory;
    }

    public async Task<T> RunAsync<T>(Func<ISymmetryChannel, Task<T>> operation)
    {
        var channel = _channelFactory.Create();
        try
        {
            var result = await operation(channel).ConfigureAwait(false);
            await channel.CloseAsync().ConfigureAwait(false);
            return result;
        }
        catch
        {
            channel.Abort();
            throw;
        }
    }

    public async Task RunAsync(Func<ISymmetryChannel, Task> operation)
    {
        var channel = _channelFactory.Create();
        try
        {
            await operation(channel).ConfigureAwait(false);
            await channel.CloseAsync().ConfigureAwait(false);
        }
        catch
        {
            channel.Abort();
            throw;
        }
    }
}
