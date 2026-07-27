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

    [McpServerTool, Description("Searches for cardholders by last name, card number, or employee reference. There is no company/location-only search - AMAG's cardholder query has no such mode (matches its own guidance against using this as a bulk/high-volume interface) and requires one of the three search values above. If asked for \"all cardholders at <company>\" with no name/card/employee-ref given, say this isn't possible via this API rather than guessing - the closest options are searching by a name you do have, or asking the AMAG system administrator to run a company-scoped export directly in Symmetry. Returns each match's ID, name, employee reference, company, and card info (including each card's Active status, CustomerCode, and, if inactive, the InactiveComment reason) - which lets you confirm whether a match belongs to the expected company after finding them by name. IMPORTANT: a card number is NOT unique on its own in AMAG - the same number can be issued to entirely different, unrelated people under different customer/facility codes (confirmed live: one card number matched three distinct cardholders). A SEARCH_BY_LF_CARDNUMBER search can return multiple different people - always check CustomerCode/CompanyID/name to confirm you have the right one before calling any mutating tool (set_card_active, add_card, grant_card_access, remove_card_access all accept an optional customerCode to disambiguate).")]
    public async Task<CardHolderDto[]> SearchCardHolders(
        [Description("One of: SEARCH_BY_LF_LASTNAME, SEARCH_BY_LF_CARDNUMBER, SEARCH_BY_LF_EMPLOYEEREF.")] string searchMethod,
        [Description("The text to search for - e.g. a last name, card number, or employee reference, matching searchMethod.")] string searchText,
        [Description("Filter by card status: All (default), Active, Inactive, ForcedInactive, Expired, Lost, NotIssued.")] string cardStatus = "All")
    {
        return await _client.SearchCardHoldersAsync(searchMethod, searchText, cardStatus: cardStatus);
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

    [McpServerTool, Description("Gets a cardholder's filled-in Personal Data fields - the same per-company custom fields shown on the Symmetry System Info page (e.g. Building/Tenant/Suite are common, but the exact set - and even what a given field ID means - varies by company, confirmed live across several). Only returns fields that actually have a value; a cardholder with nothing filled in returns an empty list. Use search_cardholders first to find the CardHolderID.")]
    public async Task<PersonalDetailEntryDto[]> GetCardholderPersonalData(
        [Description("The cardholder's numeric ID, from search_cardholders.")] int cardHolderId)
    {
        return await _client.GetCardHolderPersonalDataAsync(cardHolderId);
    }

    [McpServerTool, Description("Checks whether a specific, named cardholder has been GRANTED access at a given company/building - not just whether they've used it (compare search_activity for usage history). Reports the exact access group, reader group, or individual reader grant(s) that match, so you can see how access was granted. Use get_system_info first to find the company's ID. This only checks a cardholder you already have a search value for (name/card number/employee ref) - AMAG's API has no way to list every cardholder with access to a company from scratch, so this can't answer \"who has access to <building>\" on its own.")]
    public async Task<CardholderCompanyAccessDto[]> CheckCardholderAccessToCompany(
        [Description("One of: SEARCH_BY_LF_LASTNAME, SEARCH_BY_LF_CARDNUMBER, SEARCH_BY_LF_EMPLOYEEREF.")] string searchMethod,
        [Description("The text to search for - e.g. a last name, card number, or employee reference, matching searchMethod.")] string searchText,
        [Description("The company ID to check access against, from get_system_info.")] int companyId)
    {
        return await _client.CheckCardholderAccessToCompanyAsync(searchMethod, searchText, companyId);
    }

    [McpServerTool, Description("Shows a cardholder's FULL current access breakdown - every Access Group, Reader Group, and individual Reader they're granted, across all companies (not narrowed to one company like check_cardholder_access_to_company). Check this before granting or removing access with the CardHolderMutationTools so you can see what's already there and avoid duplicate or conflicting grants.")]
    public async Task<CardHolderAccessDto[]> GetCardholderCurrentAccess(
        [Description("One of: SEARCH_BY_LF_LASTNAME, SEARCH_BY_LF_CARDNUMBER, SEARCH_BY_LF_EMPLOYEEREF.")] string searchMethod,
        [Description("The text to search for - e.g. a last name, card number, or employee reference, matching searchMethod.")] string searchText)
    {
        return await _client.GetCardHolderCurrentAccessAsync(searchMethod, searchText);
    }
}
