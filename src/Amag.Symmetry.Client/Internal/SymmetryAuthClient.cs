namespace Amag.Symmetry.Client.Internal;

internal sealed class SymmetryAuthClient : ISymmetryAuthClient
{
    private readonly SymmetryOperationRunner _runner;

    public SymmetryAuthClient(SymmetryOperationRunner runner)
    {
        _runner = runner;
    }

    public Task<bool> LoginAsync() => _runner.RunAsync(c => c.G4TLoginAsync());
}
