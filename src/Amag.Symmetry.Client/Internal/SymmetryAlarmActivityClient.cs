using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client.Internal;

internal sealed class SymmetryAlarmActivityClient : ISymmetryAlarmActivityClient
{
    private readonly SymmetryOperationRunner _runner;

    public SymmetryAlarmActivityClient(SymmetryOperationRunner runner)
    {
        _runner = runner;
    }

    public Task<XML_Alarm[]> GetOutstandingAlarmsAsync(XML_AlarmRequest request) =>
        _runner.RunAsync(c => c.G4TGetOutstandingAlarmsAsync(request));

    public Task<XML_AlarmDocument> GetOutstandingAlarmsDocumentAsync(XML_AlarmRequest request) =>
        _runner.RunAsync(c => c.G4TGetOutstandingAlarmsDocumentAsync(request));

    public Task<XML_Activity[]> GetActivityAsync(XML_ActivityRequest request) =>
        _runner.RunAsync(c => c.G4TGetActivityAsync(request));

    public Task<XML_ActivityDocument> GetActivityDocumentAsync(XML_ActivityRequest request) =>
        _runner.RunAsync(c => c.G4TGetActivityDocumentAsync(request));

    public Task<XML_LastReaderUsedForCardHolder> GetLastReaderUsedForCardHolderAsync(XML_LastReaderUsedForCardHolderRequest request) =>
        _runner.RunAsync(c => c.G4TGetLastReaderUsedForCardHolderAsync(request));

    public Task<XML_LastReaderUsedForCardHolder[]> GetLastReadersUsedForCardHolderAsync(XML_LastReadersUsedForCardHolderRequest request) =>
        _runner.RunAsync(c => c.G4TGetLastReadersUsedForCardHolderAsync(request));

    public Task<XML_CardTransaction[]> GetLastCardTransactionsForAReaderAsync(XML_LastCardTransactionsForAReaderRequest request) =>
        _runner.RunAsync(c => c.G4TGetLastCardTransactionsForAReaderAsync(request));

    public Task<XML_CardTransaction[]> GetLastCardTransactionsForAReaderGroupAsync(XML_LastCardTransactionsForAReaderGroupRequest request) =>
        _runner.RunAsync(c => c.G4TGetLastCardTransactionsForAReaderGroupAsync(request));
}
