using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Amag.Symmetry.Mcp.Tools;

/// <summary>
/// Mutating cardholder/card operations - kept separate from the read-only CardHolderTools so the
/// read-only/state-changing boundary stays structural, matching the rest of this codebase. All of
/// these wrap G4TImportCardHolderData (see docs/live-verification-checklist.md for the field-mapping
/// research and current live-test status - each has been built carefully against the manual but not
/// yet exercised against the live server, unlike grant_door_access).
/// </summary>
[McpServerToolType]
public sealed class CardHolderMutationTools
{
    private readonly SymmetryMcpClient _client;

    public CardHolderMutationTools(SymmetryMcpClient client)
    {
        _client = client;
    }

    [McpServerTool, Description("Sets a specific card active or inactive - a real, standing change on a live production access-control system (not momentary, unlike grant_door_access). Requires confirm: true. Use search_card_holders first to confirm you have the right person and card number.")]
    public async Task<string> SetCardActive(
        [Description("One of: SEARCH_BY_LF_LASTNAME, SEARCH_BY_LF_CARDNUMBER, SEARCH_BY_LF_EMPLOYEEREF - used to find the cardholder.")] string searchMethod,
        [Description("The text to search for, matching searchMethod.")] string searchText,
        [Description("The specific card number to activate/deactivate - a person can have multiple cards.")] int cardNumber,
        [Description("true to make the card active, false to make it inactive.")] bool active,
        [Description("Reason for deactivating (stored on the card's notes) - used only when active is false.")] string? reason,
        [Description("Must be true to execute - this changes real standing access on a live production system. Confirm the exact person and card with the user first.")] bool confirm)
    {
        RequireConfirm(confirm, "change a card's active status");

        var cardHolder = await FindCardHolderWithCardAsync(searchMethod, searchText, cardNumber);
        var request = new ImportCardHolderRequest(
            ImportRequest: active ? "MakeCardActive" : "MakeCardInactive",
            LastName: cardHolder.LastName,
            FirstName: cardHolder.FirstName,
            InitLet: null,
            EmployeeReference: cardHolder.EmployeeReference,
            CompanyID: cardHolder.CompanyID,
            AssignDefaultBadge: false,
            ImportDataCardInfo: [new ImportCardInfoRequest(cardNumber, null, null, null, active ? null : reason)],
            ImportDataAccessRights: null);

        var batchReference = await SubmitAsync(request);
        return WithBatchReference($"Card {cardNumber} for {cardHolder.FirstName} {cardHolder.LastName} is now {(active ? "active" : "inactive")}.", batchReference);
    }

    [McpServerTool, Description("Adds a brand-new cardholder (person) and their first card to Symmetry - a real identity and physical access credential on a live production system. Requires confirm: true. Refuses to proceed if an active card already exists with the same card number and customer/facility code.")]
    public async Task<string> AddCardholder(
        [Description("The company ID this person belongs to, from get_system_info.")] int companyId,
        [Description("Person's first name.")] string firstName,
        [Description("Person's last name.")] string lastName,
        [Description("Employee reference (optional).")] string? employeeReference,
        [Description("The new card's number.")] int cardNumber,
        [Description("The card's customer/facility code (0 if not used by this installation).")] int customerCode,
        [Description("Date the card becomes active. Defaults to now if omitted.")] DateTime? activeDate,
        [Description("Date the card expires. Required for a meaningful card - pick a real expiry.")] DateTime? expiryDate,
        [Description("Must be true to execute - this creates a real person and physical access credential. Confirm details with the user first.")] bool confirm)
    {
        RequireConfirm(confirm, "add a new cardholder");
        await RefuseIfActiveDuplicateAsync(cardNumber, customerCode);

        var request = new ImportCardHolderRequest(
            ImportRequest: "AddCard",
            LastName: lastName,
            FirstName: firstName,
            InitLet: null,
            EmployeeReference: employeeReference,
            CompanyID: companyId,
            AssignDefaultBadge: true,
            ImportDataCardInfo: [new ImportCardInfoRequest(cardNumber, activeDate, expiryDate, null, null)],
            ImportDataAccessRights: null);

        var batchReference = await SubmitAsync(request);
        return WithBatchReference($"Added {firstName} {lastName} with card {cardNumber}.", batchReference);
    }

    [McpServerTool, Description("Adds an additional card to an EXISTING cardholder found by search. This assumes Symmetry matches the existing person by name + employee reference rather than creating a duplicate person - not independently confirmed live, so verify carefully after this runs. Requires confirm: true. Refuses to proceed if an active card already exists with the same card number and customer/facility code.")]
    public async Task<string> AddCard(
        [Description("One of: SEARCH_BY_LF_LASTNAME, SEARCH_BY_LF_CARDNUMBER, SEARCH_BY_LF_EMPLOYEEREF - used to find the existing cardholder.")] string searchMethod,
        [Description("The text to search for, matching searchMethod. Must match exactly one existing cardholder.")] string searchText,
        [Description("The new card's number.")] int cardNumber,
        [Description("The card's customer/facility code (0 if not used by this installation).")] int customerCode,
        [Description("Date the card becomes active. Defaults to now if omitted.")] DateTime? activeDate,
        [Description("Date the card expires.")] DateTime? expiryDate,
        [Description("Must be true to execute - this adds a real physical access credential. Confirm the exact person with the user first.")] bool confirm)
    {
        RequireConfirm(confirm, "add a card to an existing cardholder");
        await RefuseIfActiveDuplicateAsync(cardNumber, customerCode);

        var cardHolder = await FindSingleCardHolderAsync(searchMethod, searchText);
        var request = new ImportCardHolderRequest(
            ImportRequest: "AddCard",
            LastName: cardHolder.LastName,
            FirstName: cardHolder.FirstName,
            InitLet: null,
            EmployeeReference: cardHolder.EmployeeReference,
            CompanyID: cardHolder.CompanyID,
            AssignDefaultBadge: true,
            ImportDataCardInfo: [new ImportCardInfoRequest(cardNumber, activeDate, expiryDate, null, null)],
            ImportDataAccessRights: null);

        var batchReference = await SubmitAsync(request);
        return WithBatchReference($"Added card {cardNumber} to {cardHolder.FirstName} {cardHolder.LastName}. Verify in Symmetry that this attached to the existing person rather than creating a new one.", batchReference);
    }

    [McpServerTool, Description("Grants a card standing access to a reader, reader group, or access group (\"access code\"), optionally scoped to a time code - a real, persistent access grant on a live production system, not momentary. Requires confirm: true. Specify at least one of accessGroupId/readerId/readerGroupId. Before calling this, look up real IDs/descriptions rather than guessing: get_cardholder_current_access (what this card already has), get_system_info (time codes and access groups), list_devices (readers) - AMAG has no method to list reader group definitions, so a reader group ID typically has to come from get_cardholder_current_access or a value the user already knows.")]
    public async Task<string> GrantCardAccess(
        [Description("One of: SEARCH_BY_LF_LASTNAME, SEARCH_BY_LF_CARDNUMBER, SEARCH_BY_LF_EMPLOYEEREF - used to find the cardholder.")] string searchMethod,
        [Description("The text to search for, matching searchMethod.")] string searchText,
        [Description("The specific card number to grant access to.")] int cardNumber,
        [Description("Time code ID restricting when this access applies, from get_system_info or the Symmetry admin console. Optional.")] int? timeCodeId,
        [Description("Access group (\"access code\") ID to grant - bundles readers/reader groups/floor groups as defined in Symmetry. Optional.")] int? accessGroupId,
        [Description("Individual reader ID to grant. Optional.")] int? readerId,
        [Description("Reader group ID to grant. Optional.")] int? readerGroupId,
        [Description("Must be true to execute - this grants real standing physical access. Confirm the exact person, card, and access being granted with the user first.")] bool confirm)
    {
        RequireConfirm(confirm, "grant card access rights");

        var cardHolder = await FindCardHolderWithCardAsync(searchMethod, searchText, cardNumber);
        var scopedIds = await GetCompanyScopedIdsAsync(cardHolder.CompanyID);
        scopedIds.RequireValid(cardHolder.CompanyID, timeCodeId, accessGroupId);

        var request = new ImportCardHolderRequest(
            ImportRequest: "ModifyCardAccessRights",
            LastName: cardHolder.LastName,
            FirstName: cardHolder.FirstName,
            InitLet: null,
            EmployeeReference: cardHolder.EmployeeReference,
            CompanyID: cardHolder.CompanyID,
            AssignDefaultBadge: false,
            ImportDataCardInfo: [new ImportCardInfoRequest(cardNumber, null, null, null, null)],
            ImportDataAccessRights: [new ImportAccessRightRequest(timeCodeId, accessGroupId, readerId, readerGroupId, null)]);

        var batchReference = await SubmitAsync(request);
        return WithBatchReference($"Access granted on card {cardNumber} for {cardHolder.FirstName} {cardHolder.LastName}.", batchReference);
    }

    [McpServerTool, Description("Removes one specific standing access right (reader, reader group, or access group) from a card - a real, persistent change on a live production system. Requires confirm: true. Call get_cardholder_current_access first to see the exact IDs currently granted, then specify exactly the same accessGroupId/readerId/readerGroupId here.")]
    public async Task<string> RemoveCardAccess(
        [Description("One of: SEARCH_BY_LF_LASTNAME, SEARCH_BY_LF_CARDNUMBER, SEARCH_BY_LF_EMPLOYEEREF - used to find the cardholder.")] string searchMethod,
        [Description("The text to search for, matching searchMethod.")] string searchText,
        [Description("The specific card number to remove access from.")] int cardNumber,
        [Description("Time code ID of the access right being removed, if applicable.")] int? timeCodeId,
        [Description("Access group (\"access code\") ID to remove. Optional.")] int? accessGroupId,
        [Description("Individual reader ID to remove. Optional.")] int? readerId,
        [Description("Reader group ID to remove. Optional.")] int? readerGroupId,
        [Description("Must be true to execute - this removes real standing physical access. Confirm the exact person, card, and access being removed with the user first.")] bool confirm)
    {
        RequireConfirm(confirm, "remove a card access right");

        var cardHolder = await FindCardHolderWithCardAsync(searchMethod, searchText, cardNumber);
        var scopedIds = await GetCompanyScopedIdsAsync(cardHolder.CompanyID);
        scopedIds.RequireValid(cardHolder.CompanyID, timeCodeId, accessGroupId);

        var request = new ImportCardHolderRequest(
            ImportRequest: "RemoveCardSingleAccessRight",
            LastName: cardHolder.LastName,
            FirstName: cardHolder.FirstName,
            InitLet: null,
            EmployeeReference: cardHolder.EmployeeReference,
            CompanyID: cardHolder.CompanyID,
            AssignDefaultBadge: false,
            ImportDataCardInfo: [new ImportCardInfoRequest(cardNumber, null, null, null, null)],
            ImportDataAccessRights: [new ImportAccessRightRequest(timeCodeId, accessGroupId, readerId, readerGroupId, null)]);

        var batchReference = await SubmitAsync(request);
        return WithBatchReference($"Access removed from card {cardNumber} for {cardHolder.FirstName} {cardHolder.LastName}.", batchReference);
    }

    private static void RequireConfirm(bool confirm, string action)
    {
        if (!confirm)
        {
            throw new McpException($"confirm must be true to {action} - this is a real, standing change on a live production access-control system. Confirm the exact details with the user first, then call again with confirm: true.");
        }
    }

    private async Task RefuseIfActiveDuplicateAsync(int cardNumber, int customerCode)
    {
        if (await _client.HasActiveCardWithNumberAsync(cardNumber, customerCode))
        {
            throw new McpException($"An active card already exists with number {cardNumber} / customer code {customerCode} - refusing to add a duplicate. Choose a different card number or deactivate the existing one first.");
        }
    }

    private async Task<CardHolderDto> FindSingleCardHolderAsync(string searchMethod, string searchText)
    {
        var cardHolders = await _client.SearchCardHoldersAsync(searchMethod, searchText);
        if (cardHolders.Length == 0)
        {
            throw new McpException($"No cardholder found matching {searchMethod}={searchText}.");
        }

        if (cardHolders.Length > 1)
        {
            throw new McpException($"{cardHolders.Length} cardholders matched {searchMethod}={searchText} - be more specific (e.g. include a card number or employee reference).");
        }

        return cardHolders[0];
    }

    private async Task<CardHolderDto> FindCardHolderWithCardAsync(string searchMethod, string searchText, int cardNumber)
    {
        var cardHolders = await _client.SearchCardHoldersAsync(searchMethod, searchText);
        var match = cardHolders.FirstOrDefault(c => c.CardInfo.Any(ci => ci.CardNumber == cardNumber));
        if (match is null)
        {
            throw new McpException($"No cardholder found matching {searchMethod}={searchText} with card number {cardNumber}.");
        }

        return match;
    }

    // AMAG generates a BatchReference for every import call, independently re-checkable later via
    // get_import_status (wraps G4TGetImportCardHolderDataStatus, the XML-API equivalent of the SQL
    // import-status table lookup) - returned here so callers can surface it rather than lose it.
    private async Task<string?> SubmitAsync(ImportCardHolderRequest request)
    {
        var document = await _client.SubmitCardHolderImportAsync(request)
            ?? throw new McpException("No result returned from the import operation.");
        var status = document.CardHolderImportDataStatus?.FirstOrDefault()
            ?? throw new McpException("No result returned from the import operation.");

        if (!status.ImportResult.Equals("ImportSuccessful", StringComparison.OrdinalIgnoreCase))
        {
            throw new McpException($"Import failed: {status.ImportResultDescription ?? status.ImportResult}");
        }

        return document.BatchReference;
    }

    private static string WithBatchReference(string message, string? batchReference) =>
        string.IsNullOrEmpty(batchReference)
            ? message
            : $"{message} (Batch reference: {batchReference} - independently re-checkable via get_import_status.)";

    private async Task<CompanyScopedIdSet> GetCompanyScopedIdsAsync(int companyId)
    {
        var systemInfo = await _client.GetSystemInfoAsync();
        var timeCodeIds = (systemInfo?.TimeCodes ?? []).Where(tc => tc.CompanyID == companyId).Select(tc => tc.TimeCodeID).ToHashSet();
        var accessGroupIds = (systemInfo?.AccessGroups ?? []).Where(ag => ag.CompanyID == companyId).Select(ag => ag.AccessGroupID).ToHashSet();
        return new CompanyScopedIdSet(timeCodeIds, accessGroupIds);
    }

    private sealed record CompanyScopedIdSet(HashSet<int> TimeCodeIds, HashSet<int> AccessGroupIds)
    {
        public void RequireValid(int companyId, int? timeCodeId, int? accessGroupId)
        {
            if (timeCodeId is not null && !TimeCodeIds.Contains(timeCodeId.Value))
            {
                throw new McpException($"Time code {timeCodeId} does not belong to company {companyId} - it either doesn't exist or is scoped to a different company. Re-check via get_system_info.");
            }

            if (accessGroupId is not null && !AccessGroupIds.Contains(accessGroupId.Value))
            {
                throw new McpException($"Access group {accessGroupId} does not belong to company {companyId} - it either doesn't exist or is scoped to a different company. Re-check via get_system_info.");
            }
        }
    }
}
