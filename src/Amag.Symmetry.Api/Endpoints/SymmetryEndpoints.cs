using Amag.Symmetry.Client;
using Amag.Symmetry.Client.Generated;
using Microsoft.Extensions.Options;

namespace Amag.Symmetry.Api.Endpoints;

public static class SymmetryEndpoints
{
    public static void MapSymmetryEndpoints(this WebApplication app)
    {
        MapHealth(app);
        MapDevices(app);
        MapCardHolders(app);
        MapAlarmsAndActivity(app);
        MapTransactions(app);
        MapSystemInfo(app);
        MapImports(app);
    }

    private static void MapHealth(WebApplication app)
    {
        app.MapGet("/api/health/auth", async (ISymmetryAuthClient auth, ISymmetryCredentialsProvider credentials) =>
        {
            var ok = await auth.LoginAsync();
            var (username, _) = credentials.GetCredentials();
            return Results.Ok(new { authenticated = ok, username });
        })
        .WithName("CheckAuth");

        // Checks the configured default (env var / user-secrets) credentials specifically -
        // NOT whatever a per-request header might override, so the Web UI can tell whether
        // login is required or a service-account fallback exists.
        app.MapGet("/api/health/has-default-credentials", (IOptions<SymmetryClientOptions> options) =>
        {
            return Results.Ok(new { hasDefaultCredentials = !string.IsNullOrEmpty(options.Value.Username) });
        })
        .WithName("HasDefaultCredentials");
    }

    private static void MapDevices(WebApplication app)
    {
        app.MapGet("/api/devices", async (ISymmetryDeviceClient devices, enDeviceTypes? deviceType) =>
        {
            var request = new XML_DeviceRequest();
            if (deviceType is not null)
            {
                request.DeviceType = deviceType.Value;
            }
            var result = await devices.GetDevicesAsync(request);
            return Results.Ok(result);
        })
        .WithName("GetDevices");

        app.MapGet("/api/devices/{deviceId:int}/status", async (int deviceId, enDeviceTypes? deviceType, ISymmetryDeviceClient devices) =>
        {
            var result = await devices.GetDeviceStatusAsync(new[]
            {
                new XML_DeviceRequest { DeviceID = deviceId, DeviceType = deviceType ?? enDeviceTypes.READER_DEVICE },
            });
            return Results.Ok(result);
        })
        .WithName("GetDeviceStatus");

        app.MapGet("/api/doors/{doorId:int}/status", async (int doorId, ISymmetryDeviceClient devices) =>
        {
            var result = await devices.GetDoorStatusAsync(new[]
            {
                new XML_DeviceRequest { DeviceID = doorId, DeviceType = enDeviceTypes.DOOR_DEVICE },
            });
            return Results.Ok(result);
        })
        .WithName("GetDoorStatus");

        app.MapGet("/api/devices/{deviceId:int}/alarm-definitions", async (int deviceId, enDeviceTypes? deviceType, ISymmetrySystemInfoClient systemInfo) =>
        {
            var result = await systemInfo.GetDeviceAlarmsAsync(new[]
            {
                new XML_DeviceRequest { DeviceID = deviceId, DeviceType = deviceType ?? enDeviceTypes.READER_DEVICE },
            });
            return Results.Ok(result);
        })
        .WithName("GetDeviceAlarmDefinitions");

        app.MapGet("/api/devices/{deviceId:int}/commands", async (int deviceId, enDeviceTypes? deviceType, enCommandType? commandType, ISymmetrySystemInfoClient systemInfo) =>
        {
            // AMAG's own manual warns against querying with ALL_COMMAND: "the type of the commands
            // returned will not be known". A caller then has no confirmed CommandType to pass back to
            // SendDeviceCommand and is forced to guess - which contributed to a real production incident
            // (see docs/live-verification-checklist.md). Require an explicit, specific CommandType instead.
            if (commandType is null or enCommandType.ALL_COMMAND)
            {
                return Results.Problem(
                    title: "commandType is required",
                    detail: "Pass an explicit commandType (e.g. MANUAL_COMMAND, CONDITIONAL_COMMAND, or SCHEDULED_COMMAND) - ALL_COMMAND or omitting it means the type of the commands returned won't be known, per AMAG's own documentation, so there'd be no confirmed CommandType to use with SendDeviceCommand afterward.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var result = await systemInfo.GetCommandsAsync(new XML_GetDeviceCommandRequest
            {
                DeviceID = deviceId,
                DeviceType = deviceType ?? enDeviceTypes.READER_DEVICE,
                CommandType = commandType.Value,
            });
            return Results.Ok(result);
        })
        .WithName("GetDeviceCommands");
    }

    private static void MapCardHolders(WebApplication app)
    {
        // Cardholder search is inherently a rich, multi-field query (search method + arguments),
        // not a simple ID lookup - accepted as a JSON body rather than flattened into query params.
        app.MapPost("/api/cardholders/search", async (XML_CardHolderRequest request, ISymmetryCardHolderClient cardHolders) =>
        {
            ApplyDefaultDateRange(request);
            var result = await cardHolders.GetCardHolderInformationAsync(request);
            return Results.Ok(result);
        })
        .WithName("SearchCardHolders");

        app.MapPost("/api/cardholders/search/document", async (XML_CardHolderRequest request, ISymmetryCardHolderClient cardHolders) =>
        {
            ApplyDefaultDateRange(request);
            var result = await cardHolders.GetCardHolderInformationDocumentAsync(request);
            return Results.Ok(result);
        })
        .WithName("SearchCardHoldersPaginated");

        app.MapGet("/api/cardholders/{cardHolderId:int}/last-reader", async (int cardHolderId, ISymmetryAlarmActivityClient alarms) =>
        {
            var result = await alarms.GetLastReaderUsedForCardHolderAsync(new XML_LastReaderUsedForCardHolderRequest { CardHolderID = cardHolderId });
            return Results.Ok(result);
        })
        .WithName("GetLastReaderUsedForCardHolder");

        app.MapGet("/api/cardholders/{cardHolderId:int}/last-readers", async (int cardHolderId, ISymmetryAlarmActivityClient alarms, int count = 10) =>
        {
            var result = await alarms.GetLastReadersUsedForCardHolderAsync(new XML_LastReadersUsedForCardHolderRequest
            {
                CardHolderID = cardHolderId,
                NumberOfTransactions = count <= 0 ? 10 : count,
            });
            return Results.Ok(result);
        })
        .WithName("GetLastReadersUsedForCardHolder");

        app.MapGet("/api/cardholders/{cardHolderId:int}/antipassback-zone/current", async (int cardHolderId, ISymmetrySystemInfoClient systemInfo) =>
        {
            var result = await systemInfo.GetCurrentAntiPassbackZoneAsync(new XML_GetCurrentAntiPassbackZoneRequest { CardHolderID = cardHolderId });
            return Results.Ok(result);
        })
        .WithName("GetCurrentAntiPassbackZone");
    }

    /// <summary>
    /// AMAG's server always applies ActiveDateTime/InactiveDateTime as a filter (per the manual),
    /// so leaving them at .NET's default(DateTime) sends 0001-01-01 - a date SQL Server's datetime
    /// type can't represent, which surfaces as a SOAP fault (or silently zeroes out results
    /// depending on the query path). Default to a wide, safely-representable range when unset.
    /// </summary>
    private static void ApplyDefaultDateRange(XML_CardHolderRequest request)
    {
        if (request.ActiveDateTime == default)
        {
            request.ActiveDateTime = new DateTime(1990, 1, 1);
        }

        if (request.InactiveDateTime == default)
        {
            request.InactiveDateTime = new DateTime(2100, 1, 1);
        }
    }

    private static void MapAlarmsAndActivity(WebApplication app)
    {
        app.MapGet("/api/alarms/outstanding", async (ISymmetryAlarmActivityClient alarms) =>
        {
            var result = await alarms.GetOutstandingAlarmsAsync(new XML_AlarmRequest());
            return Results.Ok(result);
        })
        .WithName("GetOutstandingAlarms");

        app.MapPost("/api/alarms/outstanding/document", async (XML_AlarmRequest request, ISymmetryAlarmActivityClient alarms) =>
        {
            var result = await alarms.GetOutstandingAlarmsDocumentAsync(request);
            return Results.Ok(result);
        })
        .WithName("GetOutstandingAlarmsPaginated");

        // Activity search is a rich, multi-field query (date range, txn ID, card holder, etc.) -
        // accepted as a JSON body rather than flattened into query params.
        app.MapPost("/api/activity/search", async (XML_ActivityRequest request, ISymmetryAlarmActivityClient alarms) =>
        {
            var result = await alarms.GetActivityAsync(request);
            return Results.Ok(result);
        })
        .WithName("SearchActivity");

        app.MapPost("/api/activity/search/document", async (XML_ActivityRequest request, ISymmetryAlarmActivityClient alarms) =>
        {
            var result = await alarms.GetActivityDocumentAsync(request);
            return Results.Ok(result);
        })
        .WithName("SearchActivityPaginated");
    }

    private static void MapTransactions(WebApplication app)
    {
        app.MapGet("/api/readers/{readerId:int}/transactions/last", async (int readerId, ISymmetryAlarmActivityClient alarms, int count = 10) =>
        {
            var result = await alarms.GetLastCardTransactionsForAReaderAsync(new XML_LastCardTransactionsForAReaderRequest
            {
                ReaderID = readerId,
                NumberOfTransactions = count <= 0 ? 10 : count,
            });
            return Results.Ok(result);
        })
        .WithName("GetLastTransactionsForReader");

        app.MapGet("/api/reader-groups/{groupId:int}/transactions/last", async (int groupId, ISymmetryAlarmActivityClient alarms, int count = 10) =>
        {
            var result = await alarms.GetLastCardTransactionsForAReaderGroupAsync(new XML_LastCardTransactionsForAReaderGroupRequest
            {
                ReaderGroupID = groupId,
                NumberOfTransactions = count <= 0 ? 10 : count,
            });
            return Results.Ok(result);
        })
        .WithName("GetLastTransactionsForReaderGroup");
    }

    private static void MapSystemInfo(WebApplication app)
    {
        app.MapGet("/api/system/info", async (ISymmetrySystemInfoClient systemInfo) =>
        {
            var versions = await systemInfo.GetVersionInformationAsync();
            var parameters = await systemInfo.GetSystemParametersAsync();
            var companies = await systemInfo.GetCompaniesAsync();
            var accessGroups = await systemInfo.GetAccessGroupsAsync();
            var timeCodes = await systemInfo.GetTimeCodesAsync();
            var badgeFormats = await systemInfo.GetBadgeFormatsAsync();
            var deviceTypes = await systemInfo.GetDeviceTypesAsync();
            var adminTypes = await systemInfo.GetAdminTypesAsync();
            var commandTypes = await systemInfo.GetCommandTypesAsync();
            var alarmActivityCategories = await systemInfo.GetAlarmActivityCategoryAsync();

            return Results.Ok(new
            {
                versions,
                parameters,
                companies,
                accessGroups,
                timeCodes,
                badgeFormats,
                deviceTypes,
                adminTypes,
                commandTypes,
                alarmActivityCategories,
            });
        })
        .WithName("GetSystemInfo");

        app.MapGet("/api/system/info/personal-data-titles", async (int companyId, bool visitors, ISymmetrySystemInfoClient systemInfo) =>
        {
            var result = await systemInfo.GetPersonalDataTitlesAsync(new XML_DataTitleRequest { CompanyID = companyId, Visitors = visitors });
            return Results.Ok(result);
        })
        .WithName("GetPersonalDataTitles");
    }

    private static void MapImports(WebApplication app)
    {
        app.MapGet("/api/imports/record-requests", async (ISymmetrySystemInfoClient systemInfo) =>
        {
            var result = await systemInfo.GetImportRecordRequestsAsync();
            return Results.Ok(result);
        })
        .WithName("GetImportRecordRequests");

        app.MapGet("/api/imports/cardholder-status", async (string batchReference, ISymmetrySystemInfoClient systemInfo) =>
        {
            var result = await systemInfo.GetImportCardHolderDataStatusAsync(new XML_ImportDataCardHolderStatusDocument { BatchReference = batchReference });
            return Results.Ok(result);
        })
        .WithName("GetImportCardHolderDataStatus");

        app.MapPost("/api/system/license/verify", async (VerifyLicenseBody body, ISymmetrySystemInfoClient systemInfo) =>
        {
            await systemInfo.VerifyLicenseAsync(new XML_VerifyLicense { License = body.License });
            return Results.Ok();
        })
        .WithName("VerifyLicense");
    }
}

public record VerifyLicenseBody(string License);
