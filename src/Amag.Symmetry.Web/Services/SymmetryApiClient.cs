using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Amag.Symmetry.Web.Models;

namespace Amag.Symmetry.Web.Services;

/// <summary>
/// Thin wrapper over the Amag.Symmetry.Api REST surface. No SOAP/WCF dependency here by design.
///
/// Reads AuthSessionState directly (rather than via an IHttpClientFactory DelegatingHandler)
/// because typed-client message handlers are resolved from IHttpClientFactory's own internally
/// rotated DI scope, not the current Blazor circuit's scope - a handler would silently see a
/// different AuthSessionState instance than the one Login/MainLayout use.
/// </summary>
public sealed class SymmetryApiClient
{
    private readonly HttpClient _http;
    private readonly AuthSessionState _session;

    // Several of AMAG's generated XML_... request types declare "optional" fields as non-nullable
    // int/DateTime, not int?/DateTime? (XML_ImportDataCardInfo.PIN/ActiveDate/ExpiryDate;
    // XML_ActivityRequest.SearchActivityCardHolderID) - sending a literal JSON null for one (as our
    // own int?/DateTime? request DTOs naturally do when unset) makes ASP.NET Core's model binder
    // throw before the request ever reaches the endpoint handler, let alone AMAG. Omitting null
    // properties entirely instead lets those fields fall back to their type default (0 /
    // DateTime.MinValue). First found live 2026-07-25 (add_cardholder's PIN field); the identical
    // failure mode reappeared live 2026-07-27 for SearchActivityCardHolderID once activity search
    // gained an optional cardHolderId filter, since the plain/unfiltered search path always sends
    // that field as null.
    private static readonly JsonSerializerOptions OmitNullFieldsJsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public SymmetryApiClient(HttpClient http, AuthSessionState session)
    {
        _http = http;
        _session = session;
    }

    private void SyncAuthHeaders()
    {
        _http.DefaultRequestHeaders.Remove("X-Amag-Username");
        _http.DefaultRequestHeaders.Remove("X-Amag-Password");
        if (_session.IsLoggedIn)
        {
            // Base64-encoded so passwords with special/non-ASCII characters survive
            // raw HTTP header transmission intact (found via live testing: a real
            // password with special characters was getting mangled as a literal header value).
            _http.DefaultRequestHeaders.Add("X-Amag-Username", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(_session.Username!)));
            _http.DefaultRequestHeaders.Add("X-Amag-Password", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(_session.Password!)));
        }
    }

    public async Task<bool> CheckAuthAsync()
    {
        var result = await GetAuthStatusAsync();
        return result.Authenticated;
    }

    public async Task<AuthStatusDto> GetAuthStatusAsync()
    {
        SyncAuthHeaders();
        return await _http.GetFromJsonAsync<AuthStatusDto>("/api/health/auth") ?? new AuthStatusDto(false, "");
    }

    public async Task<bool> HasDefaultCredentialsAsync()
    {
        SyncAuthHeaders();
        var result = await _http.GetFromJsonAsync<HasDefaultCredentialsDto>("/api/health/has-default-credentials");
        return result?.HasDefaultCredentials ?? false;
    }

    public async Task<DeviceDto[]> GetDevicesAsync(string? deviceType = null)
    {
        SyncAuthHeaders();
        var url = deviceType is null ? "/api/devices" : $"/api/devices?deviceType={deviceType}";
        return await _http.GetFromJsonAsync<DeviceDto[]>(url) ?? [];
    }

    public async Task<DeviceStatusDto[]> GetDeviceStatusAsync(int deviceId, string? deviceType = null)
    {
        SyncAuthHeaders();
        var url = deviceType is null
            ? $"/api/devices/{deviceId}/status"
            : $"/api/devices/{deviceId}/status?deviceType={deviceType}";
        return await _http.GetFromJsonAsync<DeviceStatusDto[]>(url) ?? [];
    }

    public async Task<DeviceStatusDto[]> GetDoorStatusAsync(int doorId)
    {
        SyncAuthHeaders();
        return await _http.GetFromJsonAsync<DeviceStatusDto[]>($"/api/doors/{doorId}/status") ?? [];
    }

    public async Task<AlarmDto[]> GetOutstandingAlarmsAsync()
    {
        SyncAuthHeaders();
        return await _http.GetFromJsonAsync<AlarmDto[]>("/api/alarms/outstanding") ?? [];
    }

    public async Task<SystemInfoDto?> GetSystemInfoAsync()
    {
        SyncAuthHeaders();
        return await _http.GetFromJsonAsync<SystemInfoDto>("/api/system/info");
    }

    public async Task<Dictionary<int, string>> GetCompanyNamesAsync()
    {
        var info = await GetSystemInfoAsync();
        return info?.Companies.ToDictionary(c => c.CompanyID, c => c.CompanyDescription) ?? [];
    }

    // Fetches every page (not a fixed cap) - live testing found a 30-second window alone can return
    // 24 system-wide records, so a single day easily exceeds any reasonable fixed cap and specific
    // buildings' activity can be missing entirely. Uses the /document endpoint's real bookmark
    // pagination (verified live 2026-07-24: page 2's first record picks up exactly where page 1
    // ended), with a safety cap on page count so a mistakenly huge date range can't run away -
    // Truncated is reported honestly rather than silently dropping data past the cap.
    //
    // pageSize=5000 (not e.g. 200): live-timed a 2-day system-wide fetch at 10,000 records - 200/page
    // took ~75s (50 round trips), 2000/page took ~10s, 5000/page took ~2.3s per page with no server-side
    // degradation up to 20,000/page tested. Per-call overhead dominates, not payload size, so far fewer
    // larger pages is strictly better: same 50-page safety cap now covers 250,000 records instead of
    // 10,000, while completing far faster for the common case that doesn't need every page.
    //
    // cardHolderId switches to AMAG's SearchbyCardHolderID search method - confirmed live 2026-07-27
    // that AMAG genuinely honors the date-range fields together with this search method too (not just
    // SearchfromDate): two adjacent-day requests against the same real cardholder returned two disjoint
    // result sets, each entirely within its requested day. Real server-side filter, not a
    // fetch-everything-then-guess. When null (the default), OmitNullFieldsJsonOptions omits
    // SearchActivityCardHolderID from the request entirely - sending it as JSON null 500s the API,
    // since XML_ActivityRequest's field is a non-nullable int (found live 2026-07-27, same root cause
    // as the PIN/ActiveDate/ExpiryDate bug from the cardholder mutation suite).
    public async Task<(ActivityDto[] Activities, bool Truncated)> SearchActivityAllPagesAsync(
        DateTime from, DateTime to, int? cardHolderId = null, int pageSize = 5000, int maxPages = 50,
        Action<int, int>? onPageFetched = null)
    {
        SyncAuthHeaders();
        var all = new List<ActivityDto>();
        string? bookmark = null;
        var truncated = false;
        var searchMethod = cardHolderId is not null ? "SearchbyCardHolderID" : "SearchfromDate";

        for (var page = 0; page < maxPages; page++)
        {
            var body = new ActivitySearchRequest(searchMethod, from, to, true, pageSize, bookmark, cardHolderId);
            var response = await _http.PostAsJsonAsync("/api/activity/search/document", body, OmitNullFieldsJsonOptions);
            response.EnsureSuccessStatusCode();
            var doc = await response.Content.ReadFromJsonAsync<ActivityDocumentDto>();
            if (doc is null || doc.Activities.Length == 0)
            {
                break;
            }

            all.AddRange(doc.Activities);
            onPageFetched?.Invoke(page + 1, all.Count);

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

        return (all.ToArray(), truncated);
    }

    // SEARCH_BY_LF_CARDHOLDER takes the numeric CardHolderID directly (verified live 2026-07-24 -
    // unlike SEARCH_BY_LF_READER/READERGROUP/FLOORGROUP, which are documented but don't function on
    // this server) - this is what lets us join an activity row's CardHolderID back to that person's
    // PersonalData (e.g. "Tenant") without needing to already know their name/card number.
    // Safe to call concurrently (unlike every other method here): builds its own HttpRequestMessage
    // with its own headers instead of mutating the shared _http.DefaultRequestHeaders via
    // SyncAuthHeaders(). That mutate-then-send pattern is fine when calls are sequential (the norm
    // everywhere else in this class), but concurrent Remove/Add on the same HttpRequestHeaders
    // collection is a race - this method exists specifically so ActivityLog's tenant-info lookups
    // can run several cardholders at once without corrupting shared header state.
    public async Task<CardHolderPersonalDataDto?> GetCardHolderPersonalDataAsync(int cardHolderId)
    {
        var body = new CardHolderSearchRequest("SEARCH_BY_LF_CARDHOLDER", [cardHolderId.ToString()], IncludeCardData: false, UsePagination: true, PageSize: 1, IncludePersonalData: true);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/cardholders/search")
        {
            Content = JsonContent.Create(body),
        };
        if (_session.IsLoggedIn)
        {
            request.Headers.Add("X-Amag-Username", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(_session.Username!)));
            request.Headers.Add("X-Amag-Password", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(_session.Password!)));
        }

        var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var results = await response.Content.ReadFromJsonAsync<CardHolderPersonalDataDto[]>();
        return results?.FirstOrDefault();
    }

    // Shows what a card can currently access, before granting/removing anything - uses the same
    // IncludeCardAccessRights flag and SEARCH_BY_LF_CARDHOLDER method already verified live for the
    // MCP check_cardholder_access_to_company tool.
    public async Task<CardHolderAccessDto?> GetCardHolderAccessRightsAsync(int cardHolderId)
    {
        SyncAuthHeaders();
        var body = new CardHolderSearchRequest("SEARCH_BY_LF_CARDHOLDER", [cardHolderId.ToString()], IncludeCardData: false, UsePagination: true, PageSize: 1, IncludeCardAccessRights: true);
        var response = await _http.PostAsJsonAsync("/api/cardholders/search", body);
        response.EnsureSuccessStatusCode();
        var results = await response.Content.ReadFromJsonAsync<CardHolderAccessDto[]>();
        return results?.FirstOrDefault();
    }

    public async Task<CardHolderDto[]> SearchCardHoldersAsync(string searchMethod, string? argument, int pageSize = 50, string cardStatus = "All")
    {
        SyncAuthHeaders();
        var body = new CardHolderSearchRequest(searchMethod, argument is null ? [] : [argument], IncludeCardData: true, UsePagination: true, PageSize: pageSize, SearchCardStatus: cardStatus);
        var response = await _http.PostAsJsonAsync("/api/cardholders/search", body);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CardHolderDto[]>() ?? [];
    }

    // Safety check required before any card-add operation, per explicit instruction: never let a
    // new/added card silently collide with an existing ACTIVE card sharing the same card number and
    // customer/facility code (the same two values AMAG's own SEARCH_BY_LF_CARDNUMBER search method
    // takes as its two Arguments - see the manual's enSearchMethod table). SearchCardStatus: Active
    // means only an active match counts as a collision; a card number reused after the original was
    // made inactive is fine.
    public async Task<bool> HasActiveCardWithNumberAsync(int cardNumber, int customerCode)
    {
        SyncAuthHeaders();
        var body = new CardHolderSearchRequest(
            "SEARCH_BY_LF_CARDNUMBER",
            [cardNumber.ToString(), customerCode.ToString()],
            IncludeCardData: true,
            UsePagination: true,
            PageSize: 10,
            SearchCardStatus: "Active");
        var response = await _http.PostAsJsonAsync("/api/cardholders/search", body);
        response.EnsureSuccessStatusCode();
        var results = await response.Content.ReadFromJsonAsync<CardHolderDto[]>() ?? [];
        return results.Any(c => c.CardInfo.Any(ci => ci.Active && ci.CardNumber == cardNumber));
    }

    // Wraps G4TImportCardHolderData (POST /api/cardholders/import) - the single method behind
    // add-cardholder, add-card, activate/deactivate, and grant/remove access rights. See
    // docs/live-verification-checklist.md for the field-mapping research and current live-test
    // status. ImportDataImmediately: true so the change applies right away rather than waiting for
    // Symmetry's next scheduled import pass.
    public async Task<(bool Success, ImportCardHolderStatusDocumentDto? Result, string? Error)> SubmitCardHolderImportAsync(ImportCardHolderRequest request)
    {
        SyncAuthHeaders();
        var body = new ImportCardHolderDocumentRequest(ImportDataImmediately: true, CardHolderImportData: [request]);
        var response = await _http.PostAsJsonAsync("/api/cardholders/import?confirm=true", body, OmitNullFieldsJsonOptions);
        if (!response.IsSuccessStatusCode)
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsDto>();
            return (false, null, problem?.Detail ?? $"HTTP {(int)response.StatusCode}");
        }

        var result = await response.Content.ReadFromJsonAsync<ImportCardHolderStatusDocumentDto>();
        var status = result?.CardHolderImportDataStatus?.FirstOrDefault();
        if (status is null || status.ImportResult.Equals("ImportSuccessful", StringComparison.OrdinalIgnoreCase))
        {
            return (true, result, null);
        }

        // "ImportRecord" is AMAG's neutral/echo default (enImportRecordResult value 0) - NOT a
        // real error code like the many specific named ones (CardAlreadyExists, InvalidCompanyID,
        // MoreThanOneCustomerCode, etc). Confirmed live 2026-07-25 both ways: one request reporting
        // this (description "Waiting Import") had actually succeeded; another reporting the exact
        // same thing had actually failed with "MoreThanOneCustomerCode" once checked via the
        // deferred status endpoint. AMAG's synchronous response here genuinely doesn't validate in
        // real time for this request type - poll the deferred status a few times (bounded, see
        // PollForDefinitiveStatusAsync) rather than guess either way after a single check.
        if (status.ImportResult.Equals("ImportRecord", StringComparison.OrdinalIgnoreCase) && result?.BatchReference is not null)
        {
            var deferredStatus = await PollForDefinitiveStatusAsync(result.BatchReference, request.ImportRequest);
            if (deferredStatus is not null)
            {
                return deferredStatus.ImportResult.Equals("ImportSuccessful", StringComparison.OrdinalIgnoreCase)
                    ? (true, result, null)
                    : (false, result, deferredStatus.ImportResultDescription ?? deferredStatus.ImportResult);
            }

            // Still inconclusive even after the full bounded retry budget - can't confirm either way.
            return (true, result, status.ImportResultDescription ?? status.ImportResult);
        }

        return (false, result, status.ImportResultDescription ?? status.ImportResult);
    }

    public async Task<ImportCardHolderStatusDocumentDto?> GetImportCardHolderDataStatusAsync(string batchReference)
    {
        SyncAuthHeaders();
        return await _http.GetFromJsonAsync<ImportCardHolderStatusDocumentDto>($"/api/imports/cardholder-status?batchReference={Uri.EscapeDataString(batchReference)}");
    }

    // Hard-bounded: exactly 4 attempts, increasing delays, ~15s total wall-clock time - this can
    // never hang or loop indefinitely. If AMAG still hasn't resolved the batch to a definitive
    // result (anything other than "ImportRecord") within that budget, this gives up and returns
    // null so the caller can report "still inconclusive" honestly rather than block forever.
    private static readonly int[] PollDelaysMs = [2000, 3000, 5000, 5000];

    private async Task<ImportCardHolderStatusDto?> PollForDefinitiveStatusAsync(string batchReference, string importRequest)
    {
        foreach (var delayMs in PollDelaysMs)
        {
            await Task.Delay(delayMs);
            var deferred = await GetImportCardHolderDataStatusAsync(batchReference);
            var deferredStatus = deferred?.CardHolderImportDataStatus?.FirstOrDefault(s => s.ImportRequest.Equals(importRequest, StringComparison.OrdinalIgnoreCase));
            if (deferredStatus is not null && !deferredStatus.ImportResult.Equals("ImportRecord", StringComparison.OrdinalIgnoreCase))
            {
                return deferredStatus;
            }
        }

        return null;
    }

    public async Task<LastReaderDto?> GetLastReaderUsedForCardHolderAsync(int cardHolderId)
    {
        SyncAuthHeaders();
        return await _http.GetFromJsonAsync<LastReaderDto>($"/api/cardholders/{cardHolderId}/last-reader");
    }

    public async Task<LastReaderDto[]> GetLastReadersUsedForCardHolderAsync(int cardHolderId, int count = 10)
    {
        SyncAuthHeaders();
        return await _http.GetFromJsonAsync<LastReaderDto[]>($"/api/cardholders/{cardHolderId}/last-readers?count={count}") ?? [];
    }

    public async Task<AntiPassbackZoneDto?> GetCurrentAntiPassbackZoneAsync(int cardHolderId)
    {
        SyncAuthHeaders();
        return await _http.GetFromJsonAsync<AntiPassbackZoneDto>($"/api/cardholders/{cardHolderId}/antipassback-zone/current");
    }

    public async Task<PersonalDataTitleDto[]> GetPersonalDataTitlesAsync(int companyId, bool visitors)
    {
        SyncAuthHeaders();
        return await _http.GetFromJsonAsync<PersonalDataTitleDto[]>($"/api/system/info/personal-data-titles?companyId={companyId}&visitors={visitors}") ?? [];
    }

    public async Task<ImportRecordRequestDto[]> GetImportRecordRequestsAsync()
    {
        SyncAuthHeaders();
        return await _http.GetFromJsonAsync<ImportRecordRequestDto[]>("/api/imports/record-requests") ?? [];
    }

    public async Task<(bool Success, string? Error)> VerifyLicenseAsync(string license)
    {
        SyncAuthHeaders();
        var response = await _http.PostAsJsonAsync("/api/system/license/verify", new VerifyLicenseRequest(license));
        if (response.IsSuccessStatusCode)
        {
            return (true, null);
        }

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsDto>();
        return (false, problem?.Detail ?? $"HTTP {(int)response.StatusCode}");
    }

    // Live-verified 2026-07-23 against a real reader (15821 Ventura - Gym Door, deviceID 331) -
    // see docs/live-verification-checklist.md. commandCode 18273 ("Grant Access") is confirmed
    // valid under MANUAL_COMMAND; TailInfoOption/TailStructureNumber match what GetCommands
    // reports for this command on every reader checked so far. This is the only mutating action
    // exposed anywhere in the Web UI - deliberately hardcoded to this one verified command, not a
    // generic "send any command" call.
    private const int GrantAccessCommandCode = 18273;

    public async Task<(bool Success, string? Error)> GrantAccessAsync(int deviceId)
    {
        SyncAuthHeaders();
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

        var response = await _http.PostAsJsonAsync("/api/devices/commands?confirm=true", body);
        if (response.IsSuccessStatusCode)
        {
            return (true, null);
        }

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsDto>();
        return (false, problem?.Detail ?? $"HTTP {(int)response.StatusCode}");
    }

    private sealed record ProblemDetailsDto(string? Title, string? Detail);
}
