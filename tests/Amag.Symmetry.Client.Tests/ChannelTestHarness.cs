using Amag.Symmetry.Client.Internal;
using Moq;

namespace Amag.Symmetry.Client.Tests;

internal static class ChannelTestHarness
{
    public static (T client, Mock<ISymmetryChannel> channel) Create<T>(Func<SymmetryOperationRunner, T> makeClient)
    {
        var channel = new Mock<ISymmetryChannel>();
        var factory = new Mock<ISymmetryChannelFactory>();
        factory.Setup(f => f.Create()).Returns(channel.Object);
        var runner = new SymmetryOperationRunner(factory.Object);
        return (makeClient(runner), channel);
    }
}
