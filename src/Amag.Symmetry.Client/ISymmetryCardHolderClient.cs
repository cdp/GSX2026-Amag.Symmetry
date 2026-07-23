using Amag.Symmetry.Client.Generated;

namespace Amag.Symmetry.Client;

/// <summary>Query-only cardholder access. Import/edit methods are deliberately not exposed yet.</summary>
public interface ISymmetryCardHolderClient
{
    Task<XML_CardHolder[]> GetCardHolderInformationAsync(XML_CardHolderRequest request);

    Task<XML_CardHolderDocument> GetCardHolderInformationDocumentAsync(XML_CardHolderRequest request);
}
