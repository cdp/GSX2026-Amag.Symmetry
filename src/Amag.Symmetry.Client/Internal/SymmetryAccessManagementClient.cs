using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client.Internal;

internal sealed class SymmetryAccessManagementClient : ISymmetryAccessManagementClient
{
    private readonly SymmetryOperationRunner _runner;

    public SymmetryAccessManagementClient(SymmetryOperationRunner runner)
    {
        _runner = runner;
    }

    public Task<XML_ImportDataCardHolderStatusDocument> ImportCardHolderDataAsync(XML_ImportDataCardHolderDocument importCardHolder) =>
        _runner.RunAsync(c => c.G4TImportCardHolderDataAsync(importCardHolder));

    public Task EditReaderGroupAsync(XML_EditReaderGroupDocument document) =>
        _runner.RunAsync(c => c.G4TEditReaderGroupAsync(document));

    public Task EditFloorGroupAsync(XML_EditFloorGroupDocument document) =>
        _runner.RunAsync(c => c.G4TEditFloorGroupAsync(document));

    public Task EditAccessCodeAsync(XML_EditAccessCodeDocument document) =>
        _runner.RunAsync(c => c.G4TEditAccessCodeAsync(document));

    public Task RenameAsync(XML_RenameRequest request) =>
        _runner.RunAsync(c => c.G4TRenameAsync(request));

    public Task SetCardHoldersAntipassbackZoneAsync(XML_CardholderAntipassbackRequest request) =>
        _runner.RunAsync(c => c.G4TSetCardHoldersAntipassbackZoneAsync(request));

    public Task SetCardHoldersAntipassbackToNeutralAsync(XML_CardholderAntipassbackRequest request) =>
        _runner.RunAsync(c => c.G4TSetCardHoldersAntipassbackToNeutralAsync(request));
}
