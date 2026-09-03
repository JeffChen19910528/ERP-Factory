# RF Device Module

A **Platform capability** module (`src/Modules/Core/RfDevice`), sibling to Attachment/Reporting/RuleEngine/
Barcode - not a Warehouse Management feature, even though scheduled inside Phase 6's sprint sequence. Ships
standalone, following the same "Foundation first" precedent this session's prior sprints established
(Bin / Location Management, Warehouse Task, Barcode Foundation). See
`docs/specifications/usecases/core/RfDeviceFoundation.md` for the full Business Analysis.

## Why this is a Core module, and its one real dependency

"RF Device is a Platform capability. Business modules consume RF services. RF owns no business data." -
this sprint's own explicit architecture rules. Unlike Barcode Foundation (which has **zero** cross-module
dependencies), RF Device has exactly **one**: it calls Barcode Foundation's public `Parse` API (via HTTP
only, never a project reference) to interpret a raw scan. This is the sprint's only permitted integration -
confirmed structurally (see "Module boundary confirmation" below).

## Aggregates

**`RfDevice`** (Company-owned) - `DeviceCode` (unique per Company, immutable), `DeviceType` (`Handheld`/
`VehicleMount`/`Wearable`/`Tablet`, immutable), `Status` (`Registered`/`Active`/`Inactive`/`Retired` -
**no Delete**, Retired is terminal, mirroring Warehouse Task's own decision), `SerialNumber`/`Remark`
(mutable), `AssignedToUserId`/`AssignedToWarehouseId` (both nullable, independently settable/clearable,
**both plain unvalidated Guids** - RF never validates them against Identity/MasterData Warehouse).

**`RfDeviceSession`** (Company-owned) - one login session of a User on a Device. `Login` always ends any
prior Active session for the same Device first (a Device has at most one Active Session). **Online Status
is computed, not stored** - `IsOnline` requires an Active Session whose `LastHeartbeatAt` is within a
2-minute threshold of now, mirroring Bin's own `IsAvailable` precedent exactly.

**`RfScanCommand`** (Company-owned) - a single scanned value, tracked `Received → Parsed/Failed → Dispatched`.
Idempotent by `(DeviceId, ClientScanId)` - the client-generated key that makes an Offline Queue flush safe to
retry. Owns only its own scan-execution record; `ParsedFields` are copied from Barcode's Parse result, never
validated against or written back to any other module.

## "RF only dispatches commands" - the one architecture decision worth calling out

A successful Parse transitions `RfScanCommand` straight to `Dispatched` and raises `RfScanCommandDispatched`
- **a domain event only**. This sprint has no consumer for it and makes no HTTP call into any other module
to actually execute whatever business action the scan represents (e.g. completing a Warehouse Task, posting
an Inventory transaction). "Dispatch" here means "make available for a future subscriber," not "execute" -
the direct, structural satisfaction of "RF never updates Inventory directly. RF only dispatches commands."

A parse failure (network error reaching Barcode, or a structurally invalid scan) transitions the command to
`Failed` with a reason - it **never throws past the command boundary**. A mis-scan is a normal, expected
outcome for a warehouse worker, not a server error.

## Offline Queue / Sync

`SyncScanCommandsCommand` accepts a batch of scans (each with its own `ClientScanId`) and processes each
through the identical single-scan logic `SubmitScanCommand` uses - a **partial-failure-tolerant** batch,
never all-or-nothing. One malformed scan in a batch of 50 does not roll back the other 49.

## Permissions

`RfDevice.Device.Register/Read/Update/ChangeStatus/Assign/Unassign`, `RfDevice.Session.Login/Logout/
Heartbeat/Read`, `RfDevice.Scan.Submit/Read/Sync` - 13 total, all owning-module-named.

## API

`POST/GET/PUT /api/v1/rf-devices[/{id}]`, `.../activate|deactivate|retire|assign|unassign`,
`GET /{id}/online-status`; `POST /api/v1/rf-devices/sessions/login`, `POST /{id}/logout|heartbeat`,
`GET /api/v1/rf-devices/sessions`; `POST/GET /api/v1/rf-devices/scans[/{id}]`, `POST /scans/sync`.

## Frontend (device management only, per this sprint's explicit scope)

`frontend/src/modules/core/rf-device/devices/` - a single `RfDeviceListView.vue` (Register dialog, inline
Activate/Deactivate/Retire/Assign/Unassign actions), mounted at `/core/rf-device/devices`. Session/Login and
Scan Command intake are the RF handheld client's own integration surface (a physical device or its
companion app calling the API directly), not managed from an admin screen this sprint.

## Tests

23 unit tests (`RfDeviceTests`, `RfDeviceSessionTests` - including `IsOnline` computation at the domain
level, `RfScanCommandTests`) + 38 integration tests (`RfDeviceRepositoryTests`,
`RfDeviceSessionRepositoryTests`, `RfScanCommandRepositoryTests`, `RfDevicePermissionTests` - all 13
permissions across all 3 controllers, `RfDeviceCompanyGuardTests`, `RfDeviceSessionPipelineEndToEndTests` -
Login superseding a prior Active session, Heartbeat/online-status, Logout, `ScanCommandPipelineEndToEndTests`
- Submit success/failure (mocked `IBarcodeService`), idempotent resubmission by `ClientScanId`, `Sync` batch
partial-failure tolerance).

## Module boundary confirmation

Confirmed via direct grep: zero references to Inventory/Purchase/Sales/WarehouseManagement/Product/
MasterData/Identity anywhere in this module's source. The only cross-module port, `IBarcodeService`, is
called via `HttpClient` against Barcode's public REST API - no project reference to Barcode's Domain/
Application/Infrastructure exists anywhere in this module's `.csproj` files.

## Integration Points (future sprints, not built now)

A future Inventory/WarehouseManagement/Purchase/Sales sprint could subscribe to `RfScanCommandDispatched`
(via the Event Bus, `ERP.BuildingBlocks.Messaging`, already built in Phase 3.4 but not yet used for
cross-module domain events) to actually execute the business action a scan represents. A background sweep
to auto-`Ended` a Session whose heartbeat has gone stale beyond some larger threshold is also deferred -
`IsOnline` remains a read-time computation only.
