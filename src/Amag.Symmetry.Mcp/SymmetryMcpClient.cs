using System.Net.Http.Json;
using System.Text;
using ModelContextProtocol;

namespace Amag.Symmetry.Mcp;

/// <summary>
/// Thin wrapper over the Amag.Symmetry.Api REST surface. Mostly read-only; the one exception is
/// GrantAccessAsync (a live-verified, real physical door action - see
/// docs/live-verification-checklist.md), gated by the tool layer requiring explicit confirmation.
/// If AMAG_MCP_USERNAME/AMAG_MCP_PASSWORD env vars are set, forwards them as the same
/// Base64-encoded X-Amag-Username/X-Amag-Password headers the Web UI's login uses; otherwise the
/// API's own configured default credentials apply, exactly like an anonymous (not-logged-in) Web
/// UI session.
/// </summary>
public sealed class SymmetryMcpClient
{
    private readonly HttpClient _http;

    public SymmetryMcpClient(HttpClient http)
    {
        _http = http;

        var username = Environment.GetEnvironmentVariable("AMAG_MCP_USERNAME");
        var password = Environment.GetEnvironmentVariable("AMAG_MCP_PASSWORD");
        if (!string.IsNullOrEmpty(username))
        {
            _http.DefaultRequestHeaders.Add("X-Amag-Username", Convert.ToBase64String(Encoding.UTF8.GetBytes(username)));
            _http.DefaultRequestHeaders.Add("X-Amag-Password", Convert.ToBase64String(Encoding.UTF8.GetBytes(password ?? string.Empty)));
        }
    }

    public async Task<AuthStatusDto> CheckAuthAsync()
    {
        return await GetAsync<AuthStatusDto>("/api/health/auth") ?? new AuthStatusDto(false, "");
    }

    public async Task<DeviceDto[]> GetDevicesAsync(string? deviceType)
    {
        var url = deviceType is null ? "/api/devices" : $"/api/devices?deviceType={deviceType}";
        return await GetAsync<DeviceDto[]>(url) ?? [];
    }

    public async Task<DeviceStatusDto[]> GetDeviceStatusAsync(int deviceId, string? deviceType)
    {
        var url = deviceType is null
            ? $"/api/devices/{deviceId}/status"
            : $"/api/devices/{deviceId}/status?deviceType={deviceType}";
        return await GetAsync<DeviceStatusDto[]>(url) ?? [];
    }

    public async Task<DeviceStatusDto[]> GetDoorStatusAsync(int doorId)
    {
        return await GetAsync<DeviceStatusDto[]>($"/api/doors/{doorId}/status") ?? [];
    }

    public async Task<AlarmDto[]> GetOutstandingAlarmsAsync(int? companyId = null)
    {
        var alarms = await GetAsync<AlarmDto[]>("/api/alarms/outstanding") ?? [];
        return companyId is null ? alarms : alarms.Where(a => a.CompanyID == companyId).ToArray();
    }

    // Real bookmark pagination (see docs/live-verification-checklist.md), not a single capped page -
    // a fixed cap (previously 500) meant a specific building's activity could be missing entirely on
    // a busy day. pageSize=5000: live-timed at ~2.3s/page with no server-side degradation up to
    // 20,000/page, vs. ~1.5s/page at pageSize=200 - per-call overhead dominates, so fewer, larger
    // pages both cover far more (250,000 vs 10,000 records at the same 50-page safety cap) and finish
    // faster for the common case that doesn't need every page. Truncated is reported to the caller
    // rather than silently dropping data past the cap.
    public async Task<ActivitySearchResultDto> SearchActivityAsync(DateTime from, DateTime to, int? companyId = null, int pageSize = 5000, int maxPages = 50)
    {
        var all = new List<ActivityDto>();
        string? bookmark = null;
        var truncated = false;

        for (var page = 0; page < maxPages; page++)
        {
            var body = new ActivitySearchRequest("SearchfromDate", from, to, true, pageSize, bookmark);
            var doc = await PostAsync<ActivityDocumentDto>("/api/activity/search/document", body);
            if (doc is null || doc.Activities.Length == 0)
            {
                break;
            }

            all.AddRange(doc.Activities);

            if (doc.Activities.Length < pageSize)
            {
                break;
            }

            bookmark = doc.Bookmark;
            if (page == maxPages - 1)
            {
                truncated = true;
            }
        }

        var filtered = companyId is null ? all : all.Where(a => a.CompanyID == companyId).ToList();
        return new ActivitySearchResultDto(filtered.ToArray(), truncated);
    }

    public async Task<CardHolderDto[]> SearchCardHoldersAsync(string searchMethod, string? argument, int pageSize = 50)
    {
        var body = new CardHolderSearchRequest(searchMethod, argument is null ? [] : [argument], IncludeCardData: true, UsePagination: true, PageSize: pageSize);
        return await PostAsync<CardHolderDto[]>("/api/cardholders/search", body) ?? [];
    }

    public async Task<CardholderCompanyAccessDto[]> CheckCardholderAccessToCompanyAsync(string searchMethod, string searchText, int companyId, int pageSize = 50)
    {
        var body = new CardHolderSearchRequest(searchMethod, [searchText], IncludeCardData: false, UsePagination: true, PageSize: pageSize, IncludeCardAccessRights: true);
        var cardHolders = await PostAsync<CardHolderAccessDto[]>("/api/cardholders/search", body) ?? [];

        return cardHolders.Select(c =>
        {
            var grants = new List<CompanyAccessGrantDto>();

            grants.AddRange((c.Readers ?? [])
                .Where(r => r.CompanyID == companyId)
                .Select(r => new CompanyAccessGrantDto("Reader", r.ReaderID, r.ReaderDescription, r.Enabled, r.Valid)));

            grants.AddRange((c.ReaderGroups ?? [])
                .Where(g => g.CompanyID == companyId)
                .Select(g => new CompanyAccessGrantDto("ReaderGroup", g.ReaderGroupID, g.ReaderGroupDescription, g.Enabled, g.Valid)));

            foreach (var accessGroup in c.AccessGroups ?? [])
            {
                if (accessGroup.CompanyID == companyId)
                {
                    grants.Add(new CompanyAccessGrantDto("AccessGroup", accessGroup.AccessGroupID, accessGroup.AccessGroupDescription, accessGroup.Enabled, accessGroup.Valid));
                }

                grants.AddRange((accessGroup.Readers ?? [])
                    .Where(r => r.CompanyID == companyId)
                    .Select(r => new CompanyAccessGrantDto($"Reader (via AccessGroup '{accessGroup.AccessGroupDescription}')", r.ReaderID, r.ReaderDescription, r.Enabled, r.Valid)));

                grants.AddRange((accessGroup.ReaderGroups ?? [])
                    .Where(g => g.CompanyID == companyId)
                    .Select(g => new CompanyAccessGrantDto($"ReaderGroup (via AccessGroup '{accessGroup.AccessGroupDescription}')", g.ReaderGroupID, g.ReaderGroupDescription, g.Enabled, g.Valid)));
            }

            return new CardholderCompanyAccessDto(
                c.CardHolderID,
                c.FirstName,
                c.LastName,
                c.CompanyID,
                grants.Any(g => g.Enabled && g.Valid),
                grants.ToArray());
        }).ToArray();
    }

    public async Task<LastReaderDto?> GetLastReaderUsedForCardHolderAsync(int cardHolderId)
    {
        return await GetAsync<LastReaderDto>($"/api/cardholders/{cardHolderId}/last-reader");
    }

    public async Task<AntiPassbackZoneDto?> GetCurrentAntiPassbackZoneAsync(int cardHolderId)
    {
        return await GetAsync<AntiPassbackZoneDto>($"/api/cardholders/{cardHolderId}/antipassback-zone/current");
    }

    public async Task<SystemInfoDto?> GetSystemInfoAsync()
    {
        return await GetAsync<SystemInfoDto>("/api/system/info");
    }

    // Live-verified 2026-07-23 against a real reader (15821 Ventura - Gym Door, deviceID 331) -
    // see docs/live-verification-checklist.md. commandCode 18273 ("Grant Access") is confirmed
    // valid under MANUAL_COMMAND; TailInfoOption/TailStructureNumber match what GetCommands
    // reports for this command on every reader checked so far.
    private const int GrantAccessCommandCode = 18273;

    public async Task GrantAccessAsync(int deviceId)
    {
        var body = new[]
        {
            new SendDeviceCommandRequest(
                DeviceID: deviceId,
                DeviceType: "READER_DEVICE",
                CommandType: "MANUAL_COMMAND",
                CommandCode: GrantAccessCommandCode,
                TailInfoOption: "",
                TailStructureNumber: 0,
                Value1: 0,
                Value2: ""),
        };

        using var response = await _http.PostAsJsonAsync("/api/devices/commands?confirm=true", body);
        await EnsureSuccessOrThrowAsync(response);
    }

    private async Task<T?> GetAsync<T>(string url)
    {
        using var response = await _http.GetAsync(url);
        await EnsureSuccessOrThrowAsync(response);
        return await response.Content.ReadFromJsonAsync<T>();
    }

    private async Task<T?> PostAsync<T>(string url, object body)
    {
        using var response = await _http.PostAsJsonAsync(url, body);
        await EnsureSuccessOrThrowAsync(response);
        return await response.Content.ReadFromJsonAsync<T>();
    }

    private static async Task EnsureSuccessOrThrowAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string detail;
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsDto>();
            detail = problem?.Detail ?? problem?.Title ?? $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
        }
        catch
        {
            detail = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
        }

        throw new McpException($"Symmetry API error: {detail}");
    }

    private sealed record ProblemDetailsDto(string? Title, string? Detail);
}
