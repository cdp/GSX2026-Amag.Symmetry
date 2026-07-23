using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client.Internal;

internal sealed class SymmetryAlarmMutationClient : ISymmetryAlarmMutationClient
{
    private readonly SymmetryOperationRunner _runner;

    public SymmetryAlarmMutationClient(SymmetryOperationRunner runner)
    {
        _runner = runner;
    }

    public Task<XML_AlarmStatus[]> ClearOutstandingAlarmAsync(XML_AlarmClearRequest[] requests) =>
        _runner.RunAsync(c => c.G4TClearOutstandingAlarmAsync(requests));

    public Task AddAlarmsAsync(XML_Alarm[] alarms) =>
        _runner.RunAsync(c => c.G4TAddAlarmsAsync(alarms));

    public Task AddAlarmsWithCommandLineAsync(XML_AlarmCommandLine[] alarms) =>
        _runner.RunAsync(c => c.G4TAddAlarmsWithCommandLineAsync(alarms));

    public Task AddExtendedAlarmsAsync(XML_ExtendedAlarm[] alarms) =>
        _runner.RunAsync(c => c.G4TAddExtendedAlarmsAsync(alarms));

    public Task SetAlarmActivityCategoryAsync(XML_AlarmActivityCategory[] categories) =>
        _runner.RunAsync(c => c.G4TSetAlarmActivityCategoryAsync(categories));
}
