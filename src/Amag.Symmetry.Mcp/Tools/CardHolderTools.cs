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

    [McpServerTool, Description("Searches for cardholders by last name, card number, or employee reference. There is no company/location-only search - AMAG's cardholder query has no such mode (matches its own guidance against using this as a bulk/high-volume interface) and requires one of the three search values above. If asked for \"all cardholders at <company>\" with no name/card/employee-ref given, say this isn't possible via this API rather than guessing - the closest options are searching by a name you do have, or asking the AMAG system administrator to run a company-scoped export directly in Symmetry. Returns each match's ID, name, employee reference, company, and card info - which lets you confirm whether a match belongs to the expected company after finding them by name.")]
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
