# Live verification checklist

One row per SOAP method exposed by `smsXMLWebService` (45 total, confirmed directly from the generated client — the WSDL summary tool quoted "47" earlier in the project's history, but a direct count of `OperationContractAttribute` entries in the generated code is authoritative and gives 45).

**Read-only methods are safe to call anytime** against the live production server. **Mutating methods require the user's explicit sign-off before each first live exercise** — lowest physical-risk first (alarm clear, cardholder import), highest-risk last (device/door commands, which physically unlock doors). Never mark a mutating method "verified" without the user having explicitly authorized that specific live call.

| Method | Category | Type | REST endpoint | Last verified | Result |
|---|---|---|---|---|---|
| G4TLogin | Auth | Read-only | `GET /api/health/auth` | 2026-07-22 | Success — login true |
| G4TGetDevices | Devices | Read-only | `GET /api/devices` | 2026-07-22 | Success — 668 real reader devices returned |
| G4TGetDeviceStatus | Devices | Read-only | `GET /api/devices/{id}/status` | 2026-07-22 | Success |
| G4TGetDoorStatus | Devices | Read-only | `GET /api/doors/{id}/status` | 2026-07-23 | Reaches server correctly; this Symmetry install returns a fault: "Show Door Status On Graphics preference must be set to use this function" — a server-side admin setting, not a client bug |
| G4TGetDeviceAlarms | Devices/SystemInfo | Read-only | `GET /api/devices/{id}/alarm-definitions` | 2026-07-23 | Success — real alarm-definition list returned |
| G4TGetCardHolderInformation | CardHolder | Read-only | `POST /api/cardholders/search` | 2026-07-23 | Success — search by last name ("Smith") returns real cardholders. Bug found+fixed this session: leaving ActiveDateTime/InactiveDateTime at .NET's default(DateTime) sent `0001-01-01`, which SQL Server can't represent, causing a SOAP fault (and silently zeroing "no filter" results); API now defaults these to a safe wide range when unset |
| G4TGetCardHolderInformationDocument | CardHolder | Read-only | `POST /api/cardholders/search/document` | 2026-07-23 | Success |
| G4TGetOutstandingAlarms | Alarms | Read-only | `GET /api/alarms/outstanding` | 2026-07-22 | Success — large real alarm dataset returned (7,160 alarms observed) |
| G4TGetOutstandingAlarmsDocument | Alarms | Read-only | `POST /api/alarms/outstanding/document` | 2026-07-23 | Success |
| G4TGetActivity | Alarms/Activity | Read-only | `POST /api/activity/search` | 2026-07-23 | Success |
| G4TGetActivityDocument | Alarms/Activity | Read-only | `POST /api/activity/search/document` | 2026-07-23 | Success |
| G4TGetLastReaderUsedForCardHolder | Alarms/Activity | Read-only | `GET /api/cardholders/{id}/last-reader` | 2026-07-23 | Success |
| G4TGetLastReadersUsedForCardHolder | Alarms/Activity | Read-only | `GET /api/cardholders/{id}/last-readers` | 2026-07-23 | Success |
| G4TGetLastCardTransactionsForAReader | Alarms/Activity | Read-only | `GET /api/readers/{id}/transactions/last` | 2026-07-22 | Success |
| G4TGetLastCardTransactionsForAReaderGroup | Alarms/Activity | Read-only | `GET /api/reader-groups/{id}/transactions/last` | 2026-07-23 | Success |
| G4TGetSystemParameters | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetVersionInformation | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetCompanies | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetAccessGroups | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetTimeCodes | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetBadgeFormats | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetDeviceTypes | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetAdminTypes | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetCommandTypes | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-22 | Success |
| G4TGetAlarmActivityCategory | SystemInfo | Read-only | bundled in `GET /api/system/info` | 2026-07-23 | Success |
| G4TGetPersonalDataTitles | SystemInfo | Read-only | `GET /api/system/info/personal-data-titles` | 2026-07-23 | Success |
| G4TGetCommands | SystemInfo | Read-only | `GET /api/devices/{id}/commands` | 2026-07-23 | Success — real per-device command list returned |
| G4TGetCurrentAntiPassbackZone | SystemInfo | Read-only | `GET /api/cardholders/{id}/antipassback-zone/current` | 2026-07-23 | Success |
| G4TGetImportRecordRequests | SystemInfo | Read-only | `GET /api/imports/record-requests` | 2026-07-23 | Success |
| G4TGetImportCardHolderDataStatus | SystemInfo | Read-only | `GET /api/imports/cardholder-status` | 2026-07-23 | Endpoint reaches the server correctly; faulted on a test batch reference because Symmetry expects a real GUID ("Conversion failed... to uniqueidentifier"). Needs a real batch reference from an actual cardholder import (Phase 3, not yet done) for a full success-path test |
| G4TVerifyLicense | SystemInfo | Read-only | `POST /api/system/license/verify` | 2026-07-23 | Endpoint reaches the server correctly; faulted on an empty test license string ("Array cannot be null"). Needs a real license string for a full success-path test |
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

## All read-only methods now have REST endpoints and are live-verified

As of 2026-07-23, every one of the 31 read-only SOAP methods has a REST endpoint and has been exercised against the live server at least once (two of them — `GetImportCardHolderDataStatus` and `VerifyLicense` — correctly reach the server but need real input data, not test placeholders, for a full success-path confirmation). Only the 14 mutating methods remain unverified, gated on per-method user sign-off.

## Notes

- `GetDoorStatus`'s server-side precondition ("Show Door Status On Graphics" must be enabled in Symmetry) is a Symmetry admin setting unrelated to this codebase — the Web UI's Devices page surfaces the fault message as-is when a door's status is requested.
- Update this table's "Last verified" / "Result" columns whenever a method is actually exercised against the live server — don't guess or backfill without an actual test run.
