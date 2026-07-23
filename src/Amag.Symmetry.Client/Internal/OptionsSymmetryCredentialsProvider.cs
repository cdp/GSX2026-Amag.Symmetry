using Microsoft.Extensions.Options;

namespace Amag.Symmetry.Client.Internal;

internal sealed class OptionsSymmetryCredentialsProvider : ISymmetryCredentialsProvider
{
    private readonly SymmetryClientOptions _options;

    public OptionsSymmetryCredentialsProvider(IOptions<SymmetryClientOptions> options)
    {
        _options = options.Value;
    }

    public (string Username, string Password) GetCredentials() => (_options.Username, _options.Password);
}
