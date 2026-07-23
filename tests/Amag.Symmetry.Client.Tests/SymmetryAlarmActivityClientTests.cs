using Amag.Symmetry.Client.Generated;
using Amag.Symmetry.Client.Internal;
using Moq;
using Xunit;

namespace Amag.Symmetry.Client.Tests;

public class SymmetryAlarmActivityClientTests
{
    [Fact]
    public async Task GetOutstandingAlarmsAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryAlarmActivityClient(r));
        var request = new XML_AlarmRequest();
        var expected = new[] { new XML_Alarm() };
        channel.Setup(c => c.G4TGetOutstandingAlarmsAsync(request)).ReturnsAsync(expected);

        var result = await client.GetOutstandingAlarmsAsync(request);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetOutstandingAlarmsAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetOutstandingAlarmsDocumentAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryAlarmActivityClient(r));
        var request = new XML_AlarmRequest();
        var expected = new XML_AlarmDocument();
        channel.Setup(c => c.G4TGetOutstandingAlarmsDocumentAsync(request)).ReturnsAsync(expected);

        var result = await client.GetOutstandingAlarmsDocumentAsync(request);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetOutstandingAlarmsDocumentAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetActivityAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryAlarmActivityClient(r));
        var request = new XML_ActivityRequest();
        var expected = new[] { new XML_Activity() };
        channel.Setup(c => c.G4TGetActivityAsync(request)).ReturnsAsync(expected);

        var result = await client.GetActivityAsync(request);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetActivityAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetActivityDocumentAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryAlarmActivityClient(r));
        var request = new XML_ActivityRequest();
        var expected = new XML_ActivityDocument();
        channel.Setup(c => c.G4TGetActivityDocumentAsync(request)).ReturnsAsync(expected);

        var result = await client.GetActivityDocumentAsync(request);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetActivityDocumentAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetLastReaderUsedForCardHolderAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryAlarmActivityClient(r));
        var request = new XML_LastReaderUsedForCardHolderRequest();
        var expected = new XML_LastReaderUsedForCardHolder();
        channel.Setup(c => c.G4TGetLastReaderUsedForCardHolderAsync(request)).ReturnsAsync(expected);

        var result = await client.GetLastReaderUsedForCardHolderAsync(request);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetLastReaderUsedForCardHolderAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetLastReadersUsedForCardHolderAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryAlarmActivityClient(r));
        var request = new XML_LastReadersUsedForCardHolderRequest();
        var expected = new[] { new XML_LastReaderUsedForCardHolder() };
        channel.Setup(c => c.G4TGetLastReadersUsedForCardHolderAsync(request)).ReturnsAsync(expected);

        var result = await client.GetLastReadersUsedForCardHolderAsync(request);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetLastReadersUsedForCardHolderAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetLastCardTransactionsForAReaderAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryAlarmActivityClient(r));
        var request = new XML_LastCardTransactionsForAReaderRequest();
        var expected = new[] { new XML_CardTransaction() };
        channel.Setup(c => c.G4TGetLastCardTransactionsForAReaderAsync(request)).ReturnsAsync(expected);

        var result = await client.GetLastCardTransactionsForAReaderAsync(request);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetLastCardTransactionsForAReaderAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetLastCardTransactionsForAReaderGroupAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryAlarmActivityClient(r));
        var request = new XML_LastCardTransactionsForAReaderGroupRequest();
        var expected = new[] { new XML_CardTransaction() };
        channel.Setup(c => c.G4TGetLastCardTransactionsForAReaderGroupAsync(request)).ReturnsAsync(expected);

        var result = await client.GetLastCardTransactionsForAReaderGroupAsync(request);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetLastCardTransactionsForAReaderGroupAsync(request), Times.Once);
    }
}
