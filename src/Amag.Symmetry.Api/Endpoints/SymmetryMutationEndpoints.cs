using Amag.Symmetry.Api.DemoMode;
using Amag.Symmetry.Api.ErrorHandling;
using Amag.Symmetry.Client;
using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Api.Endpoints;

public record ClearAlarmBody(enAlarmAction AlarmAction, string? Message);
public record RenameDeviceBody(string DeviceName, enDeviceTypes DeviceType);
public record AntipassbackBody(int ReaderId);

public static class SymmetryMutationEndpoints
{
    public static void MapSymmetryMutationEndpoints(this WebApplication app)
    {
        MapAlarmMutations(app);
        MapAccessManagement(app);
        MapDeviceCommands(app);
    }

    private static void MapAlarmMutations(WebApplication app)
    {
        app.MapPost("/api/alarms/{alarmId:int}/clear", async (int alarmId, ClearAlarmBody body, ISymmetryAlarmMutationClient alarms, ILogger<Program> logger) =>
        {
            var request = new XML_AlarmClearRequest { AlarmID = alarmId, AlarmAction = body.AlarmAction, Message = body.Message ?? string.Empty };
            var result = await alarms.ClearOutstandingAlarmAsync(new[] { request });
            logger.LogInformation("Cleared alarm {AlarmId} with action {AlarmAction}", alarmId, body.AlarmAction);
            return Results.Ok(result);
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("ClearOutstandingAlarm");

        app.MapPost("/api/alarms/import", async (XML_Alarm[] body, ISymmetryAlarmMutationClient alarms, ILogger<Program> logger) =>
        {
            await alarms.AddAlarmsAsync(body);
            logger.LogInformation("Imported {Count} alarm(s) via G4TAddAlarms", body.Length);
            return Results.Ok();
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("AddAlarms");

        app.MapPost("/api/alarms/import-with-command-line", async (XML_AlarmCommandLine[] body, ISymmetryAlarmMutationClient alarms, ILogger<Program> logger) =>
        {
            await alarms.AddAlarmsWithCommandLineAsync(body);
            logger.LogInformation("Imported {Count} alarm(s) via G4TAddAlarmsWithCommandLine", body.Length);
            return Results.Ok();
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("AddAlarmsWithCommandLine");

        app.MapPost("/api/alarms/import-extended", async (XML_ExtendedAlarm[] body, ISymmetryAlarmMutationClient alarms, ILogger<Program> logger) =>
        {
            await alarms.AddExtendedAlarmsAsync(body);
            logger.LogInformation("Imported {Count} alarm(s) via G4TAddExtendedAlarms", body.Length);
            return Results.Ok();
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("AddExtendedAlarms");

        app.MapPut("/api/alarms/categories", async (XML_AlarmActivityCategory[] body, ISymmetryAlarmMutationClient alarms, ILogger<Program> logger) =>
        {
            await alarms.SetAlarmActivityCategoryAsync(body);
            logger.LogInformation("Set {Count} alarm activity categor(y/ies)", body.Length);
            return Results.Ok();
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("SetAlarmActivityCategory");
    }

    private static void MapAccessManagement(WebApplication app)
    {
        app.MapPost("/api/cardholders/import", async (XML_ImportDataCardHolderDocument body, ISymmetryAccessManagementClient access, ILogger<Program> logger) =>
        {
            var result = await access.ImportCardHolderDataAsync(body);
            logger.LogInformation("Submitted cardholder import");
            return Results.Ok(result);
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("ImportCardHolderData");

        app.MapPut("/api/access-codes", async (XML_EditAccessCodeDocument body, ISymmetryAccessManagementClient access, ILogger<Program> logger) =>
        {
            await access.EditAccessCodeAsync(body);
            logger.LogInformation("Edited access code(s)");
            return Results.Ok();
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("EditAccessCode");

        app.MapPut("/api/floor-groups", async (XML_EditFloorGroupDocument body, ISymmetryAccessManagementClient access, ILogger<Program> logger) =>
        {
            await access.EditFloorGroupAsync(body);
            logger.LogInformation("Edited floor group(s)");
            return Results.Ok();
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("EditFloorGroup");

        app.MapPut("/api/reader-groups", async (XML_EditReaderGroupDocument body, ISymmetryAccessManagementClient access, ILogger<Program> logger) =>
        {
            await access.EditReaderGroupAsync(body);
            logger.LogInformation("Edited reader group(s)");
            return Results.Ok();
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("EditReaderGroup");

        app.MapPut("/api/devices/{deviceId:int}/rename", async (int deviceId, RenameDeviceBody body, ISymmetryAccessManagementClient access, ILogger<Program> logger) =>
        {
            await access.RenameAsync(new XML_RenameRequest { DeviceID = deviceId, DeviceName = body.DeviceName, DeviceType = body.DeviceType });
            logger.LogInformation("Renamed device {DeviceId} to {DeviceName}", deviceId, body.DeviceName);
            return Results.Ok();
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("RenameDevice");

        app.MapPut("/api/cardholders/{cardId:int}/antipassback-zone", async (int cardId, AntipassbackBody body, ISymmetryAccessManagementClient access, ILogger<Program> logger) =>
        {
            await access.SetCardHoldersAntipassbackZoneAsync(new XML_CardholderAntipassbackRequest { CardID = cardId, ReaderID = body.ReaderId });
            logger.LogInformation("Set antipassback zone for card {CardId} via reader {ReaderId}", cardId, body.ReaderId);
            return Results.Ok();
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("SetCardHolderAntipassbackZone");

        app.MapPost("/api/cardholders/{cardId:int}/antipassback-zone/reset", async (int cardId, AntipassbackBody body, ISymmetryAccessManagementClient access, ILogger<Program> logger) =>
        {
            await access.SetCardHoldersAntipassbackToNeutralAsync(new XML_CardholderAntipassbackRequest { CardID = cardId, ReaderID = body.ReaderId });
            logger.LogInformation("Reset antipassback zone to neutral for card {CardId}", cardId);
            return Results.Ok();
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("ResetCardHolderAntipassbackZone");
    }

    private static void MapDeviceCommands(WebApplication app)
    {
        app.MapPost("/api/devices/commands", async (XML_SendDeviceCommandRequest[] body, ISymmetryDeviceCommandClient commands, ILogger<Program> logger) =>
        {
            // Defense in depth alongside GetDeviceCommands' own guard: ALL_COMMAND is a query-only
            // filter value in AMAG's schema, never a real command's classification, and sending it
            // here means whatever CommandType the caller used was never actually confirmed by the
            // server via GetCommands - see docs/live-verification-checklist.md's incident writeup.
            var invalid = body.Where(b => b.CommandType == enCommandType.ALL_COMMAND).ToArray();
            if (invalid.Length > 0)
            {
                return Results.Problem(
                    title: "CommandType of ALL_COMMAND is not valid to send",
                    detail: "ALL_COMMAND is a query-only filter value for GetCommands, not a real command classification. Look up the command's actual CommandType (e.g. MANUAL_COMMAND) via GET /api/devices/{id}/commands?commandType=... first, and use that same value here.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            await commands.SendDeviceCommandAsync(body);
            logger.LogWarning("Sent {Count} device command(s): {DeviceIds}", body.Length, string.Join(",", body.Select(b => b.DeviceID)));
            return Results.Ok();
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("SendDeviceCommand");

        app.MapPost("/api/doors/access-command", async (XML_PCDoorControlRequest body, ISymmetryDeviceCommandClient commands, ILogger<Program> logger) =>
        {
            await commands.SendPCDoorControlAccessCommandAsync(body);
            logger.LogWarning("Sent PC door control access command: {Action} for door unit {DoorControlUnitId}", body.DoorControlAction, body.DoorControlUnitID);
            return Results.Ok();
        })
        .AddEndpointFilter<DemoModeBlockFilter>()
        .AddEndpointFilter<RequireConfirmationFilter>()
        .WithName("SendPCDoorControlAccessCommand");
    }
}
