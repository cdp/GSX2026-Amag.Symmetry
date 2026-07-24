using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Amag.Symmetry.Mcp.Tools;

/// <summary>
/// Mutating device commands - kept in a separate class from the read-only DeviceTools so the
/// read-only/state-changing boundary stays structural, matching the rest of this codebase.
/// </summary>
[McpServerToolType]
public sealed class DeviceCommandTools
{
    private readonly SymmetryMcpClient _client;

    public DeviceCommandTools(SymmetryMcpClient client)
    {
        _client = client;
    }

    [McpServerTool, Description("Grants access at a specific reader device - simulates a valid badge read (momentary unlock, door auto-relocks per its own configured timing). This is a REAL, PHYSICAL action on a live production door, not a simulation. Requires confirm: true to execute - only pass that once you've identified the exact device by name/description (via list_devices) and the user has explicitly confirmed they want this specific door opened right now.")]
    public async Task<string> GrantDoorAccess(
        [Description("The reader device's numeric ID, from list_devices.")] int deviceId,
        [Description("Must be true to execute. This physically grants access at a real door - confirm the exact device and intent with the user first.")] bool confirm)
    {
        if (!confirm)
        {
            throw new McpException("confirm must be true to execute this - this physically grants access at a real door. Identify the exact device by name/description via list_devices, confirm with the user that this specific door should be opened right now, then call again with confirm: true.");
        }

        await _client.GrantAccessAsync(deviceId);
        return $"Access granted at device {deviceId}.";
    }
}
