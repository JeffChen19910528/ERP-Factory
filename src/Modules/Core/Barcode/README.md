# Barcode Module

A **Platform capability** module (`src/Modules/Core/Barcode`), sibling to Attachment/Reporting/RuleEngine -
not a Warehouse Management feature, even though it was scheduled inside Phase 6's sprint sequence. Ships
standalone, ahead of its consumers, following the exact "Foundation first" precedent Attachment Foundation
(Phase 3.5), Inventory Stock Ledger Foundation (Phase 4.5), Bin / Location Management, and Warehouse Task
have each already established. See `docs/specifications/usecases/core/BarcodeFoundation.md` for the full
Business Analysis.

## Why this is a Core module, not a WarehouseManagement feature

The architecture instructions for this sprint say it plainly: "Barcode is a Platform capability. Business
modules consume Barcode services. Barcode never owns business data." Product, Warehouse, Bin, Lot, Batch,
Serial, Shipment, and Goods Receipt are all listed as consumers - if Barcode lived inside
WarehouseManagement, every one of those other modules would need a dependency on WarehouseManagement just to
print a label, which is exactly the kind of cross-module coupling `module-boundary-standard.md` forbids.

## Aggregates

**`BarcodeTemplate`** (Company-owned) - `Name`, `Symbology` (`Ean13`/`Code128`/`QrCode`/`Gs1`, immutable),
`FormatPattern` (a `{FieldName}` placeholder string - required for the three non-GS1 symbologies, ignored
for GS1), `Status` (`Active`/`Inactive`), `Remark`. Owned `Gs1ElementDefinition` collection (only meaningful
when `Symbology == Gs1`): each entry pins one Application Identifier (from a deliberately small, ERP-relevant
7-entry subset of the real GS1 AI table - `01` GTIN, `10` Batch/Lot, `21` Serial Number, `17` Expiration
Date, `11` Production Date, `30` Variable Count, `37` Count of Items) to a caller-facing `FieldName` and
output `Order`.

**`BarcodeDefinition`** (Company-owned) - maps a business `EntityType` (plain string, e.g.
`"MasterData.Product"` - the same discriminator convention Attachment Foundation established) to the
`BarcodeTemplate` it uses by Default. Only one Default per `(CompanyId, EntityType)`; setting a new Default
never implicitly clears another - the caller must `ClearDefault` first.

## Generate / Parse / Validate are stateless - nothing is persisted

This is the module's own most important architectural decision: barcode generation and parsing/validation
compute a result from caller-supplied inputs and configuration (`BarcodeTemplate`/`BarcodeDefinition`); **no
`GeneratedBarcode`/`ScannedBarcode` record is ever written to this module's database.** A generated/scanned
barcode value belongs to whichever business entity it represents - that business module (once it integrates,
in a future sprint) is the correct owner of any history of it, not Barcode. Modeled as MediatR **Queries**,
never Commands, since nothing mutates. `Parse`/`Validate` don't even need a database lookup - GS1 parsing
uses only the static `Gs1ApplicationIdentifierCatalog` (a published standard, not this platform's own data),
and EAN13/Code128/QR need only their own symbology-native structural rules. Only `Generate` touches the
database, to resolve which `BarcodeTemplate` to compose from.

## Symbologies (`Domain/Symbologies/`, pure, I/O-free)

- **EAN13** (`Ean13Codec`) - standard Mod-10 check digit computation (12-digit payload → 13-digit value) and
  validation.
- **GS1** (`Gs1Codec`) - composes/parses a real GS1 element string against the 7-entry AI catalog, correctly
  placing the ASCII Group Separator (0x1D) after a variable-length field only when another element follows
  it in the same string (never after a fixed-length field, never after the last element).
- **Code128** / **QR Code** - pass-through value formatting/validation only; neither has a platform-defined
  internal structure to decompose (Code128 is general-purpose linear encoding, QR's payload is entirely
  caller-defined).

**Not built this sprint**: rendering an actual graphical barcode image (PNG/SVG) for label printing - this
sprint operates on the barcode's data value only, a deliberately separate concern from rasterizing pixels.

## Permissions

`Barcode.Template.Create/Read/Update/ChangeStatus/Delete`, `Barcode.Definition.Create/Read/Update/Delete`,
`Barcode.Generate`, `Barcode.Parse`, `Barcode.Validate` - all owning-module-named.

## API

`POST/GET/PUT/DELETE /api/v1/barcode/templates[/{id}]`, `.../activate|deactivate`;
`POST/GET/DELETE /api/v1/barcode/definitions[/{id}]`, `.../set-default|clear-default`;
`POST /api/v1/barcode/generate|parse|validate`.

## Frontend

`frontend/src/modules/core/barcode/` - `templates/` (list + create dialog, including dynamic GS1 element
rows), `definitions/` (list + create dialog), `operations/` (a Generate/Parse/Validate playground - the
same public API a future business-module integration would call). Mounted at `/core/barcode/templates`,
`/core/barcode/definitions`, `/core/barcode/operations`.

## Tests

28 unit tests (`BarcodeTemplateTests`, `BarcodeDefinitionTests`, `Ean13CodecTests` - including two
real-world EAN13 check-digit examples, `Gs1CodecTests` - compose/parse round-trip and separator placement) +
42 integration tests (`BarcodeTemplateRepositoryTests`, `BarcodeDefinitionRepositoryTests`,
`BarcodePermissionTests` - all 12 permissions across all 3 controllers, `BarcodeCompanyGuardTests`,
`BarcodeGenerationPipelineEndToEndTests` - Generate by explicit TemplateId and by EntityType Default lookup
for all four symbologies, Parse/Validate round-trips, `BarcodeEntityTypeIntegrationTests` - a `[Theory]` over
all eight integration EntityType strings this sprint is scoped to, proving Definition-by-EntityType Generate
works for each, before any of those business modules are wired to call Barcode).

## Module boundary confirmation

Zero cross-module ports of any kind - Barcode never references Product/Warehouse/WarehouseManagement/
Inventory/Purchase/Sales in any project reference, HTTP client registration, or otherwise. Confirmed
structurally: no handler in this module injects anything beyond its own repositories/read-stores and
`ICurrentUserContext`.

## Integration Points (future sprints, not built now)

Product/Warehouse/Bin/Lot/Batch/Serial/Shipment/Goods Receipt each calling `POST /api/v1/barcode/generate`
with their own `EntityType` to print a label, and `POST /api/v1/barcode/parse` when a scan comes in from an
RF Device (Phase 6's own still-unstarted feature) - not built this sprint; proven only via
`BarcodeEntityTypeIntegrationTests`. Barcode image rendering for actual label printing, and expanding
`Gs1ApplicationIdentifierCatalog` beyond its current 7-entry subset, are both separately deferred.
