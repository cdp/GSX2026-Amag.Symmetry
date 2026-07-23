using Amag.Symmetry.Client.Generated;
using Amag.Symmetry.Client.Internal;
using Moq;
using Xunit;

namespace Amag.Symmetry.Client.Tests;

public class SymmetryOperationRunnerTests
{
    [Fact]
    public async Task RunAsync_WithResult_OnSuccess_ClosesChannel_AndReturnsResult()
    {
        var channel = new Mock<ISymmetryChannel>();
        channel.Setup(c => c.G4TLoginAsync()).ReturnsAsync(true);
        var factory = new Mock<ISymmetryChannelFactory>();
        factory.Setup(f => f.Create()).Returns(channel.Object);
        var runner = new SymmetryOperationRunner(factory.Object);

        var result = await runner.RunAsync(c => c.G4TLoginAsync());

        Assert.True(result);
        channel.Verify(c => c.CloseAsync(), Times.Once);
        channel.Verify(c => c.Abort(), Times.Never);
    }

    [Fact]
    public async Task RunAsync_WithResult_OnException_AbortsChannel_AndRethrows()
    {
        var channel = new Mock<ISymmetryChannel>();
        channel.Setup(c => c.G4TLoginAsync()).ThrowsAsync(new InvalidOperationException("boom"));
        var factory = new Mock<ISymmetryChannelFactory>();
        factory.Setup(f => f.Create()).Returns(channel.Object);
        var runner = new SymmetryOperationRunner(factory.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RunAsync(c => c.G4TLoginAsync()));

        channel.Verify(c => c.Abort(), Times.Once);
        channel.Verify(c => c.CloseAsync(), Times.Never);
    }

    [Fact]
    public async Task RunAsync_VoidOverload_OnSuccess_ClosesChannel()
    {
        var channel = new Mock<ISymmetryChannel>();
        channel.Setup(c => c.G4TVerifyLicenseAsync(It.IsAny<XML_VerifyLicense>())).Returns(Task.CompletedTask);
        var factory = new Mock<ISymmetryChannelFactory>();
        factory.Setup(f => f.Create()).Returns(channel.Object);
        var runner = new SymmetryOperationRunner(factory.Object);

        await runner.RunAsync(c => c.G4TVerifyLicenseAsync(new XML_VerifyLicense()));

        channel.Verify(c => c.CloseAsync(), Times.Once);
        channel.Verify(c => c.Abort(), Times.Never);
    }

    [Fact]
    public async Task RunAsync_VoidOverload_OnException_AbortsChannel_AndRethrows()
    {
        var channel = new Mock<ISymmetryChannel>();
        channel.Setup(c => c.G4TVerifyLicenseAsync(It.IsAny<XML_VerifyLicense>()))
            .ThrowsAsync(new InvalidOperationException("boom"));
        var factory = new Mock<ISymmetryChannelFactory>();
        factory.Setup(f => f.Create()).Returns(channel.Object);
        var runner = new SymmetryOperationRunner(factory.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => runner.RunAsync(c => c.G4TVerifyLicenseAsync(new XML_VerifyLicense())));

        channel.Verify(c => c.Abort(), Times.Once);
        channel.Verify(c => c.CloseAsync(), Times.Never);
    }
}
