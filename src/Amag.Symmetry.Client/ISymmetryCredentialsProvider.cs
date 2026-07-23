namespace Amag.Symmetry.Client;

/// <summary>
/// Resolves the username/password used for the next SOAP call. The default implementation
/// (registered by <see cref="ServiceCollectionExtensions.AddAmagSymmetryClient"/>) always
/// returns the configured <see cref="SymmetryClientOptions"/> values. Hosts that need
/// per-caller credentials (e.g. a web app with its own login) can register their own
/// implementation before calling AddAmagSymmetryClient to override the default.
/// </summary>
public interface ISymmetryCredentialsProvider
{
    (string Username, string Password) GetCredentials();
}
