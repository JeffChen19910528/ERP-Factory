# Enterprise ERP Development Roadmap

Version: 1.0

Status: Superseded for phase numbering and current state — see note below

This document defines the original, v1.0 development roadmap for the ERP platform. Its phase list and
module groupings below are the intended long-term shape; its exact numbering was explicitly superseded by
the Chief Architect review dated 2026-07-12 (see `PROGRESS.md`'s "Roadmap Revision Note" and
`CHANGELOG.md`), which inserted Platform Foundation waves and renumbered remaining phases as sub-phases.
**`PROGRESS.md` is the single source of truth for current phase status, sequencing, and completion** —
consult it, not the phase numbers below, for "what phase are we in" and "what order comes next."

A further update as of 2026-07-26 (see `PROGRESS.md`'s Phase 3.4/Phase 6/Phase 7 sections and `CHANGELOG.md`
for the full write-ups): **Phase 6 - Warehouse Management (this document's own Phase 5's "Warehouse
Management" sub-item) is now fully complete**, all eight sprints; **Phase 7 - Finance below has started**,
with its Chart of Accounts feature complete (this platform's first-ever Finance module); and **two Security
Hardening sprints closed part of Phase 1's original security scope out of order, run in parallel with Phase 7
rather than blocking it** - Rate Limiting, CORS allow-listing, Security Headers, and Argon2id password
hashing are done; MFA, OIDC external IdP federation, and account lockout remain open and are a hard
prerequisite for any real-money Phase 7 feature (Journal/Voucher/AP/AR) per `PROGRESS.md`'s own repeated
flag. This is consistent with this document's own revision history below: Security Hardening was already
pulled out of its originally-planned phase once it became a concrete blocker for later work, exactly as
Attachment was in the 2026-07-14 update.

Two updates as of 2026-07-14 (see `PROGRESS.md`'s "Revision — 2026-07-14" and `CHANGELOG.md`'s "Phase 3.5"
entry):

- **Attachment** (listed under Phase 1 - Core Platform below, its originally-planned phase) was actually
  delivered as its own standalone phase — `PROGRESS.md`'s Phase 3.5 - Attachment Foundation, completed
  2026-07-14 — pulled out of Phase 3.4's line item and built ahead of Phase 4 rather than in Phase 1, once
  it became a concrete Phase 4 (Purchase) prerequisite. See `src/Modules/Core/Attachment/README.md`.
- **Phase 3 - Sales**'s `Sales Dashboard`/`Sales Reports` and **Phase 4 - Purchase** below are both
  broader than what is actually in progress right now: Sales' own Dashboard/Reports are explicitly
  deferred (not dropped) until core business modules exist to report on, and Phase 4 in progress is scoped
  to its transactional core (Purchase Request, RFQ, Supplier Quotation, Purchase Order, Goods Receipt,
  Purchase Return) — `Vendor Evaluation` below is deferred out of this pass. See `PROGRESS.md` and
  `BACKLOG.md` for the authoritative current scope.

Every AI Agent must follow this roadmap's intended shape, deferring to `PROGRESS.md` for current
sequencing.

Modules must be developed in the specified order, per `PROGRESS.md`'s current revision.

Skipping phases is prohibited unless explicitly approved.

---

# Product Goal

Build a commercial-grade ERP platform suitable for medium and large enterprises.

The platform must be production-ready.

Every phase must produce deployable software.

---

# Development Strategy

Development follows an incremental delivery model.

Each phase must satisfy

- Architecture
- Coding Standards
- Unit Tests
- Integration Tests
- Documentation
- Definition Of Done

Only after a phase is completed may the next phase begin.

---

# Phase 1 - Core Platform

Priority: Critical

Objective

Build the foundation shared by every module.

Modules

Identity

Authentication

Authorization

Company

Organization

Department

Branch

Role

Permission

Workflow

Notification

Audit

Attachment

Configuration

Document Number

Language

Currency

Country

Timezone

Expected Deliverables

Backend

Frontend

REST API

Swagger

Migration

Unit Tests

Integration Tests

Dashboard

Documentation

Completion Criteria

All Core modules pass Definition Of Done.

---

# Phase 2 - Master Data

Priority: Critical

Objective

Build reusable enterprise master data.

Modules

Customer

Supplier

Product

Product Category

Brand

Unit

Warehouse

Tax

Exchange Rate

Price List

Project

Cost Center

Profit Center

Employee

Vehicle

Location

Expected Deliverables

CRUD

Workflow

Permission

Reports

Dashboard

Import

Export

Audit

API

Tests

---

# Phase 3 - Sales

Priority: High

Modules

Quotation

Sales Order

Shipment

Sales Return

Promotion

Campaign

Customer Pricing

Sales Dashboard

Sales Reports

Completion Criteria

Complete sales lifecycle from quotation to shipment.

---

# Phase 4 - Purchase

Priority: High

Modules

Purchase Request

RFQ

Supplier Quotation

Purchase Order

Receiving

Purchase Return

Vendor Evaluation

Completion Criteria

Complete procurement lifecycle.

---

# Phase 5 - Inventory

Priority: High

Modules

Inventory

Reservation

Allocation

Transfer

Adjustment

Cycle Count

Lot

Batch

Serial Number

Warehouse Management

Completion Criteria

Support real-time inventory management.

---

# Phase 6 - Finance

Priority: Critical

Modules

General Ledger

Journal

Voucher

Accounts Receivable

Accounts Payable

Cash

Bank

Budget

Tax

Asset

Financial Closing

Completion Criteria

Support double-entry accounting.

---

# Phase 7 - Manufacturing

Priority: Medium

Modules

BOM

Routing

Production Order

MRP

Work Center

Machine

Quality

Maintenance

Completion Criteria

Support manufacturing lifecycle.

---

# Phase 8 - HR

Priority: Medium

Modules

Employee

Attendance

Leave

Payroll

Recruitment

Performance

Training

Completion Criteria

Support HR operations.

---

# Phase 9 - CRM

Priority: Medium

Modules

Lead

Opportunity

Campaign

Activity

Visit

Contract

Completion Criteria

Support customer relationship management.

---

# Phase 10 - Analytics & AI

Priority: Medium

Modules

BI Dashboard

Forecast

Recommendation

Knowledge Base

Semantic Search

Copilot

OCR

Document Analysis

Completion Criteria

Provide AI-assisted business capabilities.

---

# AI Development Rules

Claude Code shall

- Complete one phase before starting the next.
- Never generate modules from future phases.
- Respect module dependencies.
- Run tests after every completed module.
- Update documentation after every phase.
- Update CHANGELOG.md after every phase.
- Perform self-review before marking a phase complete.

---

# Success Criteria

The ERP platform is considered complete only when

- All phases are complete.
- All modules satisfy Definition Of Done.
- Automated tests pass.
- Documentation is complete.
- The platform is deployable in production.