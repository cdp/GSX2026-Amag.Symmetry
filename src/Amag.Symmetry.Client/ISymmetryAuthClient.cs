namespace Amag.Symmetry.Client;

public interface ISymmetryAuthClient
{
    /// <summary>Tests the configured credentials against the Symmetry database. Throws on failure.</summary>
    Task<bool> LoginAsync();
}
