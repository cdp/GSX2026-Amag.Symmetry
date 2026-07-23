using Amag.Symmetry.Client.Internal;
using Moq;
using Xunit;

namespace Amag.Symmetry.Client.Tests;

public class SymmetryAuthClientTests
{
    [Fact]
    public async Task LoginAsync_ReturnsChannelResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryAuthClient(r));
        channel.Setup(c => c.G4TLoginAsync()).ReturnsAsync(true);

        var result = await client.LoginAsync();

        Assert.True(result);
        channel.Verify(c => c.G4TLoginAsync(), Times.Once);
    }
}
