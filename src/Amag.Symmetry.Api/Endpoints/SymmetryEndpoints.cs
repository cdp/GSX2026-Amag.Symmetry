using Amag.Symmetry.Client;
using Amag.Symmetry.Client.Generated;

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
    }

    private static void MapHealth(WebApplication app)
    {
        app.MapGet("/api/health/auth", async (ISymmetryAuthClient auth) =>
        {
            var ok = await auth.LoginAsync();
            return Results.Ok(new { authenticated = ok });
        })
        .WithName("CheckAuth");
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
    }

    private static void MapCardHolders(WebApplication app)
    {
        // Cardholder search is inherently a rich, multi-field query (search method + arguments),
        // not a simple ID lookup - accepted as a JSON body rather than flattened into query params.
        app.MapPost("/api/cardholders/search", async (XML_CardHolderRequest request, ISymmetryCardHolderClient cardHolders) =>
        {
            var result = await cardHolders.GetCardHolderInformationAsync(request);
            return Results.Ok(result);
        })
        .WithName("SearchCardHolders");

        app.MapPost("/api/cardholders/search/document", async (XML_CardHolderRequest request, ISymmetryCardHolderClient cardHolders) =>
        {
            var result = await cardHolders.GetCardHolderInformationDocumentAsync(request);
            return Results.Ok(result);
        })
        .WithName("SearchCardHoldersPaginated");
    }

    private static void MapAlarmsAndActivity(WebApplication app)
    {
        app.MapGet("/api/alarms/outstanding", async (ISymmetryAlarmActivityClient alarms) =>
        {
            var result = await alarms.GetOutstandingAlarmsAsync(new XML_AlarmRequest());
            return Results.Ok(result);
        })
        .WithName("GetOutstandingAlarms");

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
    }
}
