using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client;

/// <summary>Mutating alarm operations: clearing, importing, and categorizing alarms.</summary>
public interface ISymmetryAlarmMutationClient
{
    Task<XML_AlarmStatus[]> ClearOutstandingAlarmAsync(XML_AlarmClearRequest[] requests);

    Task AddAlarmsAsync(XML_Alarm[] alarms);

    Task AddAlarmsWithCommandLineAsync(XML_AlarmCommandLine[] alarms);

    Task AddExtendedAlarmsAsync(XML_ExtendedAlarm[] alarms);

    Task SetAlarmActivityCategoryAsync(XML_AlarmActivityCategory[] categories);
}
