using Amag.Symmetry.Client.Generated;
using Amag.Symmetry.Client.Internal;
using Moq;
using Xunit;

namespace Amag.Symmetry.Client.Tests;

public class SymmetryDeviceClientTests
{
    [Fact]
    public async Task GetDevicesAsync_PassesRequestThrough_AndReturnsResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryDeviceClient(r));
        var request = new XML_DeviceRequest { DeviceType = enDeviceTypes.READER_DEVICE };
        var expected = new[] { new XML_Device { DeviceID = 1 } };
        channel.Setup(c => c.G4TGetDevicesAsync(request)).ReturnsAsync(expected);

        var result = await client.GetDevicesAsync(request);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetDevicesAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetDeviceStatusAsync_PassesRequestsThrough_AndReturnsResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryDeviceClient(r));
        var requests = new[] { new XML_DeviceRequest { DeviceID = 5, DeviceType = enDeviceTypes.READER_DEVICE } };
        var expected = new[] { new XML_DeviceStatus() };
        channel.Setup(c => c.G4TGetDeviceStatusAsync(requests)).ReturnsAsync(expected);

        var result = await client.GetDeviceStatusAsync(requests);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetDeviceStatusAsync(requests), Times.Once);
    }

    [Fact]
    public async Task GetDoorStatusAsync_PassesRequestsThrough_AndReturnsResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetryDeviceClient(r));
        var requests = new[] { new XML_DeviceRequest { DeviceID = 7, DeviceType = enDeviceTypes.DOOR_DEVICE } };
        var expected = new[] { new XML_DeviceStatus() };
        channel.Setup(c => c.G4TGetDoorStatusAsync(requests)).ReturnsAsync(expected);

        var result = await client.GetDoorStatusAsync(requests);

        Assert.Same(expected, result);
        channel.Verify(c => c.G4TGetDoorStatusAsync(requests), Times.Once);
    }
}
