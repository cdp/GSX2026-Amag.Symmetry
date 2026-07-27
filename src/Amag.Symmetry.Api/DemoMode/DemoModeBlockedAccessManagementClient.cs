using Amag.Symmetry.Client;
using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Api.DemoMode;

/// <summary>
/// Structural backstop: registered in place of the real ISymmetryAccessManagementClient when
/// demo mode is enabled (see Program.cs). See DemoModeBlockedAlarmMutationClient for the pattern.
/// </summary>
public sealed class DemoModeBlockedAccessManagementClient : ISymmetryAccessManagementClient
{
    public Task<XML_ImportDataCardHolderStatusDocument> ImportCardHolderDataAsync(XML_ImportDataCardHolderDocument importCardHolder) =>
        throw new DemoModeMutationBlockedException();

    public Task EditReaderGroupAsync(XML_EditReaderGroupDocument document) =>
        throw new DemoModeMutationBlockedException();

    public Task EditFloorGroupAsync(XML_EditFloorGroupDocument document) =>
        throw new DemoModeMutationBlockedException();

    public Task EditAccessCodeAsync(XML_EditAccessCodeDocument document) =>
        throw new DemoModeMutationBlockedException();

    public Task RenameAsync(XML_RenameRequest request) =>
        throw new DemoModeMutationBlockedException();

    public Task SetCardHoldersAntipassbackZoneAsync(XML_CardholderAntipassbackRequest request) =>
        throw new DemoModeMutationBlockedException();

    public Task SetCardHoldersAntipassbackToNeutralAsync(XML_CardholderAntipassbackRequest request) =>
        throw new DemoModeMutationBlockedException();
}
