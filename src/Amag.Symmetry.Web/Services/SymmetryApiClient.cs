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

    private sealed record AuthResult(bool Authenticated);
}
