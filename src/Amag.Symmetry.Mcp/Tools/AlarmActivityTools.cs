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

    [McpServerTool, Description("Lists currently outstanding (uncleared) alarms. AMAG's alarm query has no company/location field, so this always fetches every outstanding alarm system-wide first, then filters to companyId if you pass one - use get_system_info to look up a company's ID by name first. Without companyId this can be a large list.")]
    public async Task<AlarmDto[]> ListOutstandingAlarms(
        [Description("Optional company ID to restrict results to (from get_system_info). Omit to return alarms for every company.")] int? companyId = null)
    {
        return await _client.GetOutstandingAlarmsAsync(companyId);
    }

    [McpServerTool, Description("Searches activity/event history (not just alarms - includes normal access events too) within a date/time range. AMAG's activity query has no company/location field, so this fetches every system-wide match for the date range first (looping through real pagination, not a single capped page), then filters to companyId if you pass one - use get_system_info to look up a company's ID by name first. If the response's Truncated field is true, a very high-volume date range hit the safety limit and results may be incomplete - narrow the date range for a complete picture.")]
    public async Task<ActivitySearchResultDto> SearchActivity(
        [Description("Start of the date/time range to search, e.g. 2026-07-23T00:00:00.")] DateTime from,
        [Description("End of the date/time range to search, e.g. 2026-07-23T23:59:59.")] DateTime to,
        [Description("Optional company ID to restrict results to (from get_system_info). Omit to return activity for every company.")] int? companyId = null)
    {
        return await _client.SearchActivityAsync(from, to, companyId);
    }
}
