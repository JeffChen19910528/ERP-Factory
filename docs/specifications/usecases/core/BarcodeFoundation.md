# Barcode Foundation

## Business Goal

Give every business module in this platform a single, reusable place to define, generate, parse, and
validate barcodes - instead of each module (Product, Warehouse, Inventory's Lot/Batch/Serial, Sales'
Shipment, Purchase's Goods Receipt) inventing its own ad-hoc barcode logic. This is a **Platform capability**
module (`src/Modules/Core/Barcode`), sibling to Attachment/Reporting/RuleEngine - not a Warehouse Management
feature, even though it is scheduled inside Phase 6's sprint sequence. It follows the same "Foundation
first, ships standalone ahead of its consumers" precedent Attachment Foundation (Phase 3.5), Inventory Stock
Ledger Foundation (Phase 4.5), Bin / Location Management, and Warehouse Task have each already established
in this platform.

## Actors

- **System Administrator** - defines `BarcodeTemplate`s (which symbology, which data layout) and
  `BarcodeDefinition`s (which template a given business EntityType uses by default).
- **Any business module** (Product, Warehouse, Bin, Lot, Batch, Serial, Shipment, Goods Receipt, and any
  future consumer) - calls Barcode's public API to generate a barcode value for one of its own entities, or
  to parse/validate a scanned value. Not built by this sprint (see "Integration Points") - proven only via
  parameterized tests against each `EntityType` string, exactly like Attachment Foundation's own five
  entities were proven "before any of those aggregates exist as real Purchase code."

## Preconditions

- Bin / Location Management and Warehouse Task (this session's two prior Phase 6 sprints) are both complete
  - verified as a prerequisite check, though this sprint has **no code dependency** on either (Barcode never
    references `Bin`/`WarehouseTask`/Inventory/Purchase/Sales in any direction - Business Rule 7).

## Input

- **Template management**: Name, Symbology (`Gs1`/`Code128`/`QrCode`/`Ean13`), `FormatPattern` (a
  placeholder string for non-GS1 symbologies, e.g. `"{ProductCode}"`), and - only when Symbology is `Gs1` -
  an ordered list of GS1 element definitions (Application Identifier, Field Name, fixed/variable length).
- **Definition management**: `EntityType` (plain string, e.g. `"MasterData.Product"`), the `BarcodeTemplate`
  to use, and whether this is the Default definition for that `EntityType`.
- **Generate**: `EntityType`, a caller-supplied field-value dictionary (e.g.
  `{"GTIN": "00012345678905", "BatchNumber": "B100"}`), and an optional explicit `TemplateId` (falls back to
  the `EntityType`'s Default `BarcodeDefinition` if omitted).
- **Parse** / **Validate**: a raw scanned string plus its `Symbology`.

## Business Rules

1. **`BarcodeTemplate` is a Company-owned aggregate** (`Domain/Templates/`) - `Name`, `Symbology` (immutable
   after Create - changing symbology would invalidate the template's own `FormatPattern`/GS1 element shape),
   `FormatPattern` (required for `Code128`/`QrCode`/`Ean13`; ignored for `Gs1`, which is driven entirely by
   its element list instead), `Status` (`Active`/`Inactive`, explicit-command transitions), `Remark`. Owned
   `Gs1ElementDefinition` collection (only meaningful when `Symbology == Gs1`): `ApplicationIdentifier`
   (string, e.g. `"01"`, `"10"`, `"21"`, `"17"`), `FieldName` (the caller-facing key, e.g. `"GTIN"`), `Order`
   (int, output sequence), `IsFixedLength` + `FixedLength` (int?) - GS1 element strings only need an FNC1
   separator after a *variable*-length field, never after a fixed-length one, so this distinction is
   structural, not cosmetic.
2. **GS1 Application Identifier subset**: this sprint implements a deliberately small, ERP-relevant subset
   of the full GS1 AI table (which has 100+ entries in the real standard) - `01` GTIN (fixed, 14),
   `10` Batch/Lot (variable, ≤20), `21` Serial Number (variable, ≤20), `17` Expiration Date (fixed, 6,
   `YYMMDD`), `11` Production Date (fixed, 6, `YYMMDD`), `30` Variable Count (variable, ≤8),
   `37` Count of Items (variable, ≤8) - the seven AIs relevant to this platform's own Product/Lot/Batch/
   Serial/Shipment/Goods Receipt concepts. A `BarcodeTemplate`'s GS1 element list may only reference these
   seven `ApplicationIdentifier` values (`GS1_APPLICATION_IDENTIFIER_UNSUPPORTED` otherwise) - extending the
   table to more AIs is a small, additive change to `Gs1ApplicationIdentifierCatalog`, not a redesign.
3. **`BarcodeDefinition` is a Company-owned aggregate** (`Domain/Definitions/`) - `EntityType` (plain string,
   the same discriminator convention Attachment Foundation established - no code dependency on the
   consuming module), `BarcodeTemplateId` (same-module FK to `BarcodeTemplate`), `IsDefault` (bool). **Only
   one Default `BarcodeDefinition` per `(CompanyId, EntityType)`** (`BARCODE_DEFINITION_DEFAULT_ALREADY_EXISTS`)
   - setting a new Default for an `EntityType` that already has one requires explicitly clearing the old one
   first (`ClearDefault`), never an implicit silent swap.
4. **Barcode Generation and Parsing/Validation are stateless, no-persistence platform services** - they
   compute a value from caller-supplied inputs (Generate) or a caller-supplied raw string (Parse/Validate)
   and configuration (`BarcodeTemplate`/`BarcodeDefinition`); **no `GeneratedBarcode`/`ScannedBarcode`
   record is persisted**. This is the direct consequence of "Barcode never owns business data" - a
   generated/scanned barcode value belongs to whichever business entity it represents (a Product's label, a
   Lot's tag), and that business module is the correct owner of any history of it, not Barcode itself.
   Modeled as **Queries**, not Commands, since nothing is mutated (CQRS: queries never mutate state,
   `docs/architecture.md`).
5. **EAN13 Generation** computes the standard Mod-10 check digit from a caller-supplied 12-digit payload (or
   validates a caller-supplied 13th digit if already present) - `EAN13_PAYLOAD_INVALID_LENGTH` if the
   payload (excluding any pre-supplied check digit) is not exactly 12 digits, `EAN13_PAYLOAD_NOT_NUMERIC` if
   it contains non-digit characters.
6. **GS1 Generation** composes an element string in the template's own `Gs1ElementDefinition` order:
   `(AI)value` for each field present in the caller's field-value dictionary, inserting the ASCII FNC1
   separator (``, rendered as `<GS>` in this module's human-readable output) immediately after any
   *variable*-length value that is not the last element, per the real GS1 General Specifications rule (fixed-length
   fields never need a separator; a variable-length field only needs one if something follows it in the
   same element string). A field the template declares but the caller does not supply is simply omitted
   from the output (never a hard failure) - not every barcode needs every declared field on every scan (e.g.
   Serial Number may be absent for a non-serialized batch).
7. **Barcode never owns business data, and never validates `EntityType`/`EntityId` against any other
   module.** `EntityType` is accepted purely as free-form context (matching a `BarcodeDefinition` lookup, if
   any); Barcode has no `IProductValidationService`/`IWarehouseValidationService`/any cross-module port at
   all, and no dependency in either direction on Inventory/Purchase/Sales/MasterData/WarehouseManagement -
   confirmed structurally, not just by policy, exactly like Warehouse Task's own "never touches Inventory"
   guarantee (no such port is ever injected into any handler).
8. **Barcode value generation/parsing does not include image rendering.** This sprint's Generate/Parse/
   Validate operate on the barcode's **data value** (the string that a symbology encodes), not a rendered
   graphical barcode image (PNG/SVG). Rendering is a distinct, separable concern (encoding data vs.
   rasterizing pixels) with no business requirement asking for it explicitly this sprint - deferred to a
   future sprint if a consumer needs printable labels (see "Integration Points").
9. **No Workflow-module approval routing** - Template/Definition management is direct, permission-gated
   Administrator action, mirroring Bin's own "no Workflow" decision. Generate/Parse/Validate are pure reads,
   not documents with a lifecycle at all.
10. **Soft delete for `BarcodeTemplate`/`BarcodeDefinition`** - a `BarcodeTemplate` cannot be deleted while
    any `BarcodeDefinition` still references it (`BARCODE_TEMPLATE_IN_USE`); a `BarcodeDefinition` has no
    such constraint (nothing references it).

## Constraints

- `BarcodeTemplate.Symbology` is immutable after Create (Business Rule 1).
- `BarcodeDefinition.EntityType` and `BarcodeTemplateId` are immutable after Create - changing either is
  Delete-then-Create, mirroring this platform's general "header identity fields are immutable" convention.
- This sprint introduces **no** new cross-module HTTP port, and no code dependency from Barcode onto any
  other module's Domain/Application/Infrastructure project (Business Rule 7).

## Dependencies

- None outside this module's own Core-tier siblings - Audit (`IAuditableCommand` on every command) and
  Permission (new `Barcode.*` permissions). Explicitly **not** a dependency: Product, Warehouse,
  WarehouseManagement (`Bin`/`WarehouseTask`), Inventory (Lot/Batch/Serial), Sales (Shipment), Purchase
  (Goods Receipt) - see Business Rule 7.

## Workflow

`BarcodeTemplate` has a Status lifecycle only (no approval):

```
(Create) --> Active --Deactivate--> Inactive --Activate--> Active
```

`BarcodeDefinition` has no Status at all - it exists or is soft-deleted.

## Permission Matrix

| Permission | Effect |
|---|---|
| `Barcode.Template.Create` | Create a Barcode Template |
| `Barcode.Template.Read` | Read/search Templates |
| `Barcode.Template.Update` | Update FormatPattern/GS1 elements/Remark |
| `Barcode.Template.ChangeStatus` | Activate/Deactivate |
| `Barcode.Template.Delete` | Soft-delete a Template not referenced by any Definition |
| `Barcode.Definition.Create` | Create a Barcode Definition |
| `Barcode.Definition.Read` | Read/search Definitions |
| `Barcode.Definition.Update` | Set/Clear Default |
| `Barcode.Definition.Delete` | Soft-delete a Definition |
| `Barcode.Generate` | Generate a barcode value |
| `Barcode.Parse` | Parse a scanned barcode value |
| `Barcode.Validate` | Validate a barcode value's structure |

All owning-module-named (`Barcode.*`), mirroring every other Foundation sprint's own naming precedent.

## Required Data

BarcodeTemplate: `Id`, `TenantId`, `CompanyId`, `Name`, `Symbology`, `FormatPattern` (nullable), `Status`,
`Remark` (nullable), `CreatedAt`/`By`, `UpdatedAt`/`By`, `DeletedAt`/`By`, `RowVersion`.

Gs1ElementDefinition (owned): `Id`, `ApplicationIdentifier`, `FieldName`, `Order`, `IsFixedLength`,
`FixedLength` (nullable).

BarcodeDefinition: `Id`, `TenantId`, `CompanyId`, `EntityType`, `BarcodeTemplateId`, `IsDefault`,
`CreatedAt`/`By`, `UpdatedAt`/`By`, `DeletedAt`/`By`, `RowVersion`.

## API Candidates

- `POST /api/v1/barcode/templates`
- `GET /api/v1/barcode/templates`
- `GET /api/v1/barcode/templates/{id}`
- `PUT /api/v1/barcode/templates/{id}`
- `POST /api/v1/barcode/templates/{id}/activate`
- `POST /api/v1/barcode/templates/{id}/deactivate`
- `DELETE /api/v1/barcode/templates/{id}`
- `POST /api/v1/barcode/definitions`
- `GET /api/v1/barcode/definitions`
- `GET /api/v1/barcode/definitions/{id}`
- `PUT /api/v1/barcode/definitions/{id}`
- `DELETE /api/v1/barcode/definitions/{id}`
- `POST /api/v1/barcode/generate`
- `POST /api/v1/barcode/parse`
- `POST /api/v1/barcode/validate`

## Database Candidates

`barcode.BarcodeTemplate`, `barcode.Gs1ElementDefinition` (owned table, FK to header), `barcode.BarcodeDefinition`
- new schema, new module, no cross-module FK anywhere (`EntityType` is a plain string, never a foreign key).

## Acceptance Criteria

- Given an EAN13 Template and a 12-digit payload, when Generate is called, then the returned value is 13
  digits and its last digit is the correct Mod-10 check digit.
- Given a GS1 Template with AIs `01`/`10`/`21` (GTIN fixed, Batch variable, Serial variable) and all three
  supplied, when Generate is called, then the composed element string contains `(01)` immediately followed
  by the 14-digit GTIN with no separator, then `(10)` + Batch + an FNC1 separator (since Serial follows),
  then `(21)` + Serial with no trailing separator (it is the last element).
- Given a raw GS1 string, when Parse is called, then every AI/value pair is extracted correctly, including
  correctly locating a variable-length field's end at the FNC1 separator or end-of-string.
- Given an EAN13 value with a wrong check digit, when Validate is called, then `IsValid` is `false` with a
  specific error.
- Given a second `BarcodeDefinition` created as Default for an `EntityType` that already has one, then
  `BARCODE_DEFINITION_DEFAULT_ALREADY_EXISTS` is thrown.
- Given a `BarcodeTemplate` referenced by an existing `BarcodeDefinition`, when Delete is attempted, then
  `BARCODE_TEMPLATE_IN_USE` is thrown.
- Given each of the eight integration `EntityType` strings this sprint proves (`"MasterData.Product"`,
  `"MasterData.Warehouse"`, `"WarehouseManagement.Bin"`, `"Inventory.Lot"`, `"Inventory.Batch"`,
  `"Inventory.Serial"`, `"Sales.ShipmentRequest"`, `"Purchase.GoodsReceipt"`), when a `BarcodeDefinition` is
  created for it and Generate is called by `EntityType` alone (no explicit `TemplateId`), then the Default
  Template for that `EntityType` is used successfully.

## Edge Cases

- A GS1 field the template declares but the caller does not supply: simply omitted from the output
  (Business Rule 6), not an error.
- An unsupported GS1 Application Identifier in a template: rejected at Template Create/Update time
  (Business Rule 2), never silently accepted then failing later at Generate time.
- Generate called with no explicit `TemplateId` and no Default `BarcodeDefinition` exists for the given
  `EntityType`: `BARCODE_DEFINITION_NOT_FOUND`.
- Parsing a non-GS1, non-EAN13 raw string (Code128/QR): returned as-is in `Fields["Value"]` with `IsValid`
  true if non-empty - these two symbologies have no platform-defined internal structure to decompose
  (Code128 is a general-purpose linear encoding, QR's payload interpretation is caller-defined).

## Unit Test

- `BarcodeTemplateTests`: Create guards (Symbology-specific `FormatPattern`/GS1-element requirements,
  unsupported AI rejection), Status transitions, GS1 element ordering.
- `BarcodeDefinitionTests`: Create/DefaultUniqueness guard, ClearDefault.
- `Ean13GeneratorTests` / `Ean13ValidatorTests`: check-digit computation and validation, including known
  real-world EAN13 examples.
- `Gs1ElementStringComposerTests` / `Gs1ElementStringParserTests`: compose/parse round-trip for fixed and
  variable-length AI combinations, separator placement.

## Integration Test

- `BarcodeTemplateRepositoryTests` / `BarcodeDefinitionRepositoryTests`: round-trip persistence, soft-delete
  filter.
- `BarcodePermissionTests`: reflection-based policy assertions for all 12 permissions.
- `BarcodeCompanyGuardTests`: cross-company isolation.
- `BarcodeGenerationPipelineEndToEndTests`: Template+Definition setup through real repositories, Generate by
  explicit `TemplateId` and by `EntityType` Default lookup, for `Ean13`/`Code128`/`QrCode`/`Gs1`; Parse/
  Validate round-trips.
- `BarcodeEntityTypeIntegrationTests`: `[Theory]` over the eight `EntityType` strings listed in Acceptance
  Criteria, proving Definition-by-EntityType Generate works for each, before any of those business modules
  are wired to call it.

## AI Generation

Not in scope this pass.

---

# Architecture Notes

## Project placement

New **Core/Platform** module `src/Modules/Core/Barcode/` (`ERP.Modules.Barcode.Domain/Application/
Infrastructure/Api`), schema `barcode` - sibling to Attachment/Reporting/RuleEngine, not nested under
WarehouseManagement despite being scheduled in Phase 6's sprint sequence (Business Goal).

## Aggregate shape

| BarcodeTemplate (`CompanyOwnedAggregateRoot<Guid>`, `barcode` schema) | |
|---|---|
| Name | string, required |
| Symbology | `BarcodeSymbology`: Ean13=0, Code128=1, QrCode=2, Gs1=3 - immutable |
| FormatPattern | string? - required for non-Gs1, ignored for Gs1 |
| Status | `BarcodeTemplateStatus`: Active=0, Inactive=1 |
| Remark | string? |
| Gs1Elements | `IReadOnlyCollection<Gs1ElementDefinition>` - owned, only populated when Symbology == Gs1 |

| Gs1ElementDefinition (owned `Entity<Guid>`) | |
|---|---|
| ApplicationIdentifier | string - one of the 7-entry `Gs1ApplicationIdentifierCatalog` |
| FieldName | string |
| Order | int |
| IsFixedLength / FixedLength | bool / int? |

| BarcodeDefinition (`CompanyOwnedAggregateRoot<Guid>`, `barcode` schema) | |
|---|---|
| EntityType | string, required, immutable |
| BarcodeTemplateId | Guid, same-module FK, immutable |
| IsDefault | bool |

## CQRS shape

Commands: `CreateBarcodeTemplateCommand`, `UpdateBarcodeTemplateCommand`, `ActivateBarcodeTemplateCommand`,
`DeactivateBarcodeTemplateCommand`, `DeleteBarcodeTemplateCommand`, `CreateBarcodeDefinitionCommand`,
`SetBarcodeDefinitionDefaultCommand`, `ClearBarcodeDefinitionDefaultCommand`, `DeleteBarcodeDefinitionCommand`.
Queries (all pure, no persistence - Business Rule 4): `GetBarcodeTemplateByIdQuery`,
`SearchBarcodeTemplatesQuery`, `GetBarcodeDefinitionByIdQuery`, `SearchBarcodeDefinitionsQuery`,
`GenerateBarcodeQuery`, `ParseBarcodeQuery`, `ValidateBarcodeQuery`.

## Domain services (pure, I/O-free - `Domain/Symbologies/`)

- `Ean13Generator` / `Ean13Validator` - Mod-10 check digit.
- `Gs1ElementStringComposer` / `Gs1ElementStringParser` - compose/decompose against
  `Gs1ApplicationIdentifierCatalog`'s 7-entry fixed table.
- `Code128Codec` / `QrCodec` - pass-through value formatting/validation only (no internal structure to
  enforce beyond non-empty/charset).

`GenerateBarcodeQueryHandler`/`ParseBarcodeQueryHandler`/`ValidateBarcodeQueryHandler` load the relevant
`BarcodeTemplate` (by explicit Id or by the `EntityType`'s Default `BarcodeDefinition`) and delegate to
whichever pure domain service matches its `Symbology` - no I/O inside the pure services themselves.

## Module boundary confirmation

Zero cross-module ports of any kind (Business Rule 7) - confirmed by this module never referencing
Product/Warehouse/WarehouseManagement/Inventory/Purchase/Sales in any project reference or HTTP client
registration. `module-boundary-standard.md`'s "Core Modules" list gains "Barcode."

## Integration Points (future sprints, not built now)

- Product/Warehouse/Bin/Lot/Batch/Serial/Shipment/Goods Receipt each calling `POST /api/v1/barcode/generate`
  with their own `EntityType` to print a label, and `POST /api/v1/barcode/parse` when a scan comes in from
  an RF Device (Phase 6's own still-unstarted feature) - not built this sprint; this sprint proves the
  generic mechanism works for all eight via `BarcodeEntityTypeIntegrationTests` only.
- Barcode image rendering (PNG/SVG, e.g. via a ZXing.Net-backed renderer) for actual label printing -
  Business Rule 8's deferred concern.
- Expanding `Gs1ApplicationIdentifierCatalog` beyond the current 7-entry subset as new AIs are needed.
