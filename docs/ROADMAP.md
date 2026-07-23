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

## Phase 5 — LLM natural-language interface (design deferred)

Decision between an MCP server (usable natively from Claude Code/Desktop) vs. a standalone chat web app deferred until after Phase 3 ships and the REST surface is proven out. Settled regardless of approach: v1 is read-only only — no natural-language path to any mutating action until a dedicated explicit-confirmation design exists.
