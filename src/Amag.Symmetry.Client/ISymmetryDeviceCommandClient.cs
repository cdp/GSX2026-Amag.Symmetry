using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client;

/// <summary>
/// Sends commands that act on physical devices/doors - the highest-risk operations against a
/// live production system. Callers must gate these behind explicit user confirmation.
/// </summary>
public interface ISymmetryDeviceCommandClient
{
    Task SendDeviceCommandAsync(XML_SendDeviceCommandRequest[] requests);

    Task SendPCDoorControlAccessCommandAsync(XML_PCDoorControlRequest request);
}
