# Sales Domain Knowledge

Version: 1.0

Module: Sales

Category: Business Knowledge

Priority: Highest

---

# Purpose

This document defines business knowledge for the Sales module.

Unlike Specification, this document describes WHY the business works this way.

AI should use this knowledge before generating any Sales implementation.

---

# Sales Lifecycle

Lead

↓

Opportunity

↓

Quotation

↓

Customer Approval

↓

Sales Order

↓

Inventory Reservation

↓

Shipment

↓

Invoice

↓

Payment

↓

Completed

Never skip steps unless explicitly configured.

---

# Business Concepts

Quotation

A quotation is not a legal commitment.

It may expire.

It does not reserve inventory.

Quotation can generate multiple revisions.

---

Sales Order

A Sales Order is a legally recognized business transaction.

Sales Order reserves inventory.

Sales Order participates in approval workflow.

Sales Order may generate shipment.

Sales Order may generate invoice.

---

Shipment

Shipment represents physical movement.

Shipment reduces inventory.

Shipment does not receive payment.

Shipment may be partial.

Shipment may generate multiple shipments.

---

Invoice

Invoice represents financial obligation.

Invoice belongs to Finance.

Sales only requests invoice generation.

Finance owns accounting entries.

---

Payment

Payment belongs to Finance.

Sales never posts accounting entries.

---

# Business Ownership

Sales owns

Quotation

Sales Order

Shipment Request

Invoice Request

Return Request

Promotion

Customer Price

Sales Campaign

Sales Forecast

Sales KPI

Finance owns

Invoice

Accounting

Payment

General Ledger

Inventory owns

Reservation

Stock

Batch

Lot

Warehouse

CRM owns

Lead

Opportunity

Activity

Visit

---

# Inventory Strategy

Sales never updates inventory.

Sales requests reservation.

Inventory decides.

Inventory publishes result.

Example

SalesOrderApproved

↓

InventoryReserveRequested

↓

InventoryReserved

↓

SalesOrderReadyForShipment

---

# Pricing Strategy

Price

↓

Discount

↓

Promotion

↓

Tax

↓

Total

Always calculate in this order.

---

# Discount Strategy

Document Discount

↓

Line Discount

↓

Promotion

↓

Customer Discount

↓

Special Discount

↓

Tax

Do not change order.

---

# Tax Strategy

Tax calculated after discounts.

Tax profile belongs to customer.

Tax belongs to Finance.

Sales only requests tax calculation.

---

# Shipment Strategy

Allow

Partial Shipment

Multiple Shipment

Back Order

Future Shipment

Drop Shipment

Transfer Shipment

Reject shipment only when business rule requires.

---

# Approval Strategy

Approval depends on

Company

Department

Amount

Discount

Customer Risk

Product Category

Manual Override

Approval workflow is configurable.

---

# Customer Strategy

Customer may have

Multiple Addresses

Multiple Contacts

Multiple Payment Terms

Multiple Shipment Addresses

Credit Limit

Credit Rating

Black List

Preferred Warehouse

Preferred Currency

Preferred Tax Profile

---

# Credit Check

Before approval verify

Credit Limit

Outstanding Balance

Overdue Invoice

Blocked Customer

Risk Score

Sales should not bypass credit policy.

---

# Sales Order Status

Draft

Pending Approval

Approved

Inventory Reserved

Partially Shipped

Fully Shipped

Partially Invoiced

Completed

Cancelled

Closed

Never use Boolean flags.

---

# Common Business Rules

Customer must be Active.

Product must be Saleable.

Warehouse must belong to Company.

Inventory may be insufficient.

Shipment may be partial.

Invoice may be delayed.

Payment may be partial.

Exchange Rate frozen after approval.

---

# High Value Order

Order above threshold

↓

Require Approval

↓

Finance Notification

↓

Manager Approval

↓

CEO Approval (Optional)

Threshold configurable.

---

# Customer Risk

Low

Medium

High

Blocked

High Risk

↓

Extra Approval

Blocked

↓

Reject Order

---

# Return Strategy

Return never modifies shipment directly.

Return generates

Return Request

↓

Inspection

↓

Inventory Return

↓

Credit Note

↓

Accounting

---

# Cancellation Strategy

Draft

Can Cancel

Approved

Require Approval

Shipped

Cannot Cancel

Invoice Posted

Finance Decision Required

---

# AI Recommendation

AI may recommend

Discount

Promotion

Product

Cross Sell

Upsell

Inventory

Delivery Date

Risk

Price

AI never makes final decision.

---

# Dashboard KPI

Daily Sales

Monthly Sales

Quarterly Sales

Sales Growth

Average Order Value

Top Customers

Top Products

Approval Waiting

Shipment Waiting

Invoice Waiting

Customer Risk

---

# Common ERP Mistakes

Wrong

Sales updates inventory directly.

Correct

Sales publishes event.

Inventory updates stock.

Wrong

Sales posts accounting.

Correct

Finance posts accounting.

Wrong

Sales owns customer credit.

Correct

Finance owns credit policy.

Wrong

Sales deletes completed order.

Correct

Archive only.

---

# AI Generation Rules

Claude Code must understand

Sales is not Inventory.

Sales is not Finance.

Sales coordinates business.

Inventory owns stock.

Finance owns accounting.

Workflow owns approval.

Notification owns notification.

Never violate ownership.