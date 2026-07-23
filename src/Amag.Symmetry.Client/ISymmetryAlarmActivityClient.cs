using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client;

/// <summary>Query-only alarm/activity access. Clearing/adding alarms is deliberately not exposed yet.</summary>
public interface ISymmetryAlarmActivityClient
{
    Task<XML_Alarm[]> GetOutstandingAlarmsAsync(XML_AlarmRequest request);

    Task<XML_AlarmDocument> GetOutstandingAlarmsDocumentAsync(XML_AlarmRequest request);

    Task<XML_Activity[]> GetActivityAsync(XML_ActivityRequest request);

    Task<XML_ActivityDocument> GetActivityDocumentAsync(XML_ActivityRequest request);

    Task<XML_LastReaderUsedForCardHolder> GetLastReaderUsedForCardHolderAsync(XML_LastReaderUsedForCardHolderRequest request);

    Task<XML_LastReaderUsedForCardHolder[]> GetLastReadersUsedForCardHolderAsync(XML_LastReadersUsedForCardHolderRequest request);

    Task<XML_CardTransaction[]> GetLastCardTransactionsForAReaderAsync(XML_LastCardTransactionsForAReaderRequest request);

    Task<XML_CardTransaction[]> GetLastCardTransactionsForAReaderGroupAsync(XML_LastCardTransactionsForAReaderGroupRequest request);
}
