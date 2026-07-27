# Amag.Symmetry

A modern .NET 8 integration with an AMAG Symmetry access-control system's XML Open Integration Module (a SOAP/WCF web service, `smsXMLWebService`), wrapped in a REST API.

Built from `9600-0469 XML Open Integration Module Installation and User Guide, Issue 9.5.3v1.pdf` and the live WSDL at the target server's `/smsXMLWebService/SMSXMLWebService.svc?wsdl` endpoint.

**This talks to a live production access-control system.** See [docs/ROADMAP.md](docs/ROADMAP.md) for phase status and [docs/live-verification-checklist.md](docs/live-verification-checklist.md) for which SOAP methods are safe to call and which require explicit sign-off before live use.

## Architecture

```
src/
  Amag.Symmetry.Client/   SOAP client library - generated WCF proxy (Generated/) wrapped in
                           interfaces grouped by method category (auth, devices, cardholders,
                           alarms/activity, system info, and Phase 3's mutating groups).
  Amag.Symmetry.Api/      ASP.NET Core minimal API exposing the facade as REST endpoints,
                           with SOAP faults mapped to ProblemDetails HTTP responses.
  Amag.Symmetry.Spike/    Throwaway console app that proved SOAP connectivity on .NET 8
                           before the real library was built. Kept as a standalone smoke test.
  Amag.Symmetry.Web/      Blazor Server dashboard - calls the REST API over plain HttpClient, no
                           dependency on Amag.Symmetry.Client or System.ServiceModel. Pages:
                           home/auth-check, devices (incl. device/door status, and a "Grant
                           Access" action on reader devices - see below), outstanding alarms,
                           activity search (with Excel export), cardholders (search, card info,
                           last-reader/antipassback lookups), system info. A company filter in
                           the nav bar (CompanyFilterState, scoped per circuit) can limit any
                           page to one company or show all. A /login page lets a user log in
                           with their own AMAG account (held in memory for that browser session
                           only, never persisted) - the nav bar shows which username is
                           currently in effect. Without logging in, calls use the API's
                           configured default credentials, if any.
  Amag.Symmetry.Mcp/      MCP (Model Context Protocol) server - lets an LLM (e.g. Claude Code/
                           Desktop) answer natural-language questions against the live system,
                           and (as of one live-verified tool) take one specific real action:
                           granting door access. Calls the REST API over plain HttpClient, same
                           pattern as Amag.Symmetry.Web. See "MCP server" below for setup and the
                           mutating tool's safety details.
tests/
  Amag.Symmetry.Client.Tests/   Unit tests for the facade + operation runner (mocked channel,
                                 no network calls).
  Amag.Symmetry.Api.Tests/      Unit tests for the fault -> HTTP status mapping.
docs/
  ROADMAP.md                    Phase-by-phase status log - update after every phase.
  live-verification-checklist.md  Per-SOAP-method live-test record (safe-anytime vs. requires sign-off).
```

Interfaces return the **generated SOAP DTOs** (DTO = data transfer object, a plain class that just holds data, with no behavior) **directly** (e.g. `XML_Device[]`) rather than duplicating them by hand - these are plain data-contract POCOs, not WCF machinery, so this avoids pointless duplication while keeping actual `System.ServiceModel` types out of consumer code (the API project never references `System.ServiceModel` itself).

Read-only and mutating operations are split into **separate interfaces** (`ISymmetryDeviceClient` vs. `ISymmetryDeviceCommandClient`, etc.) so the read-only/state-changing boundary is structural, not just convention.

Credentials are resolved per-call via `ISymmetryCredentialsProvider`, not fixed once at startup — the default implementation just reads `SymmetryClientOptions` (unchanged behavior for the Spike and any host that doesn't need more). `Amag.Symmetry.Api` registers its own implementation that reads per-request `X-Amag-Username`/`X-Amag-Password` headers (Base64-encoded) when the Web UI's logged-in user sent them, falling back to the configured default otherwise. This is what lets multiple people use the Web UI at once, each under their own AMAG account, with no shared/static credential state anywhere in the stack.

## Authorization & identity model: does this reflect what a user could do via the GUI?

Two different answers depending on which surface is used - worth understanding before granting anyone access to either.

**Web UI - yes, faithfully.** `HttpHeaderSymmetryCredentialsProvider` forwards whatever AMAG username/password the logged-in user entered (via `/login`), per-request, all the way down to the real `G4TLogin` SOAP call. Every action executes as *that specific operator's own AMAG identity*, and AMAG's own server enforces whatever permissions/company scoping that operator has - identical to using the native Symmetry client. If an operator's AMAG account can't touch a given company/building, API calls under their session fail for the same reason a GUI login would. Without logging in, calls fall back to the API's configured default service-account credentials.

**MCP - not necessarily.** MCP only forwards per-user credentials if `AMAG_MCP_USERNAME`/`AMAG_MCP_PASSWORD` env vars are set on the server process (see "MCP server" below); otherwise it silently falls back to the same default service account as an unauthenticated Web session. Either way, that's *one fixed identity for the whole MCP server process* - not scoped per conversation or per person. Whoever can invoke the MCP tools acts under that single account's permissions, not "what this particular person's own GUI login would allow." If that account has broad/admin-level AMAG access, MCP effectively grants that same breadth to anyone with access to the Claude session, regardless of their individual AMAG role. Treat the MCP server's configured credentials as the real permission boundary, and scope that account deliberately rather than assuming it mirrors any one person's GUI access.

**A separate, orthogonal gap**: even with correct identity, `G4TImportCardHolderData` (the mechanism behind add-cardholder/add-card/activate-deactivate/access-rights in both Phase 3 and this project's newer mutation UI/tools) is AMAG's bulk-import mechanism, built for HR-feed provisioning. It enforces the hard server-side rules (valid enum values, mandatory fields, cross-company grant restrictions) but it's an open question whether it replicates every soft validation/workflow the interactive GUI's cardholder-edit screen enforces client-side (confirmation prompts, specific reason-code requirements, etc.). This is exactly why these mutating operations are marked "not yet live-tested" in the checklist - the first live test of each should specifically watch for AMAG silently accepting something the GUI would have blocked or handled differently.

## Setup

### 1. Regenerate the SOAP client (only needed if the WSDL changes)

```powershell
dotnet tool install -g dotnet-svcutil   # once
cd src/Amag.Symmetry.Client/Generated
dotnet-svcutil "https://<server>/smsXMLWebService/SMSXMLWebService.svc?wsdl" --outputFile ServiceReference/SymmetryClient.cs -n "*,Amag.Symmetry.Client.Generated"
```

### 2. Credentials

Never hardcoded, never in `appsettings.json`. Two places need them independently:

**`Amag.Symmetry.Spike`** (env vars, per-session):
```powershell
$env:AMAG_USERNAME = "..."
$env:AMAG_PASSWORD = "..."
dotnet run --project src/Amag.Symmetry.Spike
```

**`Amag.Symmetry.Api`** (user-secrets, persists across runs):
```powershell
cd src/Amag.Symmetry.Api
dotnet user-secrets set "Amag:Symmetry:Username" "..."
dotnet user-secrets set "Amag:Symmetry:Password" "..."
```

### 3. Run

```powershell
dotnet build
dotnet test
dotnet run --project src/Amag.Symmetry.Api   # http://localhost:5096, Swagger at /swagger in dev
dotnet run --project src/Amag.Symmetry.Web   # http://localhost:5199 - needs the API running; base URL configured via SymmetryApi:BaseUrl in appsettings.json
```

## Deploying to another machine

**Prerequisites on the target machine**: network access to the AMAG server (`sweb.smartsitesecurity.com:8443`) - likely restricted to a specific network/VPN, confirm this first - and fresh credentials set there (never copy `dotnet user-secrets` over; it's tied to a per-project GUID in that machine's own profile). Env vars work as a cross-machine-friendly alternative to `dotnet user-secrets`, since ASP.NET Core's config system reads double-underscore-separated env vars automatically:
```powershell
$env:Amag__Symmetry__Username = "..."
$env:Amag__Symmetry__Password = "..."
```

**Option 1 - copy the source, build there**: needs the .NET 8 SDK on the target machine.
```powershell
dotnet build
dotnet run --project src/Amag.Symmetry.Api
dotnet run --project src/Amag.Symmetry.Web
```
Then re-register the MCP server in Claude Code/Desktop on that machine, pointing `--project` at the new path.

**Option 2 - self-contained publish, copy just the output**: the target machine needs *nothing* installed - no .NET SDK, no runtime - since the .NET runtime is bundled into each output folder. Larger (~70-110MB per app vs. a few MB framework-dependent), but zero-dependency. Verified live 2026-07-24: all three published independently as standalone `.exe`s with no `dotnet` on the PATH involved in running them, Web correctly reaching a separately-running published Api via an env var override, and the published MCP server registering all 12 tools correctly.
```powershell
dotnet publish src/Amag.Symmetry.Api -c Release -r win-x64 --self-contained -o publish/api
dotnet publish src/Amag.Symmetry.Web -c Release -r win-x64 --self-contained -o publish/web
dotnet publish src/Amag.Symmetry.Mcp -c Release -r win-x64 --self-contained -o publish/mcp
```
Copy the three `publish/*` folders to the target machine (they don't need to keep their relative layout - each is self-contained), then run the `.exe` inside each:
```powershell
.\Amag.Symmetry.Api.exe --urls http://localhost:5096
.\Amag.Symmetry.Web.exe --urls http://localhost:5199
```
`Amag.Symmetry.Web`'s API base URL can be overridden without touching `appsettings.json` via `$env:SymmetryApi__BaseUrl = "http://localhost:5096"` before launching, useful if the API ends up on a different host/port on the new machine. For the MCP config's `command`/`args` (see "MCP server" below), point `command` directly at the published `Amag.Symmetry.Mcp.exe` instead of `dotnet run --project ...`.

## MCP server

`Amag.Symmetry.Mcp` exposes 10 read-only tools (device status, alarms, activity search, cardholder lookups, system info) over stdio, using the official `ModelContextProtocol` C# SDK. It calls `Amag.Symmetry.Api` over HTTP, so **the API must already be running** (`dotnet run --project src/Amag.Symmetry.Api`).

First, build it once:
```powershell
dotnet build src/Amag.Symmetry.Mcp
```

To use it from Claude Code or Claude Desktop, add it to that app's MCP server config, pointing `command` directly at the built `.exe` — **not** `dotnet run --project`. `dotnet run` re-triggers a full MSBuild step on every launch, which is slow, fails outright if a previous instance's process still has the output locked (a real failure mode - the launcher silently retries the copy 10 times, then gives up), and can leak build warnings/errors onto stdout, corrupting the JSON-RPC stream the MCP host is trying to read:

```json
{
  "mcpServers": {
    "amag-symmetry": {
      "command": "C:\\Users\\cdp\\source\\repos\\Amag.Symmetry\\src\\Amag.Symmetry.Mcp\\bin\\Debug\\net8.0\\Amag.Symmetry.Mcp.exe",
      "args": [],
      "env": { "AMAG_API_BASE_URL": "http://localhost:5096" }
    }
  }
}
```

Restart Claude Code/Desktop after adding this for the tools to appear. After pulling code changes, rebuild (`dotnet build src/Amag.Symmetry.Mcp`) and restart Claude Code/Desktop again to pick them up — the exe path doesn't change, just its contents.

Credentials work like the Web UI's login, adapted for a single-process server: if `AMAG_MCP_USERNAME`/`AMAG_MCP_PASSWORD` are set in the `env` block above, they're forwarded as the same headers a logged-in Web UI session sends. Left unset, calls use the API's configured default credentials, if any.

Tool errors surface the real reason from the API (e.g. an AMAG precondition like "Show Door Status On Graphics preference must be set") rather than a generic message — tool code must throw `ModelContextProtocol.McpException` for this to work; other exception types are deliberately reduced to a generic message by the SDK to avoid leaking internal details.

`list_outstanding_alarms` and `search_activity` both take an optional `companyId` to restrict results to one company/building (e.g. "what's outstanding at 100 Wilshire") — look up the ID first via `get_system_info`. AMAG's underlying alarm/activity queries have no company field at all, so this filters client-side after fetching results, same as the Web UI's company filter; `search_activity` fetches up to 500 matches per call, so a company's records could still be missed on an extremely high-volume day across the whole system if you don't narrow the date range.

`check_cardholder_access_to_company` answers "does this specific person have access at building X" (not just whether they've used it) — search by name/card number/employee ref, then it reports the exact Access Group / Reader Group / individual Reader grant(s) matching the given company ID, using `GetCardHolderInformation`'s `IncludeCardAccessRights` data. There is still no way to go the other direction and list every cardholder with access to a company from scratch: AMAG's cardholder search enum does define `SEARCH_BY_LF_READER`/`SEARCH_BY_LF_READERGROUP`/`SEARCH_BY_LF_FLOORGROUP` search modes that would enable exactly that reverse lookup, but live-testing against this server returned empty results for all three even against known-good inputs (a reader with confirmed recent activity, a reader group with a confirmed enabled member) — so that reverse lookup doesn't function on this installation regardless of what the WSDL declares. A true "everyone with access to building X" list still requires a native Symmetry report/export run by an AMAG administrator, outside this API.

### Example queries

Once the MCP server is registered, you can ask things like:

- "Is the Amag Symmetry connection working right now?" → `check_symmetry_connection`
- "What companies are configured in the system, and what are their IDs?" → `get_system_info`
- "List all reader devices." / "Show me the door devices." → `list_devices`
- "What's the status of device 583?" → `get_device_status`
- "What's the status of door 583?" → `get_door_status` (needs "Show Door Status On Graphics" enabled for that door, or you'll get that exact error back)
- "What alarms are currently outstanding at 100 Wilshire?" → `get_system_info` (to resolve the company ID), then `list_outstanding_alarms`
- "Show me all activity at 100 Wilshire yesterday." → `get_system_info`, then `search_activity`
- "Find cardholders with the last name Smith." → `search_card_holders`
- "When did cardholder 98997 last use a reader, and which one?" → `get_cardholder_last_reader`
- "What's cardholder 98997's current antipassback zone?" → `get_cardholder_antipassback_zone`
- "Does Aaron Smith have access at 1100 Glendon?" → `get_system_info` (to resolve the company ID), then `check_cardholder_access_to_company`
- "Grant access at the 15821 Ventura Gym Door." → `list_devices` (to find/confirm the exact device), then `grant_door_access` — **requires `confirm: true`**, a real physical action on a live door (see below)

### Mutating tool: `grant_door_access`

The one mutating capability exposed via MCP so far. Grants access at a specific reader device — simulates a valid badge read (momentary unlock, auto-relocks per that door's own configured timing). This is a **real, physical action on a live production door**, not a simulation.

- Requires an explicit `confirm: true` argument in the tool call; without it, the tool throws an error and takes no action. This is on top of whatever approval your MCP host (Claude Code/Desktop) itself prompts for.
- Hardcoded to the one specific, live-verified command (`Grant Access`, commandCode 18273) — this is deliberately not a generic "send any command" tool. Sending other device commands (lock, disable reader, toggle modes, etc.) is not exposed here.
- Live-verified 2026-07-23 against a real door (15821 Ventura - Gym Door, deviceID 331), including an end-to-end MCP tool-call test, not just the underlying REST endpoint. See `docs/live-verification-checklist.md` for the full incident/resolution history before pointing this at a new device — a real (later resolved as unrelated) production outage happened during this same testing session.
- `G4TSendPCDoorControlAccessCommand` and all other Phase 3 mutating methods remain untested and are **not** exposed via MCP.

**What the read-only tools genuinely can't do**, confirmed via live testing rather than assumed: list every cardholder with access to a building/company from scratch (no such query exists or functions in this API), or show a cardholder's Floor Group/Access Code assignments (never returned by any read call in this schema).

## Web UI: Grant Access and Excel export

The Devices page (`/devices`) now has a **"Grant Access"** link next to "Status" for reader devices — the same live-verified action as the MCP tool above, and the only mutating capability anywhere in the Web UI. Clicking it doesn't execute anything by itself: it opens an inline warning box naming the exact device, with a red "Yes, grant access" button and a "Cancel" link, so a click can never send the command by accident. Verified live via browser automation: the warning box renders correctly and "Cancel" closes it with no action taken.

The Activity page (`/activity`) has an **"Export to Excel"** link, shown once a search has results *and* the Tenant column has finished loading (not before - it only appears once the last screen update is done, so an export always includes the tenant info it displays). It builds a real `.xlsx` workbook (via `ClosedXML`) from the currently-filtered results client-side in the Blazor component - matching whatever company filter and date range are active - and triggers a browser download through a small JS interop helper (`wwwroot/download.js`), since Blazor Server components can't return a file response directly. Verified live: downloaded and opened the resulting file, confirming real headers and real row data.

The results line also shows **which timezone the displayed times are in** (e.g. "1410 result(s). (times shown in PDT)"), read from each activity record's own `TimeZoneCode` field rather than hardcoded - AMAG tags each record with its zone instead of encoding an offset directly on the timestamp (confirmed live: the system's own current-time field carries an explicit `-07:00` offset, while activity timestamps don't, and only make sense paired with that per-record zone code). A different Symmetry installation could run in a different timezone entirely, so this must come from the data, not an assumption.

Activity search now does **real pagination** rather than a fixed cap: it was silently capped at 50 results with no way to get more, and live testing found a single 30-second window alone can return 24 system-wide records - a full day easily exceeds any reasonable fixed cap, and a specific building's activity could be missing entirely as a result. It now loops through `GetActivityDocument`'s real bookmark pagination (verified live: page 2 picks up exactly where page 1 ended) until results are exhausted or a 50-page safety cap is hit - the cap is reported honestly in the UI ("Stopped at the safety limit...") rather than silently truncating. Both the Web UI and the MCP `search_activity` tool use this now (the MCP tool previously had the same class of gap - a fixed 500-record cap with no pagination).

**Page size matters a lot for speed**: live-timed a 2-day, ~10,000-record system-wide fetch at three page sizes - 200/page took ~75s (50 round trips), 2000/page took ~10s, 5000/page took ~2.3s per page with no server-side degradation up to 20,000/page tested. Per-call overhead dominates, not payload size, so both projects now default to `pageSize=5000` - the same 50-page safety cap now covers 250,000 records (not 10,000) while typically finishing much faster too. A 2-day, all-companies search that used to take ~75s (and still hit the cap) now completes in ~19s with no truncation.

The report also includes a **Tenant** column, cross-referencing each row's `CardHolderID` to that cardholder's Personal Data via `SEARCH_BY_LF_CARDHOLDER` (verified live to actually work, unlike the reader/reader-group/floor-group search modes - see the MCP section above) and matching against whichever Personal Data field is titled "Tenant" for that cardholder's own company (titles aren't fixed - fetched per company via `GetPersonalDataTitles` and cached). Deduplicated per unique cardholder (the same person often appears many times in one day), capped at 300 lookups as a safety bound. This is a best-effort enrichment - if it fails partway through, the underlying activity results still display.

Per-cardholder lookups run with bounded concurrency (these are independent read-only calls, a different risk profile than the mutating device-command path elsewhere in this project) - configurable via `ActivityReport:TenantLookupConcurrency` in `appsettings.json` (default `5`), but hard-capped at `5` in code regardless of what config says, so a careless config value can't push more concurrent load at this AMAG installation than this project has decided is acceptable. Verified live: dropped a 2-day search's tenant-lookup phase from ~68s (sequential) to ~16s (concurrency 5); confirmed the hard cap actually holds by setting config to `100` and seeing no further speedup.

## Demo mode

`Amag.Symmetry.Api` supports a **demo mode** for showing the app to an audience without exposing real cardholder/company PII or risking a write to the live production system. It's a startup-time-only flag - not runtime-changeable, and nothing is ever persisted to disk:

```powershell
$env:DemoMode__Enabled = "true"
dotnet run --project src/Amag.Symmetry.Api
```

(Or set `"DemoMode": { "Enabled": true }` directly in `appsettings.json`/`appsettings.Development.json` - it defaults to `false`.) The Web UI and MCP server need **no changes at all** to work with it - they only ever see what the API returns.

When enabled:
- **Every read response has PII scrubbed** - names, card numbers, employee references, company/building/tenant names, and device/reader/door location text are all replaced with consistently-mapped fake data (built from [Bogus](https://github.com/bchavez/Bogus) for realistic variety). The same real value always produces the same fake value for as long as the API process stays up (e.g. a cardholder shows the same fake name everywhere - Cardholders page, Activity log, Alarms), but the whole mapping is in-memory only and resets to entirely different fake values on the next restart. Internal IDs (`CardHolderID`, `DeviceID`, `CompanyID`, `AlarmID`, etc.) are left untouched since other parts of the app rely on them for filtering/linking and they aren't human-identifying on their own.
- **Every mutating endpoint is hard-blocked**, returning a `403 "Demo mode active"` regardless of `?confirm=true` - AMAG is never called. This is enforced two ways: an `IEndpointFilter` (`DemoModeBlockFilter`) short-circuits before the request handler runs, *and* the three mutation-client interfaces are structurally replaced in DI with implementations that just throw, so the SOAP-calling code is physically absent from the container, not merely blocked by a filter a future endpoint might forget to attach.

## Safety rails

- Mutating REST endpoints (Phase 3 - device commands, alarm clear/add, cardholder import, access-code/group edits) require an explicit `confirm=true` query parameter; omitting it returns `428 Precondition Required` describing what the call would do instead of executing it.
- Live-testing any individual mutating SOAP method against the production server requires the user's explicit per-method sign-off - see the checklist doc. Lowest-physical-risk methods (alarm clear, cardholder import) go first; device/door commands (which physically unlock doors) go last and get tested against a door the user controls and can observe.