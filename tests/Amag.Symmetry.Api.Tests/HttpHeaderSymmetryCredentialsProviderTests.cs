using Amag.Symmetry.Api.Auth;
using Amag.Symmetry.Client;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Xunit;

namespace Amag.Symmetry.Api.Tests;

public class HttpHeaderSymmetryCredentialsProviderTests
{
    private static IOptions<SymmetryClientOptions> DefaultOptions() =>
        Options.Create(new SymmetryClientOptions { Username = "default-user", Password = "default-pass" });

    private static IHttpContextAccessor Accessor(HttpContext? context)
    {
        var accessor = new HttpContextAccessor { HttpContext = context };
        return accessor;
    }

    [Fact]
    public void GetCredentials_NoHeaders_FallsBackToDefaultOptions()
    {
        var provider = new HttpHeaderSymmetryCredentialsProvider(Accessor(new DefaultHttpContext()), DefaultOptions());

        var (username, password) = provider.GetCredentials();

        Assert.Equal("default-user", username);
        Assert.Equal("default-pass", password);
    }

    [Fact]
    public void GetCredentials_WithBase64Headers_DecodesAndOverridesDefault()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[HttpHeaderSymmetryCredentialsProvider.UsernameHeader] =
            Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("logged-in-user"));
        context.Request.Headers[HttpHeaderSymmetryCredentialsProvider.PasswordHeader] =
            Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("P@ss w0rd!"));

        var provider = new HttpHeaderSymmetryCredentialsProvider(Accessor(context), DefaultOptions());

        var (username, password) = provider.GetCredentials();

        Assert.Equal("logged-in-user", username);
        Assert.Equal("P@ss w0rd!", password);
    }
}
