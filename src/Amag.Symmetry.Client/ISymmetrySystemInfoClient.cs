using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client;

/// <summary>Misc read-only reference/system-info queries.</summary>
public interface ISymmetrySystemInfoClient
{
    Task<XML_SystemParameters> GetSystemParametersAsync();

    Task<XML_Version[]> GetVersionInformationAsync();

    Task<XML_Company[]> GetCompaniesAsync();

    Task<XML_AccessGroup[]> GetAccessGroupsAsync();

    Task<XML_TimeCode[]> GetTimeCodesAsync();

    Task<XML_BadgeFormat[]> GetBadgeFormatsAsync();

    Task<XML_DataTitle[]> GetPersonalDataTitlesAsync(XML_DataTitleRequest request);

    Task<XML_DeviceType[]> GetDeviceTypesAsync();

    Task<XML_DeviceType[]> GetAdminTypesAsync();

    Task<XML_CommandType[]> GetCommandTypesAsync();

    Task<XML_DeviceCommand[]> GetCommandsAsync(XML_GetDeviceCommandRequest request);

    Task<XML_CurrentAntiPassbackForCardHolder> GetCurrentAntiPassbackZoneAsync(XML_GetCurrentAntiPassbackZoneRequest request);

    Task<XML_ImportRecordRequest[]> GetImportRecordRequestsAsync();

    Task<XML_ImportDataCardHolderStatusDocument> GetImportCardHolderDataStatusAsync(XML_ImportDataCardHolderStatusDocument request);

    Task VerifyLicenseAsync(XML_VerifyLicense request);

    Task<XML_DeviceAlarmDef[]> GetDeviceAlarmsAsync(XML_DeviceRequest[] requests);

    Task<XML_AlarmActivityCategory[]> GetAlarmActivityCategoryAsync();
}
