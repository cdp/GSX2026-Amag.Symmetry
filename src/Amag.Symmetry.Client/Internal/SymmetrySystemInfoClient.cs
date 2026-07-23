using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client.Internal;

internal sealed class SymmetrySystemInfoClient : ISymmetrySystemInfoClient
{
    private readonly SymmetryOperationRunner _runner;

    public SymmetrySystemInfoClient(SymmetryOperationRunner runner)
    {
        _runner = runner;
    }

    public Task<XML_SystemParameters> GetSystemParametersAsync() =>
        _runner.RunAsync(c => c.G4TGetSystemParametersAsync());

    public Task<XML_Version[]> GetVersionInformationAsync() =>
        _runner.RunAsync(c => c.G4TGetVersionInformationAsync());

    public Task<XML_Company[]> GetCompaniesAsync() =>
        _runner.RunAsync(c => c.G4TGetCompaniesAsync());

    public Task<XML_AccessGroup[]> GetAccessGroupsAsync() =>
        _runner.RunAsync(c => c.G4TGetAccessGroupsAsync());

    public Task<XML_TimeCode[]> GetTimeCodesAsync() =>
        _runner.RunAsync(c => c.G4TGetTimeCodesAsync());

    public Task<XML_BadgeFormat[]> GetBadgeFormatsAsync() =>
        _runner.RunAsync(c => c.G4TGetBadgeFormatsAsync());

    public Task<XML_DataTitle[]> GetPersonalDataTitlesAsync(XML_DataTitleRequest request) =>
        _runner.RunAsync(c => c.G4TGetPersonalDataTitlesAsync(request));

    public Task<XML_DeviceType[]> GetDeviceTypesAsync() =>
        _runner.RunAsync(c => c.G4TGetDeviceTypesAsync());

    public Task<XML_DeviceType[]> GetAdminTypesAsync() =>
        _runner.RunAsync(c => c.G4TGetAdminTypesAsync());

    public Task<XML_CommandType[]> GetCommandTypesAsync() =>
        _runner.RunAsync(c => c.G4TGetCommandTypesAsync());

    public Task<XML_DeviceCommand[]> GetCommandsAsync(XML_GetDeviceCommandRequest request) =>
        _runner.RunAsync(c => c.G4TGetCommandsAsync(request));

    public Task<XML_CurrentAntiPassbackForCardHolder> GetCurrentAntiPassbackZoneAsync(XML_GetCurrentAntiPassbackZoneRequest request) =>
        _runner.RunAsync(c => c.G4TGetCurrentAntiPassbackZoneAsync(request));

    public Task<XML_ImportRecordRequest[]> GetImportRecordRequestsAsync() =>
        _runner.RunAsync(c => c.G4TGetImportRecordRequestsAsync());

    public Task<XML_ImportDataCardHolderStatusDocument> GetImportCardHolderDataStatusAsync(XML_ImportDataCardHolderStatusDocument request) =>
        _runner.RunAsync(c => c.G4TGetImportCardHolderDataStatusAsync(request));

    public Task VerifyLicenseAsync(XML_VerifyLicense request) =>
        _runner.RunAsync(c => c.G4TVerifyLicenseAsync(request));

    public Task<XML_DeviceAlarmDef[]> GetDeviceAlarmsAsync(XML_DeviceRequest[] requests) =>
        _runner.RunAsync(c => c.G4TGetDeviceAlarmsAsync(requests));

    public Task<XML_AlarmActivityCategory[]> GetAlarmActivityCategoryAsync() =>
        _runner.RunAsync(c => c.G4TGetAlarmActivityCategoryAsync());
}
