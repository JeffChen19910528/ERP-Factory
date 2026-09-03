# ERP Factory

[English](README.md) | [繁體中文](README.zh-TW.md)

一套採用 Clean Architecture + DDD + CQRS、以模組為單位逐步建構的商用級模組化 ERP 平台。治理性的工程規則請見 `CLAUDE.md`，目前階段／模組狀態請見 `PROGRESS.md`，已完成的建置內容請見 `CHANGELOG.md`。

## 專案結構

```
.
├── CLAUDE.md          工程憲章 — 每次變更都必須遵循的架構、標準與工作流程規則
├── CHANGELOG.md        依階段記錄已完成的建置內容
├── PROGRESS.md          目前階段、已完成功能與未解決的技術債
├── ERP.slnx            方案檔（dotnet build ERP.slnx）
├── src/                 所有原始碼
│   ├── Shared/           跨模組共用元件
│   │   ├── ERP.SharedKernel              領域基礎元件（AggregateRoot、Entity、IRepository、例外）— 供每個模組的 Domain 層參照，其餘層級不得參照
│   │   ├── ERP.BuildingBlocks.Application  CQRS 管線（MediatR behaviors、分頁、稽核）
│   │   ├── ERP.BuildingBlocks.Api          API 中介層／回應封裝
│   │   ├── ERP.BuildingBlocks.Security     目前使用者／租戶內容、JWT、CORS、速率限制
│   │   ├── ERP.BuildingBlocks.Persistence  共用的 `EfRepository<TAggregate,TId>` EF Core 基底 — 每個模組的 repository 直接繼承其 Add/Update/Remove/GetByIdAsync，不必重複實作
│   │   ├── ERP.BuildingBlocks.Caching
│   │   ├── ERP.BuildingBlocks.Messaging
│   │   └── ERP.BuildingBlocks.Observability
│   ├── Modules/
│   │   ├── Core/           平台模組：Identity、Permission、Organization、Workflow、Notification、Audit、Attachment、Barcode、RfDevice、RuleEngine、Reporting、Dashboard、ImportExport
│   │   ├── MasterData/     Customer、Supplier、Product、Warehouse、Currency、Tax、PriceList
│   │   ├── Sales/          Quotation、SalesOrder、ShipmentRequest、SalesReturn、Promotion、Commission
│   │   ├── Purchase/       RFQ、SupplierQuotation、PurchaseOrder、GoodsReceipt、PurchaseReturn
│   │   ├── Inventory/      Reservation、Transfer、Adjustment、Lot/Batch/Serial、Stock Ledger
│   │   ├── WarehouseManagement/  Bin、Warehouse Task、Put-away、Picking、Wave、Cross Dock
│   │   └── Finance/        總帳、應收、應付、現金、憑證
│   └── Host/              ERP.WebHost — 將所有模組組裝成一個可執行的 ASP.NET Core 行程
├── tests/                每個模組各對應一組 UnitTests + IntegrationTests 專案，結構與 src/Modules 相同
├── frontend/             Vue 3 + TypeScript + PrimeVue + Pinia 單頁應用（詳見 frontend/README.md）
└── docs/                 所有非程式碼內容 — 詳見下方
```

模組邊界（哪個模組可以參照哪個模組，以及如何參照）由 `docs/standards/module-boundary-standard.md` 規範。

## `docs/` — 非程式碼內容

| 資料夾 | 內容 |
|---|---|
| `docs/product/` | `PRODUCT.md`、`MODULES.md`、`FUNCTIONS.md`、`ROADMAP.md` — 產品定義、模組目錄、功能範疇與階段路線圖 |
| `docs/architecture.md` | 系統架構參考文件 |
| `docs/standards/` | 強制性的程式碼／API／資料庫／安全／測試／效能標準 |
| `docs/specifications/` | 各實體／使用案例／工作流程規格（若存在，即為業務規則的權威來源） |
| `docs/knowledge/` | 說明業務*為何*如此運作的領域知識文件 |
| `docs/rules/` | 供執行期規則引擎使用的業務規則定義（例如折扣政策） |
| `docs/metadata/` | 單據類型設定中繼資料 |
| `docs/scenarios/` | 端對端業務情境走查 |
| `docs/templates/` | 程式碼產生範本（例如 Aggregate 範本） |

`src/Modules/**` 下每個模組都有自己的 `README.md`，說明該模組實作了什麼、與參考架構（Master Data 的 Customer 模組）有何差異，以及明確延後處理的事項 — 若在看特定模組，建議先看該處，再看 `docs/`。

## 快速開始

```
dotnet build ERP.slnx
dotnet test ERP.slnx
dotnet run --project src/Host/ERP.WebHost/ERP.WebHost.csproj
```

Host 啟動後（Development 環境），可於 `/swagger` 使用 Swagger UI。
