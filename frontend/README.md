# ERP Factory Frontend

Minimal Vue 3 + TypeScript + PrimeVue + Pinia + Axios scaffold, established while building the
Quotation feature (Phase 3, feature 1). This is the pattern every later Sales feature's UI should
follow - not just Quotation-specific code.

## Stack

- **Vue 3** (`<script setup>` SFCs) + **TypeScript**, built with **Vite**.
- **Vue Router** for navigation, with a `requiresAuth` route meta guard.
- **Pinia** for the auth store (`src/stores/auth.ts`) - the only global state so far.
- **PrimeVue** (Aura theme via `@primeuix/themes`, the maintained successor to the deprecated
  `@primevue/themes`) for DataTable/Dialog/Button/Form components.
- **Axios**, one shared instance (`src/api/http.ts`) that attaches the JWT access token to every
  request - no module creates its own HTTP client.

## Conventions established here

- **Feature-first folders under `src/modules/`**: `src/modules/sales/quotations/{types.ts, api.ts,
  views/}` mirrors the backend's `ERP.Modules.Sales.Application.Quotations` namespace shape. The next
  Sales feature (SalesOrder, ShipmentRequest, ...) should get its own `src/modules/sales/{feature}/`
  folder the same way, not be bolted onto Quotation's.
- **`types.ts` mirrors the backend DTO 1:1** (field names, nullability) - the backend is the source of
  truth; do not add fields here that don't exist on the C# DTO.
- **Two different approval UI patterns now coexist, deliberately**: Quotation still calls the shared
  `src/api/workflow.ts` client (`workflowApi.approve/reject`) directly against Workflow's own instance
  (the simple pattern). Sales Order's richer approval (multi-level/parallel/delegation/escalation) has
  its own `src/modules/sales/approvals/api.ts` calling `SalesOrderApprovalsController` instead - see the
  Sales module README's Workflow Review for why. A future feature should pick whichever matches its own
  complexity, not copy one pattern reflexively.
- **The JWT is still the only source of truth for Tenant/Company.** `useAuthStore` stores the
  access/refresh tokens and now also decodes the `permission` claim array client-side
  (`auth.hasPermission(code)`) purely to drive which action buttons render - the backend remains the
  actual authority and enforces every policy server-side regardless of what the UI shows. TenantId/
  CompanyId are not decoded or duplicated; those stay implicit in every request via the Bearer token.
- **Localization lives in `src/i18n/`**: `locales/en.ts` and `locales/zh-TW.ts` are flat, key-mirrored
  message dictionaries; `index.ts` holds a reactive `locale` ref (persisted to `localStorage`,
  defaulted from `navigator.language`) plus a `t(key)` lookup that reads the active locale and falls
  back to English - not a full vue-i18n install (kept lean per this scaffold's "minimal" mandate).
  `DefaultLayout.vue` and `LoginView.vue` render a language `<Select>` bound to `setLocale()`.
  Established for the Sales Order pages; Quotation's pages were not retrofitted (their strings are
  still inline English).

## Known gaps / deferred items

- **Permission-aware UI is partial.** Sales Order's pages and Quotation's "New Quotation" button gate on
  `auth.hasPermission(...)`; not every Quotation action was retrofitted (Submit/Cancel/Convert still show
  unconditionally). The backend enforces authorization correctly regardless - this is a UX completeness
  gap, not a security one.
- **No refresh-token rotation on 401.** `useAuthStore.login` stores a refresh token but nothing calls
  `POST /api/v1/core/auth/refresh` yet when the access token expires (15 minutes per
  `appsettings.json`); a user must currently re-login after expiry.
- **No company-switch UI.** A user's active Company is baked into the JWT at login time; if a user
  belongs to multiple companies, there is currently no way to choose which one from this frontend (the
  backend model supports it - `UserCompany` - the UI does not expose it).
- **No tests.** No Vitest/Vue Test Utils/Playwright setup exists yet - this scaffold has not
  established a frontend testing convention. Backend testing (xUnit) remains the only automated test
  coverage for this feature.
- **Bundle is not code-split** (`vite build` warns about a ~960KB main chunk, mostly PrimeVue). Fine at
  this scale; revisit with route-level `import()` once more feature modules exist.
- **Only Quotation, Sales Order, Sales Order Approval, Inventory Reservation, Shipment, and Sales
  Return have pages.** ShipmentRequest (already built on the backend) has no frontend yet - it should
  get its own `src/modules/sales/*` folder when its turn comes up in the development order (or remain
  backend-only, since `Shipment` has since superseded it for anything beyond the initial request).
- **Inventory Reservation's Detail page combines what the feature spec lists as six separate pages**
  (List/Detail/Status/Warehouse-Allocation-View/Lot-Batch-Selection/Timeline) into two
  (`ReservationListView`, `ReservationDetailView`) - the Allocations table already carries Warehouse/
  Lot/Batch/Serial columns, so a separate "Allocation View" page would only duplicate that data; see
  `src/Modules/Inventory/README.md`'s Frontend section.
- **Shipment's Detail page likewise combines Timeline/Status/Picking-Screen/Packing-Screen/
  Carrier-Selection/Tracking-Number/Delivery-Confirmation into one page** (`ShipmentDetailView`) -
  each is an action button or a small dialog rather than its own route; see
  `src/Modules/Sales/README.md`'s Shipment section.
- **Sales Return's Detail page reuses the shared `workflowApi` for Approve/Reject** (the same pattern
  `QuotationDetailView` established) rather than its own module-specific approval endpoint - there is
  no `sales-returns/approvals` page, Approve/Reject buttons live directly on `SalesReturnDetailView`
  and call `workflowApi.approve/reject` using the return's own `workflowInstanceId`.
- **The Approval Inbox is not role-filtered** (mirrors the backend gap of the same name in the Sales
  module README) - it shows every pending approval in the company to anyone with `Sales.Order.Approve`.
- **The step picker on the Approval Detail page is a raw step-number input**, not a proper selector
  showing each parallel step's role - acceptable for now since parallel groups are rare, but should
  become a dropdown once Delegation/multi-approver UX gets real usage.
- **Only the app chrome (nav/login) and the Sales Order/Reservation/Shipment/Sales Return/Invoice
  Request/Customer Pricing/Promotion/Commission/Attachment modules are localized** (`en` and `zh-TW`,
  switchable from the header/login `<Select>`, see `src/i18n/`). Roughly 80 other module views
  (Finance, Purchase, most of Inventory, Warehouse Management, most of Core) still have their strings
  hardcoded in English and are not wired to `t()` yet - migrate them into `locales/en.ts` /
  `locales/zh-TW.ts` module-by-module rather than inline-translating in place.

## Running locally

```
cd frontend
npm install
npm run dev       # http://localhost:5173, expects the backend at VITE_API_BASE_URL (.env.development)
npm run build     # type-checks (vue-tsc) then produces dist/
```

The backend must be running (`dotnet run --project src/Host/ERP.WebHost`) at the URL configured in
`.env.development` (`http://localhost:5080` by default) for login and any API call to succeed.
