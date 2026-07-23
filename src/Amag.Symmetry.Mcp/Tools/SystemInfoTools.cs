using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Amag.Symmetry.Mcp.Tools;

[McpServerToolType]
public sealed class SystemInfoTools
{
    private readonly SymmetryMcpClient _client;

    public SystemInfoTools(SymmetryMcpClient client)
    {
        _client = client;
    }

    [McpServerTool, Description("Gets general Symmetry system information: component/software versions, system start/end dates, and the list of companies (with IDs) configured in the system. Useful for looking up a company's ID before filtering other queries by it.")]
    public async Task<SystemInfoDto?> GetSystemInfo()
    {
        return await _client.GetSystemInfoAsync();
    }
}
