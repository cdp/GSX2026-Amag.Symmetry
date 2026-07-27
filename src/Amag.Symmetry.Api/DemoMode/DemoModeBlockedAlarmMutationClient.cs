using Amag.Symmetry.Client;
using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Api.DemoMode;

/// <summary>
/// Structural backstop: registered in place of the real ISymmetryAlarmMutationClient when demo
/// mode is enabled (see Program.cs), so the SOAP-calling code is physically absent from the DI
/// container rather than merely blocked by a filter. See DemoModeBlockFilter/
/// DemoModeMutationBlockedException.
/// </summary>
public sealed class DemoModeBlockedAlarmMutationClient : ISymmetryAlarmMutationClient
{
    public Task<XML_AlarmStatus[]> ClearOutstandingAlarmAsync(XML_AlarmClearRequest[] requests) =>
        throw new DemoModeMutationBlockedException();

    public Task AddAlarmsAsync(XML_Alarm[] alarms) =>
        throw new DemoModeMutationBlockedException();

    public Task AddAlarmsWithCommandLineAsync(XML_AlarmCommandLine[] alarms) =>
        throw new DemoModeMutationBlockedException();

    public Task AddExtendedAlarmsAsync(XML_ExtendedAlarm[] alarms) =>
        throw new DemoModeMutationBlockedException();

    public Task SetAlarmActivityCategoryAsync(XML_AlarmActivityCategory[] categories) =>
        throw new DemoModeMutationBlockedException();
}
