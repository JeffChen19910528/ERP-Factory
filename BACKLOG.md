# ERP Backlog

Revised 2026-07-12 per the Chief Architect roadmap redesign (see PROGRESS.md's "Roadmap Revision
Note" and CHANGELOG.md); updated again 2026-07-14 (see PROGRESS.md's "Revision — 2026-07-14"). Items
are grouped by the phase that now owns them.

High Priority (Phase 3.2 - Platform Foundation Wave 1)

- Reporting Engine
- Dashboard Framework
- Import/Export Framework

High Priority (Phase 3.5 - Attachment Foundation)

- Attachment / Document Storage — ✅ delivered 2026-07-14 as `ERP.Modules.Attachment`, pulled out of
  Phase 3.4's line item below and built standalone ahead of Phase 4; see PROGRESS.md and
  `src/Modules/Core/Attachment/README.md`.

High Priority (Phase 3.4 - Platform Foundation Wave 2: Production Readiness)

- Event Bus
- Scheduler / Job Queue
- Security Hardening (MFA, OIDC federation, Argon2id, rate limiting, CORS, security headers)
- Observability (tracing, metrics, log correlation)
- DevOps Baseline (containerization, CI/CD, real SQL Server migration run)

High Priority (Phase 4 - Purchase, transactional core)

- Purchase Request, RFQ, Supplier Quotation, Purchase Order, Goods Receipt, Purchase Return — see
  PROGRESS.md's Phase 4 section for sequencing and the Goods Receipt / Inventory Stock Ledger decision.

Medium (Phase 3.1 - Sales Completion)

- Customer Pricing
- Commission (blocked on Business Analysis - no formal spec exists yet)

Medium (deferred out of Phase 4 — see PROGRESS.md's "Revision — 2026-07-14")

- Vendor Evaluation
- Supplier Contract
- Purchase Dashboard
- Purchase Reports

Medium (later phases)

- AI Copilot (Phase 11)

Low

- Mobile App (defer until Phase 7 Finance is production-viable)
- Offline Mode (defer until Phase 7 Finance is production-viable)
- Integration Hub / EDI / SAP-MES-WMS-CRM connectors (outside the critical path — see PROGRESS.md)

Unblocked (previously Blocked)

- Promotion — no longer blocked; Rule Engine Foundation completed 2026-07-12, tracked under Phase 3.1
- Purchase Request / RFQ / Supplier Quotation / Purchase Order — no longer blocked; Attachment Foundation
  (Phase 3.5) completed 2026-07-14, satisfying the RFQ/Purchase Order document-attachment prerequisite

Deferred by product-sequencing decision (not technically blocked)

- Sales Dashboard / Sales Reports / Sales Analytics (Phase 3.3) — Phase 3.2's engines are ready; deferred
  so dashboards/analytics are built once core business modules exist to report on, per PROGRESS.md's
  "Revision — 2026-07-14"

Blocked

- Finance AR/AP (Waiting on Phase 3.1 Invoice Request and Phase 4 Purchase Receiving/Invoice for source documents)
