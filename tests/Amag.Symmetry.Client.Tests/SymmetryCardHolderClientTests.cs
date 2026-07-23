using Amag.Symmetry.Client.Generated;
using Amag.Symmetry.Client.Internal;
using Moq;
using Xunit;

namespace Amag.Symmetry.Client.Tests;

public class SymmetryCardHolderClientTests
{
    [Fact]
    public async Task GetCardHolderInformationAsync_PassesRequestThrough_AndReturnsResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryCardHolderClient(r));
        var request = new XML_CardHolderRequest();
        var expected = new[] { new XML_CardHolder() };
        channel.Setup(c => c.G4TGetCardHolderInformationAsync(request)).ReturnsAsync(expected);

        var result = await client.GetCardHolderInformationAsync(request);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetCardHolderInformationAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetCardHolderInformationDocumentAsync_PassesRequestThrough_AndReturnsResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryCardHolderClient(r));
        var request = new XML_CardHolderRequest();
        var expected = new XML_CardHolderDocument();
        channel.Setup(c => c.G4TGetCardHolderInformationDocumentAsync(request)).ReturnsAsync(expected);

        var result = await client.GetCardHolderInformationDocumentAsync(request);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetCardHolderInformationDocumentAsync(request), Times.Once);
    }
}
