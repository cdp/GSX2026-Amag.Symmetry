# Live verification checklist

One row per SOAP method exposed by `smsXMLWebService` (45 total, confirmed directly from the generated client — the WSDL summary tool quoted "47" earlier in the project's history, but a direct count of `OperationContractAttribute` entries in the generated code is authoritative and gives 45).

**Read-only methods are safe to call anytime** against the live production server. **Mutating methods require the user's explicit sign-off before each first live exercise** — lowest physical-risk first (alarm clear, cardholder import), highest-risk last (device/door commands, which physically unlock doors). Never mark a mutating method "verified" without the user having explicitly authorized that specific live call.

| Method | Category | Type | REST endpoint | Last verified | Result |
|---|---|---|---|---|---|
| G4TLogin | Auth | Read-only | `GET /api/health/auth` | 2026-07-22 | Success — login true |
| G4TGetDevices | Devices | Read-only | `GET /api/devices` | 2026-07-22 | Success — 668 real reader devices returned |
| G4TGetDeviceStatus | Devices | Read-only | `GET /api/devices/{id}/status` | 2026-07-22 | Success |
| G4TGetDoorStatus | Devices | Read-only | `GET /api/doors/{id}/status` | not yet verified | |
| G4TGetDeviceAlarms | Devices/SystemInfo | Read-only | `GET /api/devices/{id}/alarm-definitions` | not yet verified | added this session |
| G4TGetCardHolderInformation | CardHolder | Read-only | `POST /api/cardholders/search` | 2026-07-22 | Success — round-tripped, empty result for filter used |
| G4TGetCardHolderInformationDocument | CardHolder | Read-only | `POST /api/cardholders/search/document` | not yet verified | |
| G4TGetOutstandingAlarms | Alarms | Read-only | `GET /api/alarms/outstanding` | 2026-07-22 | Success — large real alarm dataset returned |
| G4TGetOutstandingAlarmsDocument | Alarms | Read-only | none yet | not yet verified | |
| G4TGetActivity | Alarms/Activity | Read-only | `POST /api/activity/search` | not yet verified | |
| G4TGetActivityDocument | Alarms/Activity | Read-only | `POST /api/activity/search/document` | not yet verified | |
| G4TGetLastReaderUsedForCardHolder | Alarms/Activity | Read-only | none yet | not yet verified | |
| G4TGetLastReadersUsedForCardHolder | Alarms/Activity | Read-only | none yet | not yet verified | |
| G4TGetLastCardTransactionsForAReader | Alarms/Activity | Read-only | `GET /api/readers/{id}/transactions/last` | 2026-07-22 | Success |
| G4TGetLastCardTransactionsForAReaderGroup | Alarms/Activity | Read-only | `GET /api/reader-groups/{id}/transactions/last` | not yet verified | |
| G4TGetSystemParameters | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetVersionInformation | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetCompanies | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetAccessGroups | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetTimeCodes | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetBadgeFormats | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetDeviceTypes | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetAdminTypes | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetCommandTypes | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetAlarmActivityCategory | SystemInfo | Read-only | bundled in `GET /api/system/info` | not yet verified | added this session, after the last live test of that endpoint |
| G4TGetPersonalDataTitles | SystemInfo | Read-only | none yet | not yet verified | |
| G4TGetCommands | SystemInfo | Read-only | none yet | not yet verified | |
| G4TGetCurrentAntiPassbackZone | SystemInfo | Read-only | none yet | not yet verified | |
| G4TGetImportRecordRequests | SystemInfo | Read-only | none yet | not yet verified | |
| G4TGetImportCardHolderDataStatus | SystemInfo | Read-only | none yet | not yet verified | |
| G4TVerifyLicense | SystemInfo | Read-only | none yet | not yet verified | |
| G4TClearOutstandingAlarm | Alarms | **Mutating** | `POST /api/alarms/{alarmId}/clear?confirm=true` | not yet verified | requires sign-off — lowest risk, test first |
| G4TAddAlarms | Alarms | **Mutating** | `POST /api/alarms/import?confirm=true` | not yet verified | requires sign-off |
| G4TAddAlarmsWithCommandLine | Alarms | **Mutating** | `POST /api/alarms/import-with-command-line?confirm=true` | not yet verified | requires sign-off |
| G4TAddExtendedAlarms | Alarms | **Mutating** | `POST /api/alarms/import-extended?confirm=true` | not yet verified | requires sign-off |
| G4TSetAlarmActivityCategory | Alarms | **Mutating** | `PUT /api/alarms/categories?confirm=true` | not yet verified | requires sign-off |
| G4TImportCardHolderData | AccessMgmt | **Mutating** | `POST /api/cardholders/import?confirm=true` | not yet verified | requires sign-off — low risk, test early |
| G4TEditAccessCode | AccessMgmt | **Mutating** | `PUT /api/access-codes?confirm=true` | not yet verified | requires sign-off |
| G4TEditFloorGroup | AccessMgmt | **Mutating** | `PUT /api/floor-groups?confirm=true` | not yet verified | requires sign-off |
| G4TEditReaderGroup | AccessMgmt | **Mutating** | `PUT /api/reader-groups?confirm=true` | not yet verified | requires sign-off |
| G4TRename | AccessMgmt | **Mutating** | `PUT /api/devices/{id}/rename?confirm=true` | not yet verified | requires sign-off |
| G4TSetCardHoldersAntipassbackZone | AccessMgmt | **Mutating** | `PUT /api/cardholders/{id}/antipassback-zone?confirm=true` | not yet verified | requires sign-off |
| G4TSetCardHoldersAntipassbackToNeutral | AccessMgmt | **Mutating** | `POST /api/cardholders/{id}/antipassback-zone/reset?confirm=true` | not yet verified | requires sign-off |
| G4TSendDeviceCommand | DeviceCommand | **Mutating — highest risk** | `POST /api/devices/commands?confirm=true` | not yet verified | physically controls devices; test last, against a device the user controls and can observe |
| G4TSendPCDoorControlAccessCommand | DeviceCommand | **Mutating — highest risk** | `POST /api/doors/access-command?confirm=true` | not yet verified | physically unlocks doors; test last, against a door the user controls and can observe |

## Notes

- "Bundled in `GET /api/system/info`" methods were verified together as one endpoint call on 2026-07-22, except the two added later in the session (`G4TGetAlarmActivityCategory`, and the separately-endpointed `G4TGetDeviceAlarms`), which haven't been exercised live yet.
- Several read-only methods have a facade method in `Amag.Symmetry.Client` but no REST endpoint yet (`GetPersonalDataTitles`, `GetCommands`, `GetCurrentAntiPassbackZone`, `GetImportRecordRequests`, `GetImportCardHolderDataStatus`, `VerifyLicense`, `GetLastReaderUsedForCardHolder`, `GetLastReadersUsedForCardHolder`, `GetOutstandingAlarmsDocument`) — add endpoints for these as needed, they're all safe to call anytime once wired up.
- All 11 mutating REST endpoints exist and were confirmed (2026-07-22) to return `428 Precondition Required` without `?confirm=true` — the safety gate itself is verified. **No mutating SOAP method has actually been exercised against the live server** — every "not yet verified" row above needs the user's explicit go-ahead first, one method at a time.
- Update this table's "Last verified" / "Result" columns whenever a method is actually exercised against the live server — don't guess or backfill without an actual test run.
