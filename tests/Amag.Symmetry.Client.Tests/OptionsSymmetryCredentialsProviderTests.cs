using Amag.Symmetry.Client.Internal;
using Microsoft.Extensions.Options;
using Xunit;

namespace Amag.Symmetry.Client.Tests;

public class OptionsSymmetryCredentialsProviderTests
{
    [Fact]
    public void GetCredentials_ReturnsConfiguredOptionsValues()
    {
        var options = Options.Create(new SymmetryClientOptions { Username = "alice", Password = "s3cret" });
        var provider = new OptionsSymmetryCredentialsProvider(options);

        var (username, password) = provider.GetCredentials();

        Assert.Equal("alice", username);
        Assert.Equal("s3cret", password);
    }
}
