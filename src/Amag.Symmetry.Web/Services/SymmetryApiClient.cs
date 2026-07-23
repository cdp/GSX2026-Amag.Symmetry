using System.Net.Http.Json;
using Amag.Symmetry.Web.Models;

namespace Amag.Symmetry.Web.Services;

/// <summary>Thin wrapper over the Amag.Symmetry.Api REST surface. No SOAP/WCF dependency here by design.</summary>
public sealed class SymmetryApiClient
{
    private readonly HttpClient _http;

    public SymmetryApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<bool> CheckAuthAsync()
    {
        var result = await _http.GetFromJsonAsync<AuthResult>("/api/health/auth");
        return result?.Authenticated ?? false;
    }

    public async Task<DeviceDto[]> GetDevicesAsync(string? deviceType = null)
    {
        var url = deviceType is null ? "/api/devices" : $"/api/devices?deviceType={deviceType}";
        return await _http.GetFromJsonAsync<DeviceDto[]>(url) ?? [];
    }

    public async Task<DeviceStatusDto[]> GetDeviceStatusAsync(int deviceId, string? deviceType = null)
    {
        var url = deviceType is null
            ? $"/api/devices/{deviceId}/status"
            : $"/api/devices/{deviceId}/status?deviceType={deviceType}";
        return await _http.GetFromJsonAsync<DeviceStatusDto[]>(url) ?? [];
    }

    public async Task<DeviceStatusDto[]> GetDoorStatusAsync(int doorId)
    {
        return await _http.GetFromJsonAsync<DeviceStatusDto[]>($"/api/doors/{doorId}/status") ?? [];
    }

    public async Task<AlarmDto[]> GetOutstandingAlarmsAsync()
    {
        return await _http.GetFromJsonAsync<AlarmDto[]>("/api/alarms/outstanding") ?? [];
    }

    public async Task<SystemInfoDto?> GetSystemInfoAsync()
    {
        return await _http.GetFromJsonAsync<SystemInfoDto>("/api/system/info");
    }

    public async Task<Dictionary<int, string>> GetCompanyNamesAsync()
    {
        var info = await GetSystemInfoAsync();
        return info?.Companies.ToDictionary(c => c.CompanyID, c => c.CompanyDescription) ?? [];
    }

    public async Task<ActivityDto[]> SearchActivityAsync(DateTime from, DateTime to, int pageSize = 50)
    {
        var body = new ActivitySearchRequest("SearchfromDate", from, to, true, pageSize);
        var response = await _http.PostAsJsonAsync("/api/activity/search", body);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ActivityDto[]>() ?? [];
    }

    public async Task<CardHolderDto[]> SearchCardHoldersAsync(string searchMethod, string? argument, int pageSize = 50)
    {
        var body = new CardHolderSearchRequest(searchMethod, argument is null ? [] : [argument], IncludeCardData: true, UsePagination: true, PageSize: pageSize);
        var response = await _http.PostAsJsonAsync("/api/cardholders/search", body);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CardHolderDto[]>() ?? [];
    }

    public async Task<LastReaderDto?> GetLastReaderUsedForCardHolderAsync(int cardHolderId)
    {
        return await _http.GetFromJsonAsync<LastReaderDto>($"/api/cardholders/{cardHolderId}/last-reader");
    }

    public async Task<LastReaderDto[]> GetLastReadersUsedForCardHolderAsync(int cardHolderId, int count = 10)
    {
        return await _http.GetFromJsonAsync<LastReaderDto[]>($"/api/cardholders/{cardHolderId}/last-readers?count={count}") ?? [];
    }

    public async Task<AntiPassbackZoneDto?> GetCurrentAntiPassbackZoneAsync(int cardHolderId)
    {
        return await _http.GetFromJsonAsync<AntiPassbackZoneDto>($"/api/cardholders/{cardHolderId}/antipassback-zone/current");
    }

    public async Task<PersonalDataTitleDto[]> GetPersonalDataTitlesAsync(int companyId, bool visitors)
    {
        return await _http.GetFromJsonAsync<PersonalDataTitleDto[]>($"/api/system/info/personal-data-titles?companyId={companyId}&visitors={visitors}") ?? [];
    }

    public async Task<ImportRecordRequestDto[]> GetImportRecordRequestsAsync()
    {
        return await _http.GetFromJsonAsync<ImportRecordRequestDto[]>("/api/imports/record-requests") ?? [];
    }

    public async Task<(bool Success, string? Error)> VerifyLicenseAsync(string license)
    {
        var response = await _http.PostAsJsonAsync("/api/system/license/verify", new VerifyLicenseRequest(license));
        if (response.IsSuccessStatusCode)
        {
            return (true, null);
        }

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsDto>();
        return (false, problem?.Detail ?? $"HTTP {(int)response.StatusCode}");
    }

    private sealed record AuthResult(bool Authenticated);

    private sealed record ProblemDetailsDto(string? Title, string? Detail);
}
