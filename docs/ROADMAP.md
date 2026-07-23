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

Blazor Server app (`Amag.Symmetry.Web`), read-only dashboard: home/auth-check, devices (with click-through to device status), outstanding alarms, system info. Calls the REST API over plain `HttpClient` (`SymmetryApiClient`) with its own local DTOs — no dependency on `Amag.Symmetry.Client` or `System.ServiceModel`, keeping the API as the single gate over what's reachable. Chosen specifically for easy expansion/deployment to a real web server later (same Kestrel-based hosting story as the API).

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

## Phase 5 — LLM natural-language interface (design deferred)

Decision between an MCP server (usable natively from Claude Code/Desktop) vs. a standalone chat web app deferred until after Phase 3 ships and the REST surface is proven out. Settled regardless of approach: v1 is read-only only — no natural-language path to any mutating action until a dedicated explicit-confirmation design exists.
