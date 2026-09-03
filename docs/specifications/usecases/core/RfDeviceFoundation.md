# RF Device Foundation

## Business Goal

Give warehouse operations a single, reusable place to register RF handheld devices, let workers log into
them, track which device is online and assigned to whom, and turn a physical scan into a structured,
parsed command - without RF Device ever touching Inventory, Bin, Product, or any other business module's
data directly. Like Barcode Foundation (this session's prior sprint), this is a **Platform capability**
module (`src/Modules/Core/RfDevice`), sibling to Attachment/Reporting/RuleEngine/Barcode - not a Warehouse
Management feature, even though scheduled inside Phase 6's sprint sequence. Ships standalone, ahead of its
consumers, following the same "Foundation first" precedent this platform has now established five times
(Attachment, Inventory Stock Ledger, Bin / Location Management, Warehouse Task, Barcode Foundation).

## Actors

- **Administrator** - registers/retires devices, assigns a device to a User or Warehouse.
- **Warehouse Staff** - logs into an assigned device (starting a Session), scans barcodes during the shift,
  logs out.
- **RF Device (client)** - the physical handheld itself, calling `Login`/`RecordHeartbeat`/`SubmitScan`/
  `Sync`/`Logout` against this module's public API. Queues scans locally while offline and calls `Sync`
  once connectivity resumes (Offline Queue).
- **Barcode Foundation** (this session's prior sprint) - RF Device's **only** cross-module dependency;
  called to parse/validate a raw scanned value.
- **Any future business module** (Inventory, WarehouseManagement, Purchase, Sales) - a future integration
  would subscribe to `RfScanCommandDispatched` to actually execute the business action a scan represents.
  Not built this sprint - see "Integration Points."

## Preconditions

- Barcode Foundation and Warehouse Task (this session's two prior sprints) are both complete. Barcode
  Foundation is a real, load-bearing dependency this time (unlike Warehouse Task, which has zero code
  dependency on Bin/Location Management despite being checked as a prerequisite) - RF Device calls Barcode's
  public `Parse`/`Validate` API to interpret a raw scan.

## Input

- **Device Registration**: `DeviceCode` (unique per Company), `DeviceType` (`Handheld`/`VehicleMount`/
  `Wearable`/`Tablet`), `SerialNumber` (optional), `Remark`.
- **Device Assignment**: a `UserId` and/or `WarehouseId` to assign a Device to (both plain, unvalidated
  Guids - see Business Rule 8).
- **Device Login**: `DeviceId`, `UserId`.
- **Scan Command / Sync**: `DeviceId`, `SessionId`, a client-generated `ClientScanId` (for offline-safe
  idempotency), `RawValue`, `Symbology`, optional `TargetEntityType` (the same string discriminator
  convention Attachment/Barcode already established).

## Business Rules

1. **`RfDevice` is a Company-owned aggregate** (`Domain/Devices/`) - `DeviceCode` (unique per Company,
   immutable), `DeviceType` (immutable), `Status` (`Registered`/`Active`/`Inactive`/`Retired`, explicit-
   command transitions only), `SerialNumber`/`Remark` (mutable), `AssignedToUserId`/`AssignedToWarehouseId`
   (both nullable, independently settable/clearable). **No Delete** - a retired device is a terminal Status,
   not removed, mirroring Warehouse Task's own "no Delete when not requested" decision (unlike Bin, which
   is disposable reference data).
2. **`RfDeviceSession` is a Company-owned aggregate** (`Domain/Sessions/`) - `DeviceId`, `UserId`, `Status`
   (`Active`/`Ended`), `StartedAt`, `EndedAt` (nullable), `LastHeartbeatAt`. **Login always ends any prior
   Active session for the same Device first** (Application-layer orchestration, `LoginDeviceCommandHandler`)
   - a Device can have at most one Active Session at a time; the previous session's own `Status` becomes
   `Ended` with an `EndedAt` of "superseded by new login," never left dangling.
3. **Online Status is computed, not stored** (mirrors Bin's own `IsAvailable` precedent) -
   `GetDeviceOnlineStatusQuery` reports `IsOnline = true` iff the Device has an Active Session **and** its
   `LastHeartbeatAt` is within a 2-minute threshold of now. No background sweep marks a stale session
   `Ended` automatically this sprint - the Session's own `Status` field only changes via explicit `Login`/
   `Logout`; `IsOnline` going `false` from a missed heartbeat is a read-time computation only, not a stored
   state transition (an honest interim scope, same category of decision as Bin's own deferred quantity-
   aware Availability).
4. **`RfScanCommand` is a Company-owned aggregate** (`Domain/ScanCommands/`) - `DeviceId`, `SessionId`,
   `ClientScanId` (Guid, client-generated, unique per Device - the offline-safe idempotency key), `RawValue`,
   `Symbology` (this module's own `RfScanSymbology` enum - `Ean13`/`Code128`/`QrCode`/`Gs1`, a local copy of
   Barcode's own enum shape, per the no-shared-library convention), `TargetEntityType` (nullable string
   discriminator), `Status` (`Received`/`Parsed`/`Dispatched`/`Failed`), owned `ParsedFields` collection
   (Key/Value pairs, populated from Barcode's own Parse result), `FailureReason` (nullable).
5. **Submitting a scan is idempotent by `(DeviceId, ClientScanId)`** (`SubmitScanCommandHandler`) - if a
   `ClientScanId` the Device has already submitted is resubmitted (the exact scenario an Offline Queue flush
   must tolerate: a `Sync` call that partially succeeded and is retried), the existing `RfScanCommand` is
   returned unchanged, never reprocessed or duplicated.
6. **Scan submission calls Barcode Foundation's `Parse` (and, implicitly, its own `Validate` logic) exactly
   once per new scan** - `IBarcodeService.ParseAsync` (a new RF-local HTTP port, mirroring the exact
   established convention every prior cross-module port in this platform already follows). A successful
   parse transitions the `RfScanCommand` to `Parsed` and copies Barcode's returned fields onto `ParsedFields`;
   a parse failure (network error or `IsValid == false`) transitions it to `Failed` with `FailureReason` set,
   **never throws past the command boundary** - a malformed scan is a normal, expected outcome for a
   warehouse worker's mis-scan, not a server error.
7. **"RF only dispatches commands"**: after a successful Parse, `RfScanCommand` transitions to `Dispatched`
   and raises `RfScanCommandDispatched` - a domain event only. This sprint has **no consumer** for that
   event and makes **no HTTP call into any other module** to execute whatever business action the scan
   represents (e.g. actually recording a Bin put-away, or completing a Warehouse Task) - "dispatch" here
   means "make available for a future subscriber," not "execute." This is the direct, structural
   satisfaction of "RF never updates Inventory directly. RF only dispatches commands."
8. **RF never validates `UserId`/`WarehouseId`/`TargetEntityType` against any other module** - exactly
   mirroring Warehouse Task's own unvalidated `AssignedToUserId` treatment and Barcode's own unvalidated
   `EntityType` treatment. Adding a second cross-module port (e.g. an `IUserValidationService`) beyond the
   one Barcode dependency this sprint explicitly requires would be scope creep past "RF owns no business
   data."
9. **No Workflow-module approval routing** - Device/Session/Scan management are all direct, permission-
   gated actions, mirroring every prior Foundation sprint's own "no Workflow" decision (nothing here needs
   human multi-party sign-off).
10. **Offline Queue / Sync**: `SyncScanCommandsCommand` accepts a batch of scan payloads (each carrying its
    own `ClientScanId`) and processes each through the identical single-scan logic (Business Rules 5-7),
    returning one result per input item - a partial-failure-tolerant batch, never an all-or-nothing
    transaction (one malformed scan in a batch of 50 does not roll back the other 49 - a warehouse worker's
    offline shift should not be lost to one bad scan).

## Constraints

- `RfDevice.DeviceCode` is unique per Company, immutable after Create.
- `RfDeviceSession.DeviceId`/`UserId` are immutable after Create (Login).
- `RfScanCommand.ClientScanId` is unique per `(CompanyId, DeviceId)` - enforced by Business Rule 5's
  idempotency check, not a hard database unique constraint (a client retry must succeed silently, not throw
  a duplicate-key error).
- This sprint introduces **exactly one** new cross-module port (`IBarcodeService` → Barcode Foundation's
  public API) - no other module reference exists anywhere in this project.

## Dependencies

- Barcode Foundation (`IBarcodeService` → `POST /api/v1/barcode/parse`, `POST /api/v1/barcode/validate`) -
  the one explicit integration this sprint requires.
- Audit (`IAuditableCommand` on every command).
- Permission module (new `RfDevice.*` permissions).
- Explicitly **not** a dependency: Inventory, Purchase, Sales, WarehouseManagement, Product, MasterData
  Warehouse, Identity - RF Device makes zero calls into any of them (Business Rule 7 and 8).

## Workflow

`RfDevice` Status:

```
(Register) --> Registered --Activate--> Active --Deactivate--> Inactive --Activate--> Active
Active/Inactive --Retire--> Retired (terminal)
```

`RfDeviceSession` Status:

```
(Login) --> Active --Logout--> Ended
Active --(new Login for same Device)--> Ended (superseded)
```

`RfScanCommand` Status:

```
(Submit) --> Received --(Barcode Parse succeeds)--> Parsed --> Dispatched
Received --(Barcode Parse fails)--> Failed
```

## Permission Matrix

| Permission | Effect |
|---|---|
| `RfDevice.Device.Register` | Register a Device |
| `RfDevice.Device.Read` | Read/search Devices |
| `RfDevice.Device.Update` | Update SerialNumber/Remark |
| `RfDevice.Device.ChangeStatus` | Activate/Deactivate/Retire |
| `RfDevice.Device.Assign` | Assign a Device to a User/Warehouse |
| `RfDevice.Device.Unassign` | Clear a Device's assignment |
| `RfDevice.Session.Login` | Log a Device into a Session |
| `RfDevice.Session.Logout` | End a Session |
| `RfDevice.Session.Heartbeat` | Record a heartbeat |
| `RfDevice.Session.Read` | Read Sessions / Online Status |
| `RfDevice.Scan.Submit` | Submit a single Scan Command |
| `RfDevice.Scan.Sync` | Submit a batch (Offline Queue flush) |
| `RfDevice.Scan.Read` | Read Scan Commands |

## Required Data

RfDevice: `Id`, `TenantId`, `CompanyId`, `DeviceCode`, `DeviceType`, `Status`, `SerialNumber` (nullable),
`AssignedToUserId` (nullable), `AssignedToWarehouseId` (nullable), `Remark` (nullable), `CreatedAt`/`By`,
`UpdatedAt`/`By`, `RowVersion`.

RfDeviceSession: `Id`, `TenantId`, `CompanyId`, `DeviceId`, `UserId`, `Status`, `StartedAt`, `EndedAt`
(nullable), `LastHeartbeatAt`, `CreatedAt`/`By`, `UpdatedAt`/`By`, `RowVersion`.

RfScanCommand: `Id`, `TenantId`, `CompanyId`, `DeviceId`, `SessionId`, `ClientScanId`, `RawValue`,
`Symbology`, `TargetEntityType` (nullable), `Status`, `FailureReason` (nullable), `CreatedAt`/`By`,
`UpdatedAt`/`By`, `RowVersion`. Owned `ParsedFields`: `Key`, `Value`.

## API Candidates

- `POST /api/v1/rf-devices` / `GET /api/v1/rf-devices` / `GET /api/v1/rf-devices/{id}`
- `PUT /api/v1/rf-devices/{id}`
- `POST /api/v1/rf-devices/{id}/activate|deactivate|retire`
- `POST /api/v1/rf-devices/{id}/assign` / `POST /api/v1/rf-devices/{id}/unassign`
- `POST /api/v1/rf-devices/sessions/login` / `POST /api/v1/rf-devices/sessions/{id}/logout`
- `POST /api/v1/rf-devices/sessions/{id}/heartbeat`
- `GET /api/v1/rf-devices/{id}/online-status`
- `POST /api/v1/rf-devices/scans` / `GET /api/v1/rf-devices/scans` / `GET /api/v1/rf-devices/scans/{id}`
- `POST /api/v1/rf-devices/scans/sync`

## Database Candidates

`rf_device.RfDevice`, `rf_device.RfDeviceSession`, `rf_device.RfScanCommand`, `rf_device.RfScanCommandField`
(owned table, FK to header) - new schema, no cross-module FK anywhere.

## Acceptance Criteria

- Given a Registered device, when Activated then Assigned to a User, then `Status == Active` and
  `AssignedToUserId` is set.
- Given a Device with an existing Active Session, when Login is called again for the same Device, then the
  prior Session transitions to `Ended` and exactly one new Active Session exists.
- Given an Active Session whose `LastHeartbeatAt` is 5 minutes old, when `GetDeviceOnlineStatusQuery` runs,
  then `IsOnline` is `false`; given a heartbeat recorded 10 seconds ago, `IsOnline` is `true`.
- Given a raw EAN13 value, when `SubmitScanCommand` is called, then Barcode's `Parse` is invoked once, the
  `RfScanCommand` transitions to `Dispatched`, and `ParsedFields["Value"]` matches the scanned value.
- Given a `ClientScanId` already submitted for a Device, when submitted again, then the original
  `RfScanCommand` is returned and Barcode's `Parse` is **not** invoked a second time.
- Given a batch of 3 scans via `Sync` where the 2nd is malformed, then scans 1 and 3 both reach `Dispatched`
  and scan 2 alone reaches `Failed` - no rollback of the other two.
- Given a Device/Session/ScanCommand belonging to another Company, when read by a caller in a different
  Company, then `EntityNotFoundException` is thrown (CompanyGuard, applied from this feature's first line
  of code).

## Edge Cases

- Heartbeat recorded for an already-`Ended` session: rejected (`RF_DEVICE_SESSION_NOT_ACTIVE`) - a client
  bug (heartbeating after logout), not silently accepted.
- `SubmitScanCommand` for a `SessionId` that is not `Active`: rejected (`RF_DEVICE_SESSION_NOT_ACTIVE`) - a
  scan must happen inside a live session.
- Barcode Foundation unreachable (network failure) during Parse: the `RfScanCommand` transitions to
  `Failed` with a generic `FailureReason`, never left `Received` indefinitely and never throws an unhandled
  exception back to the device client - the device can safely retry later using the same `ClientScanId`
  once back online, without duplicating billing/side effects.

## Unit Test

- `RfDeviceTests`: Create guards, Status transitions, Assign/Unassign.
- `RfDeviceSessionTests`: Login/Logout/Heartbeat guards, `IsOnline` computation at the domain level.
- `RfScanCommandTests`: Create guards, Parse/Fail/Dispatch transitions.

## Integration Test

- `RfDeviceRepositoryTests` / `RfDeviceSessionRepositoryTests` / `RfScanCommandRepositoryTests`: round-trip,
  soft-delete-equivalent query filters where applicable.
- `RfDevicePermissionTests`: reflection-based policy assertions for all 13 permissions.
- `RfDeviceCompanyGuardTests`: cross-company isolation across all three aggregates.
- `RfDeviceSessionPipelineEndToEndTests`: Login supersedes a prior Active session; Heartbeat/online-status
  computation; Logout.
- `ScanCommandPipelineEndToEndTests`: Submit (mocked `IBarcodeService`) success/failure paths; idempotent
  resubmission by `ClientScanId`; `Sync` batch partial-failure tolerance.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New **Core/Platform** module `src/Modules/Core/RfDevice/` (`ERP.Modules.RfDevice.Domain/Application/
Infrastructure/Api`), schema `rf_device` - sibling to Attachment/Reporting/RuleEngine/Barcode.

## Aggregate shape

| RfDevice (`CompanyOwnedAggregateRoot<Guid>`, `rf_device` schema) | |
|---|---|
| DeviceCode | string, unique per Company, immutable |
| DeviceType | `RfDeviceType`: Handheld=0, VehicleMount=1, Wearable=2, Tablet=3 - immutable |
| Status | `RfDeviceStatus`: Registered=0, Active=1, Inactive=2, Retired=3 |
| SerialNumber / Remark | string? / string? |
| AssignedToUserId / AssignedToWarehouseId | Guid? / Guid? |

| RfDeviceSession (`CompanyOwnedAggregateRoot<Guid>`, `rf_device` schema) | |
|---|---|
| DeviceId / UserId | Guid / Guid - immutable |
| Status | `RfDeviceSessionStatus`: Active=0, Ended=1 |
| StartedAt / EndedAt | DateTimeOffset / DateTimeOffset? |
| LastHeartbeatAt | DateTimeOffset |

| RfScanCommand (`CompanyOwnedAggregateRoot<Guid>`, `rf_device` schema) | |
|---|---|
| DeviceId / SessionId / ClientScanId | Guid / Guid / Guid |
| RawValue / Symbology | string / `RfScanSymbology`: Ean13=0, Code128=1, QrCode=2, Gs1=3 |
| TargetEntityType | string? |
| Status | `RfScanCommandStatus`: Received=0, Parsed=1, Dispatched=2, Failed=3 |
| FailureReason | string? |
| ParsedFields | owned `RfScanCommandField` collection (Key/Value) |

## CQRS shape

Commands: `RegisterDeviceCommand`, `UpdateDeviceCommand`, `ActivateDeviceCommand`,
`DeactivateDeviceCommand`, `RetireDeviceCommand`, `AssignDeviceCommand`, `UnassignDeviceCommand`,
`LoginDeviceCommand`, `LogoutDeviceCommand`, `RecordHeartbeatCommand`, `SubmitScanCommand`,
`SyncScanCommandsCommand`. Queries: `GetDeviceByIdQuery`, `SearchDevicesQuery`,
`GetDeviceOnlineStatusQuery`, `SearchDeviceSessionsQuery`, `GetScanCommandByIdQuery`,
`SearchScanCommandsQuery`.

## Cross-module port

`IBarcodeService` (`Application/Common/Ports/`) - module-local copy, HTTP-backed
(`HttpBarcodeService` in Infrastructure) calling Barcode Foundation's own public
`POST /api/v1/barcode/parse` / `POST /api/v1/barcode/validate`. The **only** cross-module reference in this
entire module.

## Module boundary confirmation

`module-boundary-standard.md`'s Core Modules list gains "RF Device," with a paragraph documenting its one
permitted dependency on Barcode Foundation (via HTTP only, never a project reference) and its explicit zero
dependency on every business module.

## Integration Points (future sprints, not built now)

- A future Inventory/WarehouseManagement/Purchase/Sales sprint could subscribe to `RfScanCommandDispatched`
  (via the Event Bus, `ERP.BuildingBlocks.Messaging`, already built in Phase 3.4 but not yet used for
  cross-module domain events) to actually execute whatever business action a scan represents (e.g. complete
  a Warehouse Task, post an Inventory transaction) - not built this sprint.
- A background sweep to auto-`Ended` a Session whose heartbeat has gone stale beyond some larger threshold -
  deferred; `IsOnline` remains a read-time computation only.
