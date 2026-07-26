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

    [McpServerTool, Description("Independently re-checks the server-side result of a cardholder import (add_cardholder, add_card, set_card_active, grant_card_access, remove_card_access) using the batch reference returned in that tool's own response. This is the XML/API equivalent of looking up an import batch's status in AMAG's own SQL tables - useful for confirming a change actually landed, separately from trusting the synchronous success message alone.")]
    public async Task<ImportCardHolderStatusDocumentDto?> GetImportStatus(
        [Description("The batch reference returned by the mutating tool call being verified.")] string batchReference)
    {
        return await _client.GetImportCardHolderDataStatusAsync(batchReference);
    }
}
