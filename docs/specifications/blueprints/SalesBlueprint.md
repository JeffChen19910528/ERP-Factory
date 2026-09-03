# Blueprint Specification

Version: 1.0

Module: Sales

Blueprint Type: Module Blueprint

Priority: Critical

Status: Stable

---

# Purpose

Sales Module manages the complete customer order lifecycle.

Sales is responsible for

Quotation

Sales Order

Shipment

Invoice Request

Sales Return

Customer Pricing

Sales Analysis

Sales Approval

Sales Documents

Sales Reporting

Sales Dashboard

Sales Notification

Sales Audit

Sales does NOT own inventory.

Sales does NOT own accounting.

Sales requests those services through Events.

---

# Module Boundary

Sales OWNS

Quotation

SalesOrder

SalesOrderLine

ShipmentRequest

InvoiceRequest

SalesReturn

SalesPrice

SalesPromotion

CustomerPrice

SalesDocument

SalesAttachment

SalesApproval

SalesHistory

Sales owns all write operations.

---

# Module Dependencies

Sales depends on

Customer

Company

Department

Warehouse

Currency

Workflow

Notification

Permission

Tax

Product

Employee

NumberSequence

Audit

Localization

---

# External Modules

Inventory

Finance

CRM

Project

AI

BI

Notification

Workflow

Identity

---

# Data Ownership

Sales owns

SalesOrder

SalesOrderLine

Quotation

ShipmentRequest

InvoiceRequest

SalesReturn

No other module may update these tables.

---

# Read Access

Sales may read

Customer

Product

Inventory

Currency

Tax

Warehouse

ExchangeRate

Employee

Permission

Workflow

Sales never modifies external module data.

---

# Aggregate Roots

Quotation

SalesOrder

ShipmentRequest

InvoiceRequest

SalesReturn

SalesPrice

CustomerPrice

---

# Child Entities

SalesOrderLine

SalesOrderTax

SalesOrderDiscount

SalesOrderAttachment

SalesOrderHistory

QuotationLine

ShipmentLine

InvoiceLine

ReturnLine

---

# Value Objects

Money

Quantity

Percentage

Discount

TaxAmount

Currency

ExchangeRate

Address

Phone

Email

---

# Business Capabilities

Create Quotation

Approve Quotation

Convert Quotation

Create Sales Order

Approve Sales Order

Reserve Inventory

Generate Shipment

Generate Invoice

Cancel Order

Close Order

Return Goods

Recalculate Price

Apply Promotion

---

# Module Workflow

Quotation

↓

Approved

↓

Sales Order

↓

Approved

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

Inventory owns Reservation.

Finance owns Invoice Posting.

---

# Commands

CreateQuotation

UpdateQuotation

ApproveQuotation

RejectQuotation

ConvertQuotation

CreateSalesOrder

ApproveSalesOrder

CancelSalesOrder

GenerateShipment

GenerateInvoiceRequest

ReturnSalesOrder

CloseSalesOrder

---

# Queries

SearchQuotation

SearchSalesOrder

SearchShipment

SearchInvoice

SalesDashboard

SalesStatistics

SalesRanking

PendingApproval

PendingShipment

PendingInvoice

---

# Domain Events

QuotationCreated

QuotationApproved

SalesOrderCreated

SalesOrderApproved

SalesOrderCancelled

ShipmentRequested

InvoiceRequested

SalesReturned

SalesCompleted

---

# Consumed Events

InventoryReserved

InventoryRejected

InvoiceGenerated

InvoicePosted

PaymentReceived

WorkflowApproved

WorkflowRejected

CustomerUpdated

PriceChanged

---

# Integration Rules

Sales never updates Inventory.

Sales never updates Finance.

Sales publishes events.

Inventory subscribes.

Finance subscribes.

CRM subscribes.

Notification subscribes.

---

# REST API

/api/sales/quotations

/api/sales/orders

/api/sales/shipments

/api/sales/invoices

/api/sales/returns

/api/sales/dashboard

/api/sales/statistics

---

# Permission Groups

Quotation.*

Sales.*

Shipment.*

Invoice.*

Return.*

Sales.Report.*

Sales.Analysis.*

Sales.Admin.*

---

# Reports

Sales Summary

Sales Detail

Customer Sales

Salesperson Ranking

Pending Shipment

Pending Invoice

Monthly Sales

Quarterly Sales

Yearly Sales

Profit Analysis

---

# Dashboard

Today's Orders

Today's Sales

Pending Shipment

Pending Approval

Top Customer

Top Product

Monthly Revenue

Sales KPI

Approval Queue

---

# Notification

Quotation Approved

Sales Approved

Shipment Ready

Invoice Ready

Order Cancelled

Order Returned

Large Discount

High Value Order

---

# Audit

Quotation

Sales Order

Shipment

Invoice Request

Return

Approval

Cancellation

Price Change

Discount Change

Every business action is auditable.

---

# AI Features

Sales Forecast

Customer Recommendation

Price Recommendation

Upsell Suggestion

Cross Sell

Abnormal Discount Detection

Risk Customer Detection

Lost Customer Detection

Sales Trend Analysis

---

# Performance Targets

Search

<1 second

Dashboard

<2 seconds

Create Order

<500ms

Approval

<500ms

Statistics

<3 seconds

---

# Future Extensions

POS

Marketplace

EDI

B2B Portal

Mobile Sales

Customer Portal

Subscription Sales

Recurring Orders

Sales Commission

CPQ

---

# AI Generation Rules

Claude Code shall generate

Domain Layer

Application Layer

Infrastructure Layer

REST API

CQRS

Repositories

Aggregates

Events

Swagger

EF Core

Migration

PrimeVue Pages

Dashboard

Reports

Localization

Permission

Workflow Integration

Audit

Unit Tests

Integration Tests

Performance Tests

No implementation may violate module boundaries.

Sales must never directly modify Inventory or Finance.

All cross-module communication must use Events or Public APIs.

This Blueprint overrides generic implementation decisions.