# Metadata Specification

Version: 1.0

Metadata Type: DocumentType

Module: Sales

Document: SalesOrder

Priority: Critical

---

# Purpose

This metadata defines the Sales Order document configuration.

Sales Order behavior must be configurable.

Business rules must not be hardcoded.

---

# Metadata Ownership

Owner

System Administrator

Editable

Yes

Versioned

Yes

Auditable

Yes

Tenant Scope

Yes

Company Scope

Yes

---

# Basic Information

Document Code

SO

Document Name

Sales Order

Module

Sales

Category

Commercial

---

# Number Sequence

Sequence Code

SO

Format

SO-{YYYY}-{000000}

Reset

Yearly

Prefix

SO

Suffix

None

Editable

Yes

---

# Status

Draft

Submitted

Approved

InventoryReserved

PartiallyShipped

Completed

Cancelled

Archived

Status configurable.

---

# Workflow

Workflow Code

SALES_APPROVAL

Workflow Required

Yes

Workflow Editable

Yes

Auto Submit

No

---

# Approval Rules

Approval Required

Yes

Multiple Levels

Yes

Parallel Approval

Supported

Escalation

Supported

Delegate

Supported

Return

Supported

---

# Currency

Allow Multiple Currency

Yes

Default Currency

Company Currency

Exchange Rate Source

Finance

Exchange Rate Editable

No

Historical Rate

Required

---

# Customer Rules

Customer Required

Yes

Inactive Customer Allowed

No

Blocked Customer Allowed

No

Credit Check Required

Yes

Preferred Address

Billing

---

# Product Rules

Product Required

Yes

Inactive Product Allowed

No

Service Item Allowed

Yes

Inventory Item Allowed

Yes

Digital Product Allowed

Yes

Duplicate Product Allowed

No

---

# Inventory Rules

Inventory Reservation

Required

Reservation Timing

After Approval

Allow Negative Inventory

No

Allow Partial Reservation

Yes

Allow Partial Shipment

Yes

Warehouse Editable

Yes

---

# Pricing Rules

Price List Required

Yes

Customer Price

Supported

Promotion

Supported

Line Discount

Supported

Header Discount

Supported

Manual Price

Permission Required

---

# Discount Rules

Maximum Line Discount

30%

Maximum Document Discount

20%

Override Permission

Sales.OverrideDiscount

Approval Required

Above Threshold

---

# Tax Rules

Tax Required

Yes

Tax Source

Finance

Tax Editable

No

Tax Included

Configurable

Multiple Tax

Supported

---

# Attachment Rules

Attachment Enabled

Yes

Maximum Files

20

Maximum Size

50MB

Allowed Types

PDF

DOCX

XLSX

PNG

JPG

ZIP

Virus Scan

Required

---

# Notification Rules

Create

Enabled

Approval

Enabled

Shipment

Enabled

Cancellation

Enabled

Completion

Enabled

Email

Yes

Teams

Yes

Webhook

Yes

---

# Audit Rules

Create

Yes

Update

Yes

Delete

Yes

Approve

Yes

Reject

Yes

Print

Yes

Export

Yes

Attachment

Yes

Audit cannot be disabled.

---

# Print Template

Default

SalesOrder.rdlc

Formats

PDF

Excel

Word

Custom Template

Supported

---

# Export

Excel

CSV

PDF

JSON

API

Enabled

---

# Dashboard

Show Today's Orders

Yes

Show Pending Approval

Yes

Show Monthly Sales

Yes

Show KPI

Yes

Show Charts

Yes

User Configurable

Yes

---

# Security

Permission Prefix

Sales.Order

Create

Sales.Order.Create

Read

Sales.Order.Read

Update

Sales.Order.Update

Delete

Sales.Order.Delete

Approve

Sales.Order.Approve

Export

Sales.Order.Export

Print

Sales.Order.Print

---

# Localization

Language

Configurable

Timezone

Company

Currency

Company

Date Format

Configurable

Number Format

Configurable

---

# Extension Points

Custom Fields

Enabled

Custom Validation

Supported

Custom Workflow

Supported

Plugin

Supported

Event Hook

Supported

Script

Future

---

# AI Generation Rules

Claude Code shall generate

Configuration Table

Metadata Entity

Metadata Repository

Configuration UI

Admin Page

Validation

Migration

Localization

Permission

Audit

Metadata Loader

No Sales Order business rule may be hardcoded if configurable through metadata.