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
    string When,
    int Priority,
    string AlarmStatus,
    WhoDto? Who);

public record VersionDto(string What, string MajorVersion, string MinorVersion, string ReleaseVersion, string BuildLevel, string OS);

public record SystemParametersDto(string SystemStartDate, string SystemEndDate, string CurrentDateAndTime);

public record CompanyDto(int CompanyID, string CompanyDescription);

public record SystemInfoDto(VersionDto[] Versions, SystemParametersDto Parameters, CompanyDto[] Companies);
