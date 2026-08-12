using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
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

    public async Task<CardHolderDto[]> SearchCardHoldersAsync(string searchMethod, string? argument, int pageSize = 50, string cardStatus = "All")
    {
        var body = new CardHolderSearchRequest(searchMethod, argument is null ? [] : [argument], IncludeCardData: true, UsePagination: true, PageSize: pageSize, SearchCardStatus: cardStatus);
        return await PostAsync<CardHolderDto[]>("/api/cardholders/search", body) ?? [];
    }

    // Full, unfiltered access breakdown (every Access Group/Reader Group/Reader, not narrowed to one
    // company like CheckCardholderAccessToCompanyAsync) - meant to be checked before granting or
    // removing access, so the caller can see what's already there.
    public async Task<CardHolderAccessDto[]> GetCardHolderCurrentAccessAsync(string searchMethod, string searchText, int pageSize = 50)
    {
        var body = new CardHolderSearchRequest(searchMethod, [searchText], IncludeCardData: false, UsePagination: true, PageSize: pageSize, IncludeCardAccessRights: true);
        return await PostAsync<CardHolderAccessDto[]>("/api/cardholders/search", body) ?? [];
    }

    // Safety check required before any card-add operation, per explicit instruction: never let a
    // new/added card silently collide with an existing ACTIVE card sharing the same card number and
    // customer/facility code (the same two values AMAG's own SEARCH_BY_LF_CARDNUMBER search method
    // takes as its two Arguments). SearchCardStatus: Active means only an active match counts as a
    // collision - a card number reused after the original was made inactive is fine.
    public async Task<bool> HasActiveCardWithNumberAsync(int cardNumber, int customerCode)
    {
        var body = new CardHolderSearchRequest(
            "SEARCH_BY_LF_CARDNUMBER",
            [cardNumber.ToString(), customerCode.ToString()],
            IncludeCardData: true,
            UsePagination: true,
            PageSize: 10,
            SearchCardStatus: "Active");
        var results = await PostAsync<CardHolderDto[]>("/api/cardholders/search", body) ?? [];
        return results.Any(c => c.CardInfo.Any(ci => ci.Active && ci.CardNumber == cardNumber));
    }

    // Wraps G4TImportCardHolderData (POST /api/cardholders/import) - the single method behind
    // add-cardholder, add-card, activate/deactivate, and grant/remove access rights. See
    // docs/live-verification-checklist.md for the field-mapping research and current live-test
    // status. ImportDataImmediately: true so the change applies right away rather than waiting for
    // Symmetry's next scheduled import pass. Returns the per-record result rather than throwing on a
    // business-logic failure (e.g. MandatoryFieldsMissing) - only a transport/HTTP failure throws.
    public async Task<ImportCardHolderStatusDocumentDto?> SubmitCardHolderImportAsync(ImportCardHolderRequest request)
    {
        var body = new ImportCardHolderDocumentRequest(ImportDataImmediately: true, CardHolderImportData: [request]);
        return await PostAsync<ImportCardHolderStatusDocumentDto>("/api/cardholders/import?confirm=true", body);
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

    // Mirrors the Web UI's Cardholders page "Personal details" section: joins a cardholder's actual
    // Personal Data entries (per-company custom fields - Building/Tenant/Suite are common, but the
    // exact set and even what a given DataTitleID *means* varies by company, confirmed live
    // 2026-07-27 comparing several companies' title lists side by side) against that company's own
    // title list, matched by DataTitleID rather than a fixed index. Only returns fields that
    // actually have a value - a cardholder with nothing filled in returns an empty array. A
    // PersonalDataID with no matching title for that company (seen live - not every value in the
    // data has a defined title on this installation) falls back to "Field {id}" rather than
    // dropping it silently.
    public async Task<PersonalDetailEntryDto[]> GetCardHolderPersonalDataAsync(int cardHolderId)
    {
        var body = new CardHolderSearchRequest("SEARCH_BY_LF_CARDHOLDER", [cardHolderId.ToString()], IncludeCardData: false, UsePagination: true, PageSize: 1, IncludePersonalData: true);
        var results = await PostAsync<CardHolderPersonalDataDto[]>("/api/cardholders/search", body) ?? [];
        var cardHolder = results.FirstOrDefault();
        if (cardHolder?.PersonalData is null || cardHolder.PersonalData.Length == 0)
        {
            return [];
        }

        var titles = await GetAsync<PersonalDataTitleDto[]>($"/api/system/info/personal-data-titles?companyId={cardHolder.CompanyID}&visitors=false") ?? [];

        return cardHolder.PersonalData
            .Where(p => !string.IsNullOrWhiteSpace(p.Data))
            .Select(p => new PersonalDetailEntryDto(
                titles.FirstOrDefault(t => t.DataTitleID == p.PersonalDataID)?.DataTitle ?? $"Field {p.PersonalDataID}",
                p.Data))
            .ToArray();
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

    public async Task<ImportCardHolderStatusDocumentDto?> GetImportCardHolderDataStatusAsync(string batchReference)
    {
        return await GetAsync<ImportCardHolderStatusDocumentDto>($"/api/imports/cardholder-status?batchReference={Uri.EscapeDataString(batchReference)}");
    }

    // Live-verified 2026-07-23 against a real reader (8800 Testview - Gym Door, deviceID 331) -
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

    // WhenWritingNull: AMAG's generated import types declare several "optional" fields (PIN,
    // ActiveDate, ExpiryDate, etc.) as non-nullable int/DateTime, not int?/DateTime? - sending a
    // literal JSON null for one (as our int?/DateTime? request DTOs naturally do when unset)
    // makes ASP.NET Core's model binder throw before the request reaches the endpoint handler,
    // let alone AMAG. Omitting null properties entirely lets those fields fall back to their type
    // default instead. Found live 2026-07-25 via the first-ever live add_cardholder attempt.
    private static readonly JsonSerializerOptions PostJsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private async Task<T?> PostAsync<T>(string url, object body)
    {
        using var response = await _http.PostAsJsonAsync(url, body, PostJsonOptions);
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
