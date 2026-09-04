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

## 快速開始（本機開發）

先決條件：[.NET SDK 10](https://dotnet.microsoft.com/download)、一個可連線的 SQL Server（本機安裝或
`docker compose up -d sqlserver`），以及 `dotnet-ef` 全域工具（`dotnet tool install -g dotnet-ef`）。

```
dotnet build ERP.slnx
dotnet test ERP.slnx

# 將所有模組的 EF Core migrations 套用到本機資料庫（詳見 scripts/apply-migrations.ps1；
# 預設連線字串同 appsettings.json）。
pwsh ./scripts/apply-migrations.ps1 -ConnectionString "Server=localhost;Database=ERP;Trusted_Connection=True;TrustServerCertificate=True;"

dotnet run --project src/Host/ERP.WebHost/ERP.WebHost.csproj
```

Host 啟動後（Development 環境），可於 `/swagger` 使用 Swagger UI。

前端（獨立行程，不屬於 .NET 建置流程）：

```
cd frontend
npm install
npm run dev        # http://localhost:5173，API 代理設定詳見 frontend/README.md
```

## 部署（Docker Compose）

整套平台（SQL Server、RabbitMQ、Redis、Prometheus、Jaeger、ERP.WebHost API）皆透過
`docker-compose.yml` 啟動。`Dockerfile` 為多階段建置，將 `ERP.WebHost` 發佈至最小化、非 root 的
ASP.NET 執行期映像檔。

**快速部署** — 一個指令即可啟動基礎設施、套用所有模組的 migrations，並啟動 API：

```
# Windows / PowerShell
./scripts/deploy.ps1

# Linux / macOS
./scripts/deploy.sh
```

執行順序：檢查 Docker 與 .NET SDK 是否安裝；若尚未存在 `.env`，則從 `.env.example` 產生並自動填入
高強度隨機密碼（已存在的 `.env` 絕不會被覆寫）；啟動 `sqlserver`、`rabbitmq`、`redis` 並等待健康檢查
通過；對 SQL Server 容器執行 `scripts/apply-migrations.{ps1,sh}`；最後建置並啟動 `webhost`（以及
`prometheus`／`jaeger`）。可重複執行 — 每個步驟皆具冪等性。參數：`-SkipMigrations` /
`--skip-migrations`（資料庫已是最新版本時使用）與 `-SkipObservability` /
`--skip-observability`（略過 Prometheus/Jaeger 以加速本機疊代）。

**手動步驟**（若想自行逐步操作）：

```
cp .env.example .env               # 填入 SQL_SA_PASSWORD、JWT_SIGNING_KEY、RABBITMQ_PASSWORD
docker compose up -d sqlserver rabbitmq redis
./scripts/apply-migrations.sh      # Windows 則用 apply-migrations.ps1 — 套用全部 25 個模組的 migrations
docker compose up -d --build webhost prometheus jaeger
```

**為何 migrations 是獨立步驟**：本專案是模組化單體（modular monolith）— 每個模組擁有自己的
`DbContext`、獨立 SQL schema 中的 migration history table，以及
[`IDesignTimeDbContextFactory`](src/Modules/Core/Identity/ERP.Modules.Identity.Infrastructure/Persistence/IdentityDbContextFactory.cs)，
但執行期間全部共用同一個 `ERP` 資料庫。`ERP.WebHost` **不會**在啟動時自動執行 migration（一旦部署
多個執行個體，每次啟動都自動 migrate 並不安全），因此在 Host 對新建或升級後的資料庫啟動前，必須
明確套用 migrations。`scripts/apply-migrations.{ps1,sh}` 會逐一走訪 `scripts/Modules.txt`（每個模組
對應一個 Infrastructure 專案），並對每個模組執行 `dotnet ef database update --connection <目標>`。

**部署完成後的服務位址：**

| 服務 | 位址 | 說明 |
|---|---|---|
| API / Swagger | http://localhost:8080/swagger | `Development` 環境才會公開 Swagger；正式環境應置於反向代理之後 |
| RabbitMQ 管理介面 | http://localhost:15672 | 帳密取自 `.env`（`RABBITMQ_USER`／`RABBITMQ_PASSWORD`） |
| Prometheus | http://localhost:9090 | 依 `prometheus.yml` 設定擷取 `webhost` 指標 |
| Jaeger UI | http://localhost:16686 | 透過 OTLP 檢視分散式追蹤 |
| SQL Server | `localhost,1433` | 帳號 `sa`／密碼取自 `.env` 的 `SQL_SA_PASSWORD` |

**維運操作：**

```
docker compose logs -f webhost      # 追蹤應用程式日誌
docker compose ps                   # 查看容器／健康狀態
docker compose down                 # 停止所有服務（加上 -v 可一併刪除 SQL Server volume）
```

`.env` 儲存 compose 服務所需的全部密碼（`SQL_SA_PASSWORD`、`JWT_SIGNING_KEY`、
`RABBITMQ_USER`／`RABBITMQ_PASSWORD`）— 範本見 `.env.example`。此檔已列入 `.gitignore`，切勿提交
真實的 `.env`。`scripts/deploy.*` 自動產生的密碼僅適合本機評估用途，若要用於共用或正式環境，
應先輪替並改由真正的密鑰管理系統提供 — 治理標準見 `docs/standards/security-standard.md`。

前端目前尚未容器化；請另行部署（於 `frontend/` 執行 `npm run build`，將 `dist/` 產物交由你選用的
Web 伺服器／CDN 提供服務，並指向 API 的公開網址）。
