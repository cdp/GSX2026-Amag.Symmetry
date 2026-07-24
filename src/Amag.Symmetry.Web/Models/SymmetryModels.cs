namespace Amag.Symmetry.Web.Models;

public record DeviceDto(int DeviceID, string DeviceDescription, string DeviceType, int CompanyID);

public record StatusItemDto(string StatusCode, string StatusDescription, int StatusID);

public record DeviceStatusDto(int DeviceID, string DeviceDescription, string DeviceType, StatusItemDto[] Status);

public record WhoDto(string FirstName, string LastName);

public record AlarmDto(
    int AlarmID,
    string What,
    string Where,
    string Company,
    int CompanyID,
    string When,
    int Priority,
    string AlarmStatus,
    WhoDto? Who);

public record VersionDto(string What, string MajorVersion, string MinorVersion, string ReleaseVersion, string BuildLevel, string OS);

public record SystemParametersDto(string SystemStartDate, string SystemEndDate, string CurrentDateAndTime);

public record CompanyDto(int CompanyID, string CompanyDescription);

public record SystemInfoDto(VersionDto[] Versions, SystemParametersDto Parameters, CompanyDto[] Companies);

public record ActivityDto(
    int CardHolderID,
    string Company,
    int CompanyID,
    string Where,
    string TxnConditionName,
    int Priority,
    string When,
    string? TimeZoneCode,
    WhoDto? Who);

public record ActivityDocumentDto(ActivityDto[] Activities, string? Bookmark);

public record PersonalDataEntryDto(string Data, int PersonalDataID);

public record CardHolderPersonalDataDto(int CardHolderID, int CompanyID, PersonalDataEntryDto[]? PersonalData);

public record CardInfoDto(string CardNumberString, bool Active, string ActiveDate, string ExpiryDate);

public record CardHolderDto(int CardHolderID, string FirstName, string LastName, int CompanyID, string EmployeeReference, CardInfoDto[] CardInfo);

public record LastReaderDto(int ReaderID, string ReaderDescription, string DateTimeOfTxn);

public record AntiPassbackZoneDto(int ReaderID, string ReaderDescription, int AntiPassbackZone);

public record PersonalDataTitleDto(int DataTitleID, string DataTitle, string FieldType, bool Mandatory);

public record ImportRecordRequestDto(string ImportRecordRequest, string ImportRecordRequestDescription);

public record ActivitySearchRequest(
    string ActivitySearchMethod,
    DateTime SearchActivityFromDateTime,
    DateTime SearchActivityToDateTime,
    bool UsePagination,
    int PageSize,
    string? Bookmark = null);

public record CardHolderSearchRequest(
    string SearchMethod,
    string[] Arguments,
    bool IncludeCardData,
    bool UsePagination,
    int PageSize,
    bool IncludePersonalData = false);

public record VerifyLicenseRequest(string License);

public record AuthStatusDto(bool Authenticated, string Username);

public record HasDefaultCredentialsDto(bool HasDefaultCredentials);

public record SendDeviceCommandRequest(
    int DeviceID,
    string DeviceType,
    string CommandType,
    int CommandCode,
    string TailInfoOption,
    int TailStructureNumber,
    int Value1,
    string Value2);
