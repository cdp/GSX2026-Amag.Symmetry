namespace Amag.Symmetry.Mcp;

public record AuthStatusDto(bool Authenticated, string Username);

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

public record ActivityDto(
    int CardHolderID,
    string Company,
    int CompanyID,
    string Where,
    string TxnConditionName,
    int Priority,
    string When,
    WhoDto? Who);

public record CardInfoDto(string CardNumberString, bool Active, string ActiveDate, string ExpiryDate);

public record CardHolderDto(int CardHolderID, string FirstName, string LastName, int CompanyID, string EmployeeReference, CardInfoDto[] CardInfo);

public record LastReaderDto(int ReaderID, string ReaderDescription, string DateTimeOfTxn);

public record AntiPassbackZoneDto(int ReaderID, string ReaderDescription, int AntiPassbackZone);

public record VersionDto(string What, string MajorVersion, string MinorVersion, string ReleaseVersion, string BuildLevel, string OS);

public record SystemParametersDto(string SystemStartDate, string SystemEndDate, string CurrentDateAndTime);

public record CompanyDto(int CompanyID, string CompanyDescription);

public record SystemInfoDto(VersionDto[] Versions, SystemParametersDto Parameters, CompanyDto[] Companies);

public record ActivitySearchRequest(
    string ActivitySearchMethod,
    DateTime SearchActivityFromDateTime,
    DateTime SearchActivityToDateTime,
    bool UsePagination,
    int PageSize,
    string? Bookmark = null);

public record ActivityDocumentDto(ActivityDto[] Activities, string? Bookmark);

public record ActivitySearchResultDto(ActivityDto[] Activities, bool Truncated);

public record CardHolderSearchRequest(string SearchMethod, string[] Arguments, bool IncludeCardData, bool UsePagination, int PageSize, bool IncludeCardAccessRights = false);

public record CardAccessReaderDto(int ReaderID, string ReaderDescription, int CompanyID, bool Enabled, bool Valid);

public record CardAccessReaderGroupDto(int ReaderGroupID, string ReaderGroupDescription, int CompanyID, bool Enabled, bool Valid);

public record CardAccessGroupDto(
    int AccessGroupID,
    string AccessGroupDescription,
    int CompanyID,
    bool Enabled,
    bool Valid,
    CardAccessReaderDto[]? Readers,
    CardAccessReaderGroupDto[]? ReaderGroups);

public record CardHolderAccessDto(
    int CardHolderID,
    string FirstName,
    string LastName,
    int CompanyID,
    CardAccessGroupDto[]? AccessGroups,
    CardAccessReaderGroupDto[]? ReaderGroups,
    CardAccessReaderDto[]? Readers);

public record CompanyAccessGrantDto(string GrantType, int GrantId, string GrantDescription, bool Enabled, bool Valid);

public record CardholderCompanyAccessDto(
    int CardHolderID,
    string FirstName,
    string LastName,
    int HomeCompanyID,
    bool HasAccessToCompany,
    CompanyAccessGrantDto[] MatchingGrants);

public record SendDeviceCommandRequest(
    int DeviceID,
    string DeviceType,
    string CommandType,
    int CommandCode,
    string TailInfoOption,
    int TailStructureNumber,
    int Value1,
    string Value2);
