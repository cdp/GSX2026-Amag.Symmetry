using Amag.Symmetry.Client.Generated;
using Amag.Symmetry.Client.Internal;
using Moq;
using Xunit;

namespace Amag.Symmetry.Client.Tests;

public class SymmetrySystemInfoClientTests
{
    [Fact]
    public async Task GetSystemParametersAsync_ReturnsChannelResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var expected = new XML_SystemParameters();
        channel.Setup(c => c.G4TGetSystemParametersAsync()).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetSystemParametersAsync());
        channel.Verify(c => c.G4TGetSystemParametersAsync(), Times.Once);
    }

    [Fact]
    public async Task GetVersionInformationAsync_ReturnsChannelResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var expected = new[] { new XML_Version() };
        channel.Setup(c => c.G4TGetVersionInformationAsync()).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetVersionInformationAsync());
        channel.Verify(c => c.G4TGetVersionInformationAsync(), Times.Once);
    }

    [Fact]
    public async Task GetCompaniesAsync_ReturnsChannelResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var expected = new[] { new XML_Company() };
        channel.Setup(c => c.G4TGetCompaniesAsync()).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetCompaniesAsync());
        channel.Verify(c => c.G4TGetCompaniesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetAccessGroupsAsync_ReturnsChannelResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var expected = new[] { new XML_AccessGroup() };
        channel.Setup(c => c.G4TGetAccessGroupsAsync()).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetAccessGroupsAsync());
        channel.Verify(c => c.G4TGetAccessGroupsAsync(), Times.Once);
    }

    [Fact]
    public async Task GetTimeCodesAsync_ReturnsChannelResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var expected = new[] { new XML_TimeCode() };
        channel.Setup(c => c.G4TGetTimeCodesAsync()).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetTimeCodesAsync());
        channel.Verify(c => c.G4TGetTimeCodesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetBadgeFormatsAsync_ReturnsChannelResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var expected = new[] { new XML_BadgeFormat() };
        channel.Setup(c => c.G4TGetBadgeFormatsAsync()).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetBadgeFormatsAsync());
        channel.Verify(c => c.G4TGetBadgeFormatsAsync(), Times.Once);
    }

    [Fact]
    public async Task GetPersonalDataTitlesAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var request = new XML_DataTitleRequest();
        var expected = new[] { new XML_DataTitle() };
        channel.Setup(c => c.G4TGetPersonalDataTitlesAsync(request)).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetPersonalDataTitlesAsync(request));
        channel.Verify(c => c.G4TGetPersonalDataTitlesAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetDeviceTypesAsync_ReturnsChannelResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var expected = new[] { new XML_DeviceType() };
        channel.Setup(c => c.G4TGetDeviceTypesAsync()).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetDeviceTypesAsync());
        channel.Verify(c => c.G4TGetDeviceTypesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetAdminTypesAsync_ReturnsChannelResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var expected = new[] { new XML_DeviceType() };
        channel.Setup(c => c.G4TGetAdminTypesAsync()).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetAdminTypesAsync());
        channel.Verify(c => c.G4TGetAdminTypesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetCommandTypesAsync_ReturnsChannelResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var expected = new[] { new XML_CommandType() };
        channel.Setup(c => c.G4TGetCommandTypesAsync()).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetCommandTypesAsync());
        channel.Verify(c => c.G4TGetCommandTypesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetCommandsAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var request = new XML_GetDeviceCommandRequest();
        var expected = new[] { new XML_DeviceCommand() };
        channel.Setup(c => c.G4TGetCommandsAsync(request)).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetCommandsAsync(request));
        channel.Verify(c => c.G4TGetCommandsAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetCurrentAntiPassbackZoneAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var request = new XML_GetCurrentAntiPassbackZoneRequest();
        var expected = new XML_CurrentAntiPassbackForCardHolder();
        channel.Setup(c => c.G4TGetCurrentAntiPassbackZoneAsync(request)).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetCurrentAntiPassbackZoneAsync(request));
        channel.Verify(c => c.G4TGetCurrentAntiPassbackZoneAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetImportRecordRequestsAsync_ReturnsChannelResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var expected = new[] { new XML_ImportRecordRequest() };
        channel.Setup(c => c.G4TGetImportRecordRequestsAsync()).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetImportRecordRequestsAsync());
        channel.Verify(c => c.G4TGetImportRecordRequestsAsync(), Times.Once);
    }

    [Fact]
    public async Task GetImportCardHolderDataStatusAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var request = new XML_ImportDataCardHolderStatusDocument();
        var expected = new XML_ImportDataCardHolderStatusDocument();
        channel.Setup(c => c.G4TGetImportCardHolderDataStatusAsync(request)).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetImportCardHolderDataStatusAsync(request));
        channel.Verify(c => c.G4TGetImportCardHolderDataStatusAsync(request), Times.Once);
    }

    [Fact]
    public async Task VerifyLicenseAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var request = new XML_VerifyLicense();
        channel.Setup(c => c.G4TVerifyLicenseAsync(request)).Returns(Task.CompletedTask);

        await client.VerifyLicenseAsync(request);

        channel.Verify(c => c.G4TVerifyLicenseAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetDeviceAlarmsAsync_PassesRequestThrough()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var request = new[] { new XML_DeviceRequest() };
        var expected = new[] { new XML_DeviceAlarmDef() };
        channel.Setup(c => c.G4TGetDeviceAlarmsAsync(request)).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetDeviceAlarmsAsync(request));
        channel.Verify(c => c.G4TGetDeviceAlarmsAsync(request), Times.Once);
    }

    [Fact]
    public async Task GetAlarmActivityCategoryAsync_ReturnsChannelResult()
    {
        var (client, channel) = ChannelTestHarness.Create(r => new SymmetrySystemInfoClient(r));
        var expected = new[] { new XML_AlarmActivityCategory() };
        channel.Setup(c => c.G4TGetAlarmActivityCategoryAsync()).ReturnsAsync(expected);

        Assert.Same(expected, await client.GetAlarmActivityCategoryAsync());
        channel.Verify(c => c.G4TGetAlarmActivityCategoryAsync(), Times.Once);
    }
}
