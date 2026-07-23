using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Amag.Symmetry.Mcp.Tools;

[McpServerToolType]
public sealed class CardHolderTools
{
    private readonly SymmetryMcpClient _client;

    public CardHolderTools(SymmetryMcpClient client)
    {
        _client = client;
    }

    [McpServerTool, Description("Searches for cardholders. Symmetry requires an actual search filter here - there is no \"list all cardholders\" mode (matches AMAG's own guidance against using this as a bulk/high-volume interface). Returns each match's ID, name, employee reference, company, and card info.")]
    public async Task<CardHolderDto[]> SearchCardHolders(
        [Description("One of: SEARCH_BY_LF_LASTNAME, SEARCH_BY_LF_CARDNUMBER, SEARCH_BY_LF_EMPLOYEEREF.")] string searchMethod,
        [Description("The text to search for - e.g. a last name, card number, or employee reference, matching searchMethod.")] string searchText)
    {
        return await _client.SearchCardHoldersAsync(searchMethod, searchText);
    }

    [McpServerTool, Description("Finds the reader a specific cardholder last used and when. Use search_cardholders first to find their CardHolderID. A DateTimeOfTxn of 1992-01-01 means no reader-usage transaction is on record for this cardholder, not an actual date.")]
    public async Task<LastReaderDto?> GetCardholderLastReader(
        [Description("The cardholder's numeric ID, from search_cardholders.")] int cardHolderId)
    {
        return await _client.GetLastReaderUsedForCardHolderAsync(cardHolderId);
    }

    [McpServerTool, Description("Gets a cardholder's current antipassback zone (which area they're considered to be in, for antipassback enforcement).")]
    public async Task<AntiPassbackZoneDto?> GetCardholderAntipassbackZone(
        [Description("The cardholder's numeric ID, from search_cardholders.")] int cardHolderId)
    {
        return await _client.GetCurrentAntiPassbackZoneAsync(cardHolderId);
    }
}
