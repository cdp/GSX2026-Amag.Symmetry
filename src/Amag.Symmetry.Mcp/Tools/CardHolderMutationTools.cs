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

    [McpServerTool, Description("Sets a specific card active or inactive - a real, standing change on a live production access-control system (not momentary, unlike grant_door_access). Requires confirm: true. Use search_card_holders first to confirm you have the right person and card number - card number alone is not unique in AMAG (the same number can be issued to different people under different customer codes), so pass customerCode if search_card_holders shows more than one match.")]
    public async Task<string> SetCardActive(
        [Description("One of: SEARCH_BY_LF_LASTNAME, SEARCH_BY_LF_CARDNUMBER, SEARCH_BY_LF_EMPLOYEEREF - used to find the cardholder.")] string searchMethod,
        [Description("The text to search for, matching searchMethod.")] string searchText,
        [Description("The specific card number to activate/deactivate - a person can have multiple cards.")] int cardNumber,
        [Description("true to make the card active, false to make it inactive.")] bool active,
        [Description("Reason for deactivating (stored on the card's notes) - used only when active is false.")] string? reason,
        [Description("Must be true to execute - this changes real standing access on a live production system. Confirm the exact person and card with the user first.")] bool confirm,
        [Description("The card's customer/facility code - required to disambiguate if cardNumber matches more than one cardholder (it's not a unique key on its own in AMAG).")] int? customerCode = null)
    {
        RequireConfirm(confirm, "change a card's active status");

        var cardHolder = await FindCardHolderWithCardAsync(searchMethod, searchText, cardNumber, customerCode);
        var request = new ImportCardHolderRequest(
            ImportRequest: active ? "MakeCardActive" : "MakeCardInactive",
            LastName: cardHolder.LastName,
            FirstName: cardHolder.FirstName,
            InitLet: null,
            EmployeeReference: cardHolder.EmployeeReference,
            CompanyID: cardHolder.CompanyID,
            AssignDefaultBadge: false,
            ImportDataCardInfo: [new ImportCardInfoRequest(cardNumber, null, null, null, active ? null : reason, CardCustomerCode(cardHolder, cardNumber))],
            ImportDataAccessRights: null);

        var (batchReference, inconclusive) = await SubmitAsync(request);
        var message = WithBatchReference($"Card {cardNumber} for {cardHolder.FirstName} {cardHolder.LastName} is now {(active ? "active" : "inactive")}.", batchReference);
        if (inconclusive)
        {
            message += " Note: AMAG's immediate response did not definitively confirm this outcome - verify independently (e.g. search_card_holders) before relying on it.";
        }

        return message;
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
            ImportDataCardInfo: [new ImportCardInfoRequest(cardNumber, activeDate, expiryDate, null, null, customerCode)],
            ImportDataAccessRights: null);

        var (batchReference, inconclusive) = await SubmitAsync(request);
        var message = WithBatchReference($"Added {firstName} {lastName} with card {cardNumber}.", batchReference);
        if (inconclusive)
        {
            message += await ConfirmCardExistsSuffixAsync(cardNumber, customerCode);
        }

        return message;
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
            ImportDataCardInfo: [new ImportCardInfoRequest(cardNumber, activeDate, expiryDate, null, null, customerCode)],
            ImportDataAccessRights: null);

        var (batchReference, inconclusive) = await SubmitAsync(request);
        var message = WithBatchReference($"Added card {cardNumber} to {cardHolder.FirstName} {cardHolder.LastName}. Verify in Symmetry that this attached to the existing person rather than creating a new one.", batchReference);
        if (inconclusive)
        {
            message += await ConfirmCardExistsSuffixAsync(cardNumber, customerCode);
        }

        return message;
    }

    [McpServerTool, Description("Grants a card standing access to a reader, reader group, or access group (\"access code\"), optionally scoped to a time code - a real, persistent access grant on a live production system, not momentary. Requires confirm: true. Specify at least one of accessGroupId/readerId/readerGroupId. Before calling this, look up real IDs/descriptions rather than guessing: get_cardholder_current_access (what this card already has), get_system_info (time codes and access groups), list_devices (readers) - AMAG has no method to list reader group definitions, so a reader group ID typically has to come from get_cardholder_current_access or a value the user already knows. Card number alone is not unique in AMAG (the same number can be issued to different people under different customer codes) - pass customerCode if search_card_holders shows more than one match for this card number.")]
    public async Task<string> GrantCardAccess(
        [Description("One of: SEARCH_BY_LF_LASTNAME, SEARCH_BY_LF_CARDNUMBER, SEARCH_BY_LF_EMPLOYEEREF - used to find the cardholder.")] string searchMethod,
        [Description("The text to search for, matching searchMethod.")] string searchText,
        [Description("The specific card number to grant access to.")] int cardNumber,
        [Description("Time code ID restricting when this access applies, from get_system_info or the Symmetry admin console. Optional.")] int? timeCodeId,
        [Description("Access group (\"access code\") ID to grant - bundles readers/reader groups/floor groups as defined in Symmetry. Optional.")] int? accessGroupId,
        [Description("Individual reader ID to grant. Optional.")] int? readerId,
        [Description("Reader group ID to grant. Optional.")] int? readerGroupId,
        [Description("Must be true to execute - this grants real standing physical access. Confirm the exact person, card, and access being granted with the user first.")] bool confirm,
        [Description("The card's customer/facility code - required to disambiguate if cardNumber matches more than one cardholder (it's not a unique key on its own in AMAG).")] int? customerCode = null)
    {
        RequireConfirm(confirm, "grant card access rights");

        var cardHolder = await FindCardHolderWithCardAsync(searchMethod, searchText, cardNumber, customerCode);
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
            ImportDataCardInfo: [new ImportCardInfoRequest(cardNumber, null, null, null, null, CardCustomerCode(cardHolder, cardNumber))],
            ImportDataAccessRights: [new ImportAccessRightRequest(timeCodeId, accessGroupId, readerId, readerGroupId, null)]);

        var (batchReference, inconclusive) = await SubmitAsync(request);
        var message = WithBatchReference($"Access granted on card {cardNumber} for {cardHolder.FirstName} {cardHolder.LastName}.", batchReference);
        if (inconclusive)
        {
            message += " Note: AMAG's immediate response did not definitively confirm this outcome - verify independently (e.g. get_cardholder_current_access) before relying on it.";
        }

        return message;
    }

    [McpServerTool, Description("Removes one specific standing access right (reader, reader group, or access group) from a card - a real, persistent change on a live production system. Requires confirm: true. Call get_cardholder_current_access first to see the exact IDs currently granted, then specify exactly the same accessGroupId/readerId/readerGroupId here. Card number alone is not unique in AMAG (the same number can be issued to different people under different customer codes) - pass customerCode if search_card_holders shows more than one match for this card number.")]
    public async Task<string> RemoveCardAccess(
        [Description("One of: SEARCH_BY_LF_LASTNAME, SEARCH_BY_LF_CARDNUMBER, SEARCH_BY_LF_EMPLOYEEREF - used to find the cardholder.")] string searchMethod,
        [Description("The text to search for, matching searchMethod.")] string searchText,
        [Description("The specific card number to remove access from.")] int cardNumber,
        [Description("Time code ID of the access right being removed, if applicable.")] int? timeCodeId,
        [Description("Access group (\"access code\") ID to remove. Optional.")] int? accessGroupId,
        [Description("Individual reader ID to remove. Optional.")] int? readerId,
        [Description("Reader group ID to remove. Optional.")] int? readerGroupId,
        [Description("Must be true to execute - this removes real standing physical access. Confirm the exact person, card, and access being removed with the user first.")] bool confirm,
        [Description("The card's customer/facility code - required to disambiguate if cardNumber matches more than one cardholder (it's not a unique key on its own in AMAG).")] int? customerCode = null)
    {
        RequireConfirm(confirm, "remove a card access right");

        var cardHolder = await FindCardHolderWithCardAsync(searchMethod, searchText, cardNumber, customerCode);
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
            ImportDataCardInfo: [new ImportCardInfoRequest(cardNumber, null, null, null, null, CardCustomerCode(cardHolder, cardNumber))],
            ImportDataAccessRights: [new ImportAccessRightRequest(timeCodeId, accessGroupId, readerId, readerGroupId, null)]);

        var (batchReference, inconclusive) = await SubmitAsync(request);
        var message = WithBatchReference($"Access removed from card {cardNumber} for {cardHolder.FirstName} {cardHolder.LastName}.", batchReference);
        if (inconclusive)
        {
            message += " Note: AMAG's immediate response did not definitively confirm this outcome - verify independently (e.g. get_cardholder_current_access) before relying on it.";
        }

        return message;
    }

    // AMAG's ModifyCardAccessRights/RemoveCardSingleAccessRight/MakeCardActive/MakeCardInactive
    // requests need the card's own CustomerCode, not just its number, to identify the specific
    // card unambiguously - confirmed live 2026-07-25: omitting it failed with the real, specific
    // error "MoreThanOneCustomerCode" once the target company had cards under multiple customer
    // codes, even though AMAG's synchronous response initially looked like an inconclusive
    // "ImportRecord", not an outright rejection.
    private static int CardCustomerCode(CardHolderDto cardHolder, int cardNumber) =>
        cardHolder.CardInfo.First(ci => ci.CardNumber == cardNumber).CustomerCode;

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

    // Card number alone is NOT a unique key in AMAG - the same number can be issued under different
    // customer/facility codes to entirely different, unrelated real people. Confirmed live
    // 2026-07-25: card 123456 matched three distinct cardholders across three customer codes:
    // acting on the first match blindly could grant/remove access or change active status on the
    // WRONG person's card. Pass customerCode to disambiguate directly; otherwise this refuses
    // outright (rather than guess) whenever more than one cardholder's card matches.
    private async Task<CardHolderDto> FindCardHolderWithCardAsync(string searchMethod, string searchText, int cardNumber, int? customerCode = null)
    {
        var cardHolders = await _client.SearchCardHoldersAsync(searchMethod, searchText);
        var matches = cardHolders
            .Where(c => c.CardInfo.Any(ci => ci.CardNumber == cardNumber && (customerCode is null || ci.CustomerCode == customerCode)))
            .ToArray();

        if (matches.Length == 0)
        {
            var suffix = customerCode is not null ? $" and customer code {customerCode}" : "";
            throw new McpException($"No cardholder found matching {searchMethod}={searchText} with card number {cardNumber}{suffix}.");
        }

        if (matches.Length > 1)
        {
            var options = matches.Select(m =>
            {
                var cc = m.CardInfo.First(ci => ci.CardNumber == cardNumber).CustomerCode;
                return $"{m.FirstName} {m.LastName} (CardHolderID {m.CardHolderID}, customer code {cc}, company {m.CompanyID})";
            });
            throw new McpException($"Card number {cardNumber} matches multiple different cardholders - refusing to guess which one: {string.Join("; ", options)}. Pass customerCode to disambiguate.");
        }

        return matches[0];
    }

    // AMAG generates a BatchReference for every import call, independently re-checkable later via
    // get_import_status (wraps G4TGetImportCardHolderDataStatus, the XML-API equivalent of the SQL
    // import-status table lookup) - returned here so callers can surface it rather than lose it.
    //
    // Returns (BatchReference, Inconclusive) - Inconclusive is true when AMAG's own synchronous
    // response didn't confirm a definite outcome (ImportResult "ImportRecord", not "ImportSuccessful"
    // and not a specific named error). Confirmed live 2026-07-25: a request reporting this ("Waiting
    // Import") had actually succeeded, verified independently by re-searching for the record - so
    // this is NOT treated as failure, but callers that can independently verify (e.g. add_cardholder/
    // add_card re-checking the card exists) should do so rather than trust this text alone.
    private async Task<(string? BatchReference, bool Inconclusive)> SubmitAsync(ImportCardHolderRequest request)
    {
        var document = await _client.SubmitCardHolderImportAsync(request)
            ?? throw new McpException("No result returned from the import operation.");
        var status = document.CardHolderImportDataStatus?.FirstOrDefault()
            ?? throw new McpException("No result returned from the import operation.");

        if (status.ImportResult.Equals("ImportSuccessful", StringComparison.OrdinalIgnoreCase))
        {
            return (document.BatchReference, false);
        }

        if (!status.ImportResult.Equals("ImportRecord", StringComparison.OrdinalIgnoreCase))
        {
            throw new McpException($"Import failed: {status.ImportResultDescription ?? status.ImportResult}");
        }

        // "ImportRecord" is AMAG's neutral/echo default, not a real error - but confirmed live
        // 2026-07-25 both ways: one request reporting this had actually succeeded, another reporting
        // the exact same thing had actually failed ("MoreThanOneCustomerCode") once checked via the
        // deferred status endpoint. AMAG's synchronous response here genuinely doesn't validate in
        // real time - poll the deferred status a few times (bounded, see PollForDefinitiveStatusAsync)
        // rather than guess either way after a single check.
        if (document.BatchReference is not null)
        {
            var deferredStatus = await PollForDefinitiveStatusAsync(document.BatchReference, request.ImportRequest);
            if (deferredStatus is not null)
            {
                if (!deferredStatus.ImportResult.Equals("ImportSuccessful", StringComparison.OrdinalIgnoreCase))
                {
                    throw new McpException($"Import failed: {deferredStatus.ImportResultDescription ?? deferredStatus.ImportResult}");
                }

                return (document.BatchReference, false);
            }
        }

        // Still inconclusive even after the full bounded retry budget - can't confirm either way.
        return (document.BatchReference, true);
    }

    // Hard-bounded: exactly 4 attempts, increasing delays, ~15s total wall-clock time - this can
    // never hang or loop indefinitely. If AMAG still hasn't resolved the batch to a definitive
    // result (anything other than "ImportRecord") within that budget, this gives up and returns
    // null so the caller can report "still inconclusive" honestly rather than block forever.
    private static readonly int[] PollDelaysMs = [2000, 3000, 5000, 5000];

    private async Task<ImportCardHolderStatusDto?> PollForDefinitiveStatusAsync(string batchReference, string importRequest)
    {
        foreach (var delayMs in PollDelaysMs)
        {
            await Task.Delay(delayMs);
            var deferred = await _client.GetImportCardHolderDataStatusAsync(batchReference);
            var deferredStatus = deferred?.CardHolderImportDataStatus?.FirstOrDefault(s => s.ImportRequest.Equals(importRequest, StringComparison.OrdinalIgnoreCase));
            if (deferredStatus is not null && !deferredStatus.ImportResult.Equals("ImportRecord", StringComparison.OrdinalIgnoreCase))
            {
                return deferredStatus;
            }
        }

        return null;
    }

    // For add_cardholder/add_card specifically, an inconclusive ImportResult can be resolved with
    // certainty by independently re-checking whether the card now really exists and is active -
    // the same ground-truth check already used for the pre-flight duplicate guard, just inverted.
    private async Task<string> ConfirmCardExistsSuffixAsync(int cardNumber, int customerCode)
    {
        var confirmed = await _client.HasActiveCardWithNumberAsync(cardNumber, customerCode);
        return confirmed
            ? " AMAG's immediate response was inconclusive, but an independent follow-up search confirms the card now exists and is active."
            : " AMAG's immediate response was inconclusive AND a follow-up search could not yet confirm the card exists - verify manually before assuming this worked.";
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
