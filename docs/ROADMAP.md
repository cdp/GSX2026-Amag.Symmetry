# Roadmap

Living log of phase status. Update after every phase — this is the cross-session record of where the project stands.

## Phase 0 — Connectivity spike ✅ (2026-07-22)

Proved `System.ServiceModel.Http` 8.1.2 on .NET 8 can drive the server's `TransportWithMessageCredential` + `UsernameToken` + WS-SecureConversation + `Basic256` security policy — no binding workarounds needed, clean success on the first live attempt (`G4TLogin` + `G4TGetDevices` against the real server).

## Phase 1 — `Amag.Symmetry.Client` read-only facade ✅ (2026-07-22)

Five interfaces wrapping the generated SOAP proxy, grouped by method category: `ISymmetryAuthClient`, `ISymmetryDeviceClient`, `ISymmetryCardHolderClient`, `ISymmetryAlarmActivityClient`, `ISymmetrySystemInfoClient`. Verified end-to-end against the live server through the DI-wired facade.

## Phase 2 — `Amag.Symmetry.Api` read-only REST surface ✅ (2026-07-22)

12 REST endpoints over the Phase 1 facade, with `FaultException`/`CommunicationException`/`TimeoutException` mapped to `401`/`502`/`503`/`504` `ProblemDetails` responses. Verified live via `curl` against the real server.

## Phase A — Unit tests ✅ (2026-07-22)

Refactored `SymmetryOperationRunner` behind an `ISymmetryChannel`/`ISymmetryChannelFactory` seam (the generated `SMSXMLWebServiceClient` satisfies it via a hand-written partial-class declaration outside the regenerated `ServiceReference/` folder) so it's testable without a network call. Added `Amag.Symmetry.Client.Tests` (35 tests: runner success/failure paths + one test per facade method) and `Amag.Symmetry.Api.Tests` (5 tests: fault-to-status-code mapping). All 40 tests pass.

Also filled a Phase 1 gap: `G4TGetDeviceAlarms` and `G4TGetAlarmActivityCategory` were read-only methods missed from the original interface list — added to `ISymmetrySystemInfoClient`.

## Phase B — Documentation ✅ (2026-07-22)

`README.md`, `docs/live-verification-checklist.md`, this roadmap. A project memory was saved for cross-session continuity (repo location, phase status, key decisions).

## Phase 3 — State-changing methods ✅ code-complete (2026-07-22), live-testing not yet started

New interfaces: `ISymmetryDeviceCommandClient` (device/door commands — highest physical risk), `ISymmetryAlarmMutationClient` (alarm clear/add/categorize), `ISymmetryAccessManagementClient` (access codes, reader/floor groups, rename, cardholder import, antipassback setters). 11 new REST endpoints, all gated by a `RequireConfirmationFilter` requiring `?confirm=true` or returning `428 Precondition Required` — verified live against the running API (without `confirm=true`) that the gate blocks every mutating endpoint while read-only endpoints are unaffected.

**No mutating SOAP method has actually been exercised against the live server yet** — that requires the user's explicit per-method sign-off, lowest-risk first (alarm clear, cardholder import) before highest-risk (device/door commands). See `docs/live-verification-checklist.md`.

## Phase 4 — Web UI proof of concept ✅ (2026-07-22)

Blazor Server app (`Amag.Symmetry.Web`), read-only dashboard: home/auth-check, devices (with click-through to device status), outstanding alarms, system info. Calls the REST API over plain `HttpClient` (`SymmetryApiClient`) with its own local DTOs (DTO = data transfer object, a plain data-holder class) — no dependency on `Amag.Symmetry.Client` or `System.ServiceModel`, keeping the API as the single gate over what's reachable. Chosen specifically for easy expansion/deployment to a real web server later (same Kestrel-based hosting story as the API).

Verified live: all four pages render real data from the production server (668 reader devices, 7,160 outstanding alarms, real system/version info). One bug found and fixed during verification: `AlarmDto.AlarmStatus` was typed `int` but the API serializes it as a string (global `JsonStringEnumConverter`) — changed to `string`.

No Phase 3 mutating actions are exposed in the UI — deliberately deferred, per the plan, to its own future step with dedicated confirmation-dialog design.

## Phase C — Complete the read-only surface + expand the Web UI ✅ (2026-07-23)

Added REST endpoints for all 9 remaining read-only SOAP methods that had none (`GetCommands`, `GetCurrentAntiPassbackZone`, `GetImportRecordRequests`, `GetImportCardHolderDataStatus`, `VerifyLicense`, `GetLastReaderUsedForCardHolder`, `GetLastReadersUsedForCardHolder`, `GetOutstandingAlarmsDocument`, `GetPersonalDataTitles`) plus `GetDoorStatus`. **Every one of the 31 read-only SOAP methods now has a REST endpoint and has been live-verified** — see the checklist for two (`GetImportCardHolderDataStatus`, `VerifyLicense`) that correctly reach the server but need real (non-placeholder) input data for a full success-path confirmation.

New Web UI pages: Activity search, Cardholders (search + card info + last-reader/antipassback lookups), extended System Info (personal data titles, import record request types, license verify), and a Devices fix so door-type devices call `GetDoorStatus` instead of `GetDeviceStatus`.

Added a company-wide filter (dropdown in the nav bar, `CompanyFilterState` scoped service) so any page can be limited to one company or show all. Getting this working surfaced a real Blazor Web App lesson: **interactivity must be declared once, globally** (`<Routes @rendermode="InteractiveServer" />` in `App.razor`), not per-page — mixing global + per-page `@rendermode` directives compiles fine but silently creates separate/inconsistent render boundaries, which is why the nav-bar dropdown didn't work until the per-page directives were removed.

**Real bugs found and fixed via live testing this phase:**
- Cardholder search: leaving `ActiveDateTime`/`InactiveDateTime` at .NET's `default(DateTime)` (`0001-01-01`) sent a date SQL Server's `datetime` type can't represent — caused SOAP faults on some searches and silently zeroed others. Fixed by defaulting both to a safe wide range in the API layer when unset (shields all callers, not just the Web UI).
- Devices page's "Monitor point" filter used the wrong enum member (`MONITOR_DEVICE` instead of `MONITORPOINT_DEVICE`) — AMAG's own `G4TGetDevices` implementation doesn't handle the wrong one gracefully (throws a server-side `NullReferenceException`, surfaced as a 502).
- AMAG uses `1992-01-01` (matching the system's own start date) as a "no real timestamp" sentinel (e.g., a cardholder who's never used a reader) — the Cardholders page now detects this and shows "no recorded activity" instead of the raw sentinel date.
- Company name/ID were shown inconsistently across pages (some had names, some just IDs, some neither) — standardized on "Name (ID)" everywhere so results can be cross-checked between pages.

## Phase D — Per-user login/logout for the Web UI ✅ (2026-07-23)

The API previously used one fixed service-account credential (from env vars/user-secrets) for every SOAP call, regardless of who was using the Web UI. Added support for multiple simultaneous users, each optionally logging in with their own AMAG account:

- `ISymmetryCredentialsProvider` (new interface in `Amag.Symmetry.Client`) resolves credentials per-call instead of once at startup. Default implementation (`OptionsSymmetryCredentialsProvider`) preserves today's behavior exactly. `SymmetryClientFactory`/`SymmetryOperationRunner` moved from Singleton to Scoped lifetime to support this (a Singleton can't safely consume a Scoped dependency).
- `Amag.Symmetry.Api` registers its own `HttpHeaderSymmetryCredentialsProvider` (via `TryAddScoped` override, registered before `AddAmagSymmetryClient`) that uses per-request `X-Amag-Username`/`X-Amag-Password` headers when present, falling back to the configured default otherwise. New `GET /api/health/has-default-credentials` endpoint; `GET /api/health/auth` now also returns which username was actually used.
- `Amag.Symmetry.Web` gets a `/login` page and a `Logout` nav-bar link. Credentials are held only in memory for that browser session (`AuthSessionState`, scoped per circuit) — never written to disk. The nav bar shows which username is currently in effect (the logged-in user, or the default with an explicit "(default)" label).
- This naturally supports multiple concurrent users correctly with no shared/static state: each browser session holds its own credentials, and the API already builds a fresh SOAP channel per call.

**Real bugs found and fixed via live testing (three rounds, using the known-good default account as a control to isolate the actual cause):**
- **Wrong first hypothesis, ruled out**: the manual's own sample code lowercases the password before sending it (`txtPassword.Text.ToLower()`). Applying that same lowercasing to the login page did *not* fix a real login failure — proving this particular account's password is genuinely case-sensitive, and the manual's sample is not a reliable convention to copy here.
- **Real bug #1**: `IHttpClientFactory` typed-client message handlers (`AddHttpMessageHandler`) are resolved from the factory's own internally-rotated DI scope, *not* the current Blazor Server circuit's scope — a `DelegatingHandler` reading `AuthSessionState` silently saw a different instance than the one Login/MainLayout used, so login headers were never actually attached. Fixed by having `SymmetryApiClient` read `AuthSessionState` directly (it's constructed within the correct per-circuit scope) instead of via a handler.
- **Real bug #2**: raw HTTP header values don't reliably survive special/non-ASCII characters — a real password with special characters got mangled in transit. Fixed by Base64-encoding both header values on the way out and decoding them on the way in.
- **Real bug #3, self-inflicted**: while chasing bug #1/#2, the password-lowercasing from the first (already-ruled-out) hypothesis was left in place and was actively corrupting a correctly-cased real password. Removed once the actual bugs above were fixed and this was still failing.

## Phase E — Graceful API-unavailable handling in the Web UI ✅ (2026-07-23)

`MainLayout` now tracks connectivity to the API explicitly: on circuit start, on every page navigation (subscribes to `NavigationManager.LocationChanged` - the layout itself isn't recreated between pages that share it, so without this a check made when the circuit first started would go stale and never notice the API going down later), and on login/logout. Shows a dismissable-by-retry red banner ("Could not reach the Amag Symmetry API...") distinguishing true unreachability (`HttpRequestException` with no status code - connection refused/timeout) from the API responding with an error (e.g. bad credentials, where individual pages already show their own specific error and the generic banner would be misleading).

**Real bug found via live testing** (killed the API process and watched what broke): `Devices.razor`, `Cardholders.razor` (page-load company-name lookups), and `SystemInfo.razor` (two button-triggered calls: import record requests, verify license) all called the API directly in component lifecycle/event-handler code with no try/catch. An unhandled exception during Blazor Server component rendering crashes the entire circuit (not just that component) - surfaced as the framework's built-in "unhandled error" banner at the bottom of the page, forcing a full reload, rather than the graceful inline per-page error message the rest of the codebase already used. All four call sites now degrade gracefully instead. Verified with the API killed and restarted live: all six pages return a clean 200 with zero unhandled exceptions in the server log while it's down, and the banner clears once it's back.

## Phase 5 — MCP server for natural-language access ✅ (2026-07-23)

Chose an MCP server over a standalone chat web app: the user already works through Claude Code/Desktop, so an MCP server plugs in with no new UI to build, host, or secure, and the official `ModelContextProtocol` C# SDK (NuGet, Microsoft-collaborated) made it a small, well-trodden amount of code. Settled regardless of approach, per the original deferral: v1 is read-only only — no natural-language path to any Phase 3 mutating action.

New project `src/Amag.Symmetry.Mcp` (net8.0 console app), calling `Amag.Symmetry.Api` over plain `HttpClient` — same pattern as `Amag.Symmetry.Web`, no dependency on `Amag.Symmetry.Client`/`System.ServiceModel`. 10 tools across 5 `[McpServerToolType]` classes (`HealthTools`, `DeviceTools`, `AlarmActivityTools`, `CardHolderTools`, `SystemInfoTools`): `check_symmetry_connection`, `list_devices`, `get_device_status`, `get_door_status`, `list_outstanding_alarms`, `search_activity`, `search_card_holders`, `get_cardholder_last_reader`, `get_cardholder_antipassback_zone`, `get_system_info`. Credentials mirror the Phase D pattern: `AMAG_MCP_USERNAME`/`AMAG_MCP_PASSWORD` env vars (set in the MCP client's server config) are forwarded as the same Base64-encoded `X-Amag-Username`/`X-Amag-Password` headers the Web UI's login uses; unset, the API's configured default applies.

Verified live: Node/npx (needed for the standard `@modelcontextprotocol/inspector` CLI) were unavailable in this environment, so verification used a hand-written Python JSON-RPC-over-stdio harness instead. 9 of 10 tools returned real data from the production server on the first pass; `get_door_status` failed with the generic MCP fallback message.

**Real bug found and fixed via live testing**: the MCP C# SDK only forwards a thrown exception's message to the calling LLM if the exception is (or derives from) `ModelContextProtocol.McpException` — any other exception type gets a generic `"An error occurred invoking '<tool>'."` to avoid leaking internal details, which hid the actual (useful) reason. Fixed by refactoring `SymmetryMcpClient`'s HTTP calls through shared `GetAsync<T>`/`PostAsync<T>` helpers that, on a non-success response, parse the API's `ProblemDetails` body and throw `McpException` with its `Detail`. Confirmed fixed: `get_door_status` now surfaces the real reason ("Show Door Status On Graphics preference must be set to use this function") instead of the generic message, and the other 9 tools still work after the refactor.

**Second round of live testing surfaced two more real gaps**:
- `list_outstanding_alarms`/`search_activity` had no company filter at all, unlike the Web UI's company-wide filter — a "what's outstanding at 100 Wilshire" question couldn't be answered. Fixed by adding an optional `companyId` parameter to both tools; since AMAG's alarm/activity SOAP requests have no company field at all, filtering happens client-side in `SymmetryMcpClient` after fetching results (same approach the Web UI's `CompanyFilterState` already uses). `search_activity`'s single-page fetch size was also bumped from 50 to 500 to reduce (not eliminate) the chance that a company's records fall outside the fetched page on a high-volume day across the whole system — full bookmark-based pagination isn't implemented, so this is a documented, not a silent, limit.
- "List cardholders at 100 Wilshire" (no name given) turned out to be a **genuine limitation of AMAG's own API**, not a bug: `G4TGetCardHolderInformation`'s search only supports last name/card number/employee reference (`enCardHolderSearchMethod` has no company-only option), so there is no way to query "all cardholders for company X" at all — confirmed by inspecting the generated `XML_CardHolderRequest` type, which has no company field. Even the Web UI can only narrow an already-executed name/cardnumber/employee-ref search by company afterward, not start from company alone. `search_cardholders`'s tool description now says this explicitly so the LLM reports the limitation instead of guessing at a workaround.

**Third round, prompted by "how would I find everyone with access to a building?"**: added `check_cardholder_access_to_company` — given a specific cardholder (by name/card/employee ref) and a company ID, reports whether they have a matching AccessGroup/ReaderGroup/Reader grant there, and which one. This works because `GetCardHolderInformation` returns each cardholder's full access breakdown (`AccessGroups[]`, each with embedded `ReaderGroups[]`/`Readers[]`, each carrying its own `CompanyID`) when the request sets `IncludeCardAccessRights: true` — previously unused by this project. Verified live both ways: a true match (Aaron Smith, cardholder 89455, has an enabled "1100 Glendon - FL21 24/7" access group at company 67) and true negatives (the same search against company 55 correctly shows no access).

This still can't answer "list everyone with access to company X" from scratch, and that turned out to be a more interesting dead end than first thought. The cardholder search enum (`enSearchMethod`) does define `SEARCH_BY_LF_READER`, `SEARCH_BY_LF_READERGROUP`, and `SEARCH_BY_LF_FLOORGROUP` — the exact reverse-lookup (reader/group → cardholders) that would make a bulk building-access list buildable. But live-testing against this server returned empty results for all three, even against ground-truth-known-good inputs: reader 582 ("100 Wilshire-Cab05", confirmed real recent activity) and reader group 162 ("1100 Glendon - Lobby Doors", confirmed a real enabled member via the new tool above) both returned zero cardholders. So this installation's XML API doesn't functionally support that reverse lookup, regardless of what the WSDL declares — a genuine dead end, not an unbuilt feature. A true "everyone with access to building X" list still requires a native Symmetry report/export run by an AMAG administrator, outside this API entirely.

Final step is the user's alone: add the server to their Claude Code/Desktop MCP config and restart that app, then confirm in a fresh conversation that the tools appear and answer a real natural-language question correctly.

## Phase 3 live-testing — first attempt, 2026-07-23: incident, paused

Began live sign-off testing of Phase 3's mutating methods, starting with the highest-risk category (device commands) at the user's request to "start to implement functions to open doors." Followed the established safety process: verified the underlying REST endpoint had never been tested by anyone, chose a specific door (15821 Ventura - Gym Door, deviceID 331) the user could personally observe, used the read-only `GetCommands` endpoint to confirm the exact real command available (`Grant Access`, commandCode 18273) rather than guessing, and got explicit real-time go-ahead before sending.

**Result: a real production incident**, not a near-miss. The first call succeeded with no observed effect. A second, identical call was sent to give the user another chance to observe it — this one left a process hung/blocking in the underlying SQL Server database, which took the whole system's client/server connection offline (not just this one door) and did not self-recover. The user identified and killed the stuck SQL process directly, which restored service. See `docs/live-verification-checklist.md`'s incident writeup for full detail.

This is now treated as a confirmed, serious reliability finding about AMAG's own XML Open Integration Module (or this installation's database) under `G4TSendDeviceCommand` — not a bug in this codebase, since the request was well-formed and matched the device's own advertised command. **Live-testing of `G4TSendDeviceCommand` and `G4TSendPCDoorControlAccessCommand` is paused** pending the user's decision on how to proceed, ideally after consulting AMAG support. No other Phase 3 mutating method has been affected or tested.

## Phase 3 live-testing — resolved, `Grant Access` wired into both surfaces, 2026-07-24

The outage above was later determined by the user, from other evidence, to be coincidental rather than caused by the command. Separately, a real documentation-adherence bug was found and fixed: the manual warns against querying `GetCommands` with `ALL_COMMAND`, and the API silently defaulted to it - both `GetDeviceCommands` and `SendDeviceCommand` now reject `ALL_COMMAND` explicitly. `Grant Access` was then re-sent three more times with explicit confirmation each time, all successful, and confirmed independently via `[multMAXTxn].[dbo].[OperatorActivityTable]` in SQL Server. `G4TSendDeviceCommand` (for this one command) is now considered live-verified.

With that in place, the user asked to wire `Grant Access` into both remaining surfaces:

- **MCP**: `grant_door_access(deviceId, confirm)` added to `Amag.Symmetry.Mcp` - the first mutating tool exposed to natural-language use, deliberately ending v1's read-only-only scope. Hardcoded to the one verified command, requires an explicit `confirm: true` argument (throws `McpException` without it). Verified live end-to-end through the actual MCP tool-call path.
- **Web UI**: a "Grant Access" link added to the Devices page, next to "Status", for reader devices. Clicking it never executes anything directly - it opens an inline warning box naming the exact device with a "Yes, grant access" / "Cancel" choice, so the mutating call only fires on a second, explicit click. Verified live via Playwright browser automation (668 "Grant Access" links rendered, one clicked, confirm box captured, "Cancel" verified to close without acting, no console errors) - the actual "Yes, grant access" path was deliberately not exercised again in this automated check, since it would trigger a real door action.

Both surfaces call the exact same verified request shape (`commandCode 18273`, `CommandType: MANUAL_COMMAND`, against `/api/devices/commands?confirm=true`). `G4TSendPCDoorControlAccessCommand` and every other Phase 3 mutating method remain untested and unexposed on both surfaces.

Also added, same day, at the user's request: an **Excel export** button on the Activity page, producing a real `.xlsx` (via `ClosedXML`) from the current search's filtered results, downloaded through a small JS interop helper since Blazor Server can't return a file directly from a component. Verified live: downloaded and parsed the resulting file with `openpyxl`, confirming real headers and 50 real data rows.

## Activity report: real pagination + Tenant column, 2026-07-24

Live use immediately surfaced two real gaps in what had just shipped: the Activity page was silently capped at 50 results (no way to get more), and a specific building's activity ("15821 Ventura") showed nothing at all. Investigated rather than assumed:

- **Pagination was the real bug.** `SearchActivityAsync` always called the plain `/api/activity/search` with a fixed `pageSize` (default 50) and no continuation. Live testing showed a single 30-second window alone can return 24 system-wide records - a full day is easily thousands, so 50 (or even 500, the MCP tool's earlier bump) was nowhere near enough. Fixed properly: `SearchActivityAllPagesAsync` loops through `/api/activity/search/document`'s real bookmark pagination (confirmed live: page 2's first record picks up exactly where page 1's last one ended) until exhausted or a 50-page safety cap, reporting the cap honestly in the UI rather than truncating silently. Verified live: an unfiltered day-search went from a hard 50 to 852 real results.
- **The "missing" 15821 Ventura activity turned out to be correct behavior, not a bug**: the server's clock read 00:53 on 2026-07-24 when checked - "today" had barely started, so there was genuinely almost no foot-traffic activity anywhere yet. Widening the range to include the prior day surfaced 154 real results for that company once pagination was fixed, confirming the fix works rather than just moving the bug.

Separately, the user asked for the report to show tenant info the same way Symmetry's own report does. Investigated two candidate sources live rather than guessing: the activity record's own `EmployeeNumber` field (confirmed to mirror the cardholder's `EmployeeReference` - not tenant-specific, e.g. a security vendor's role description) versus AMAG's dedicated Personal Data custom fields (confirmed via `GetPersonalDataTitles` that this installation defines `Building`/`Tenant`/`Suite` per company). The user confirmed Personal Data was what they meant. Implemented as a new **Tenant** column: for each unique `CardHolderID` in the results, looks up that cardholder via `SEARCH_BY_LF_CARDHOLDER` (confirmed live to genuinely work, unlike `SEARCH_BY_LF_READER`/`READERGROUP`/`FLOORGROUP` from the earlier "who has access" investigation) with `IncludePersonalData: true`, matches against whichever Personal Data slot is titled "Tenant" for *that cardholder's own company* (titles aren't a fixed index - fetched and cached per company as encountered), and joins the result back in. Verified live: real tenant names (e.g. "Douglas Emmett Management", "National Cement") appeared correctly alongside real activity rows. Capped at 300 cardholder lookups as a safety bound; a best-effort enrichment that degrades gracefully (activity results still show even if this fails partway through).

Both fixes now also flow into the Excel export (added Tenant column, exports whatever the full paginated/filtered result set is, not just one page).
