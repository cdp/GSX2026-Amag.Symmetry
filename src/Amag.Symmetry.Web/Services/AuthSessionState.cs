namespace Amag.Symmetry.Web.Services;

/// <summary>
/// Scoped (per-circuit) session credentials. Held in memory only for the lifetime of this
/// browser session - never written to disk. When not logged in, the API falls back to its
/// own configured default (service-account) credentials, if any.
/// </summary>
public sealed class AuthSessionState
{
    public string? Username { get; private set; }
    public string? Password { get; private set; }

    public bool IsLoggedIn => Username is not null;

    public event Action? Changed;

    public void SetSession(string username, string password)
    {
        Username = username;
        Password = password;
        Changed?.Invoke();
    }

    public void Logout()
    {
        Username = null;
        Password = null;
        Changed?.Invoke();
    }
}
