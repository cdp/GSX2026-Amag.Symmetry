using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Amag.Symmetry.Mcp.Tools;

[McpServerToolType]
public sealed class HealthTools
{
    private readonly SymmetryMcpClient _client;

    public HealthTools(SymmetryMcpClient client)
    {
        _client = client;
    }

    [McpServerTool, Description("Checks whether the Amag Symmetry API can be reached and whether the current credentials are valid. Returns which username is in effect. Use this first if unsure whether the connection is working.")]
    public async Task<AuthStatusDto> CheckSymmetryConnection()
    {
        return await _client.CheckAuthAsync();
    }
}
