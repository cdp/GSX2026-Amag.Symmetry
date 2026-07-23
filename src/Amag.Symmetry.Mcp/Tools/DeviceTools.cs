using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Amag.Symmetry.Mcp.Tools;

[McpServerToolType]
public sealed class DeviceTools
{
    private readonly SymmetryMcpClient _client;

    public DeviceTools(SymmetryMcpClient client)
    {
        _client = client;
    }

    [McpServerTool, Description("Lists Symmetry devices, optionally filtered by type. Common device types: READER_DEVICE, DOOR_DEVICE, CAMERA_DEVICE, MONITORPOINT_DEVICE. Leave deviceType unset to use the server's default (not \"all devices\" - AMAG's own API doesn't support that; you must specify a type to get results).")]
    public async Task<DeviceDto[]> ListDevices(
        [Description("Device type to filter by, e.g. READER_DEVICE or DOOR_DEVICE. Optional.")] string? deviceType = null)
    {
        return await _client.GetDevicesAsync(deviceType);
    }

    [McpServerTool, Description("Gets the current status (locked/unlocked, enabled/disabled, etc.) of a specific device by its ID.")]
    public async Task<DeviceStatusDto[]> GetDeviceStatus(
        [Description("The device's numeric ID, from list_devices.")] int deviceId,
        [Description("The device's type, e.g. READER_DEVICE. Defaults to READER_DEVICE if not given.")] string? deviceType = null)
    {
        return await _client.GetDeviceStatusAsync(deviceId, deviceType);
    }

    [McpServerTool, Description("Gets the current status of a door specifically (locked/unlocked/held open/forced, etc.). Note: this Symmetry installation may require a 'Show Door Status On Graphics' setting to be enabled server-side for this to work - if it returns an error mentioning that setting, the door status feature isn't enabled on the server, not a problem with this tool.")]
    public async Task<DeviceStatusDto[]> GetDoorStatus(
        [Description("The door device's numeric ID, from list_devices with deviceType=DOOR_DEVICE.")] int doorId)
    {
        return await _client.GetDoorStatusAsync(doorId);
    }
}
