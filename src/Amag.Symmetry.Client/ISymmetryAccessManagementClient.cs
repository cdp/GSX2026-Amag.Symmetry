using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client;

/// <summary>Mutating access-management operations: cardholder import, access code/group edits, device rename, antipassback.</summary>
public interface ISymmetryAccessManagementClient
{
    Task<XML_ImportDataCardHolderStatusDocument> ImportCardHolderDataAsync(XML_ImportDataCardHolderDocument importCardHolder);

    Task EditReaderGroupAsync(XML_EditReaderGroupDocument document);

    Task EditFloorGroupAsync(XML_EditFloorGroupDocument document);

    Task EditAccessCodeAsync(XML_EditAccessCodeDocument document);

    Task RenameAsync(XML_RenameRequest request);

    Task SetCardHoldersAntipassbackZoneAsync(XML_CardholderAntipassbackRequest request);

    Task SetCardHoldersAntipassbackToNeutralAsync(XML_CardholderAntipassbackRequest request);
}
