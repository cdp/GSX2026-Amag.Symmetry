using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client.Internal;

internal sealed class SymmetryCardHolderClient : ISymmetryCardHolderClient
{
    private readonly SymmetryOperationRunner _runner;

    public SymmetryCardHolderClient(SymmetryOperationRunner runner)
    {
        _runner = runner;
    }

    public Task<XML_CardHolder[]> GetCardHolderInformationAsync(XML_CardHolderRequest request) =>
        _runner.RunAsync(c => c.G4TGetCardHolderInformationAsync(request));

    public Task<XML_CardHolderDocument> GetCardHolderInformationDocumentAsync(XML_CardHolderRequest request) =>
        _runner.RunAsync(c => c.G4TGetCardHolderInformationDocumentAsync(request));
}
