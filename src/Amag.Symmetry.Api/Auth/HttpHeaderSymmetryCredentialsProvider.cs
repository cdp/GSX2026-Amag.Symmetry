using System.Text;
using Amag.Symmetry.Client;
using Microsoft.Extensions.Options;

namespace Amag.Symmetry.Api.Auth;

/// <summary>
/// Per-request credentials: uses the X-Amag-Username/X-Amag-Password headers if the caller
/// sent them (e.g. a logged-in Web UI user), otherwise falls back to the configured default
/// service-account credentials from SymmetryClientOptions (env vars / user-secrets).
///
/// Header values are Base64-encoded UTF-8 (not raw text) - a real password with special
/// characters was found to get mangled as a literal HTTP header value during live testing.
/// </summary>
public sealed class HttpHeaderSymmetryCredentialsProvider : ISymmetryCredentialsProvider
{
    public const string UsernameHeader = "X-Amag-Username";
    public const string PasswordHeader = "X-Amag-Password";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly SymmetryClientOptions _defaultOptions;

    public HttpHeaderSymmetryCredentialsProvider(IHttpContextAccessor httpContextAccessor, IOptions<SymmetryClientOptions> defaultOptions)
    {
        _httpContextAccessor = httpContextAccessor;
        _defaultOptions = defaultOptions.Value;
    }

    public (string Username, string Password) GetCredentials()
    {
        var headers = _httpContextAccessor.HttpContext?.Request.Headers;
        var encodedUsername = headers?[UsernameHeader].ToString();
        var encodedPassword = headers?[PasswordHeader].ToString();

        if (string.IsNullOrEmpty(encodedUsername))
        {
            return (_defaultOptions.Username, _defaultOptions.Password);
        }

        var username = DecodeBase64Utf8(encodedUsername);
        var password = string.IsNullOrEmpty(encodedPassword) ? string.Empty : DecodeBase64Utf8(encodedPassword);
        return (username, password);
    }

    private static string DecodeBase64Utf8(string value) => Encoding.UTF8.GetString(Convert.FromBase64String(value));
}
