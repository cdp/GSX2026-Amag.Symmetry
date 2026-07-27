using Amag.Symmetry.Client;
using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Api.DemoMode;

/// <summary>
/// Structural backstop: registered in place of the real ISymmetryDeviceCommandClient when demo
/// mode is enabled (see Program.cs). See DemoModeBlockedAlarmMutationClient for the pattern.
/// </summary>
public sealed class DemoModeBlockedDeviceCommandClient : ISymmetryDeviceCommandClient
{
    public Task SendDeviceCommandAsync(XML_SendDeviceCommandRequest[] requests) =>
        throw new DemoModeMutationBlockedException();

    public Task SendPCDoorControlAccessCommandAsync(XML_PCDoorControlRequest request) =>
        throw new DemoModeMutationBlockedException();
}
