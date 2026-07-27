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
    int CardNumber,
    string? CardNumberString,
    WhoDto? Who);

public record CardInfoDto(int CardNumber, string CardNumberString, bool Active, string ActiveDate, string ExpiryDate, string? InactiveComment, int CustomerCode = 0);

public record CardHolderDto(int CardHolderID, string FirstName, string LastName, int CompanyID, string EmployeeReference, CardInfoDto[] CardInfo);

public record LastReaderDto(int ReaderID, string ReaderDescription, string DateTimeOfTxn);

public record AntiPassbackZoneDto(int ReaderID, string ReaderDescription, int AntiPassbackZone);

public record VersionDto(string What, string MajorVersion, string MinorVersion, string ReleaseVersion, string BuildLevel, string OS);

public record SystemParametersDto(string SystemStartDate, string SystemEndDate, string CurrentDateAndTime);

public record CompanyDto(int CompanyID, string CompanyDescription);

public record TimeCodeDto(int TimeCodeID, string TimeCodeDescription, int CompanyID);

public record AccessGroupDto(int AccessGroupID, string AccessGroupDescription, int CompanyID);

public record SystemInfoDto(
    VersionDto[] Versions,
    SystemParametersDto Parameters,
    CompanyDto[] Companies,
    TimeCodeDto[]? TimeCodes = null,
    AccessGroupDto[]? AccessGroups = null);

public record ActivitySearchRequest(
    string ActivitySearchMethod,
    DateTime SearchActivityFromDateTime,
    DateTime SearchActivityToDateTime,
    bool UsePagination,
    int PageSize,
    string? Bookmark = null);

public record ActivityDocumentDto(ActivityDto[] Activities, string? Bookmark);

public record ActivitySearchResultDto(ActivityDto[] Activities, bool Truncated);

public record CardHolderSearchRequest(
    string SearchMethod,
    string[] Arguments,
    bool IncludeCardData,
    bool UsePagination,
    int PageSize,
    bool IncludeCardAccessRights = false,
    bool IncludePersonalData = false,
    string SearchCardStatus = "All");

public record PersonalDataEntryDto(string Data, int PersonalDataID);

public record CardHolderPersonalDataDto(int CardHolderID, int CompanyID, string FirstName, string LastName, PersonalDataEntryDto[]? PersonalData);

public record PersonalDataTitleDto(int DataTitleID, string DataTitle, string FieldType, bool Mandatory);

public record PersonalDetailEntryDto(string Title, string Value);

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

// Field names below match AMAG's XML_ImportDataCardHolderDocument/XML_ImportDataCardHolder/
// XML_ImportDataCardInfo/XML_ImportDataAccessRights/XML_ImportDataCardHolderStatusDocument schema
// exactly (see the manual, "G4TImportCardHolderData", pages 83-100) so JSON binds correctly against
// /api/cardholders/import, which accepts the raw generated type - only a subset of that type's many
// optional fields are modeled here, matching what this project's tools actually need.
public record ImportCardInfoRequest(
    int CardNumber,
    DateTime? ActiveDate,
    DateTime? ExpiryDate,
    int? PIN,
    string? InactiveComment,
    int CustomerCode = 0);

public record ImportAccessRightRequest(
    int? TimeCodeID,
    int? AccessGroupID,
    int? ReaderID,
    int? ReaderGroupID,
    int? AreaID);

public record ImportCardHolderRequest(
    string ImportRequest,
    string LastName,
    string FirstName,
    string? InitLet,
    string? EmployeeReference,
    int CompanyID,
    bool AssignDefaultBadge,
    ImportCardInfoRequest[]? ImportDataCardInfo,
    ImportAccessRightRequest[]? ImportDataAccessRights);

public record ImportCardHolderDocumentRequest(
    bool ImportDataImmediately,
    ImportCardHolderRequest[] CardHolderImportData);

public record ImportCardHolderStatusDto(
    int CompanyID,
    string? EmployeeReference,
    string? FirstName,
    string? LastName,
    string ImportRequest,
    string ImportResult,
    string? ImportResultDescription);

public record ImportCardHolderStatusDocumentDto(
    string? BatchReference,
    ImportCardHolderStatusDto[]? CardHolderImportDataStatus);
