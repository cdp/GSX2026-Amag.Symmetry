using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Amag.Symmetry.Mcp.Tools;

[McpServerToolType]
public sealed class AlarmActivityTools
{
    private readonly SymmetryMcpClient _client;

    public AlarmActivityTools(SymmetryMcpClient client)
    {
        _client = client;
    }

    [McpServerTool, Description("Lists all currently outstanding (uncleared) alarms across the whole system - can be a large list. Each alarm includes its company/location, what happened, priority, and when.")]
    public async Task<AlarmDto[]> ListOutstandingAlarms()
    {
        return await _client.GetOutstandingAlarmsAsync();
    }

    [McpServerTool, Description("Searches activity/event history (not just alarms - includes normal access events too) within a date/time range.")]
    public async Task<ActivityDto[]> SearchActivity(
        [Description("Start of the date/time range to search, e.g. 2026-07-23T00:00:00.")] DateTime from,
        [Description("End of the date/time range to search, e.g. 2026-07-23T23:59:59.")] DateTime to)
    {
        return await _client.SearchActivityAsync(from, to);
    }
}
