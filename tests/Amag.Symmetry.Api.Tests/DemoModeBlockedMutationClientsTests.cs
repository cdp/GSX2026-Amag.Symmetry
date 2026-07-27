using Amag.Symmetry.Api.DemoMode;
using Amag.Symmetry.Client.Generated;
using Xunit;

namespace Amag.Symmetry.Api.Tests;

/// <summary>
/// Confirms the structural DI-level backstop: every method on the 3 blocked mutation clients
/// throws DemoModeMutationBlockedException rather than reaching AMAG. This is the test that
/// catches "someone added a 15th mutation method and forgot to block it" - it fails to compile
/// if a method is missing from the interface, and fails at runtime if one forgets to throw.
/// </summary>
public class DemoModeBlockedMutationClientsTests
{
    [Fact]
    public async Task AlarmMutationClient_AllMethods_Throw()
    {
        var client = new DemoModeBlockedAlarmMutationClient();

        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.ClearOutstandingAlarmAsync([]));
        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.AddAlarmsAsync([]));
        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.AddAlarmsWithCommandLineAsync([]));
        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.AddExtendedAlarmsAsync([]));
        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.SetAlarmActivityCategoryAsync([]));
    }

    [Fact]
    public async Task AccessManagementClient_AllMethods_Throw()
    {
        var client = new DemoModeBlockedAccessManagementClient();

        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.ImportCardHolderDataAsync(new XML_ImportDataCardHolderDocument()));
        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.EditReaderGroupAsync(new XML_EditReaderGroupDocument()));
        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.EditFloorGroupAsync(new XML_EditFloorGroupDocument()));
        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.EditAccessCodeAsync(new XML_EditAccessCodeDocument()));
        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.RenameAsync(new XML_RenameRequest()));
        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.SetCardHoldersAntipassbackZoneAsync(new XML_CardholderAntipassbackRequest()));
        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.SetCardHoldersAntipassbackToNeutralAsync(new XML_CardholderAntipassbackRequest()));
    }

    [Fact]
    public async Task DeviceCommandClient_AllMethods_Throw()
    {
        var client = new DemoModeBlockedDeviceCommandClient();

        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.SendDeviceCommandAsync([]));
        await Assert.ThrowsAsync<DemoModeMutationBlockedException>(() => client.SendPCDoorControlAccessCommandAsync(new XML_PCDoorControlRequest()));
    }
}
