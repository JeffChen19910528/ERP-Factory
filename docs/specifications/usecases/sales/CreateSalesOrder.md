# Use Case Specification

Version: 1.0

Module: Sales

UseCase: CreateSalesOrder

Priority: Critical

Type: Business Transaction

Aggregate Root:

SalesOrder

---

# Goal

Create a Sales Order from Customer demand.

The Sales Order represents a legally valid business transaction.

The operation must guarantee

Consistency

Validation

Workflow

Permission

Audit

Inventory Reservation

Future Shipment

Future Invoice

---

# Actor

Sales Representative

Sales Manager

Customer Service

System Administrator

API Integration

---

# Preconditions

User authenticated.

User belongs to Company.

User has Sales.Create permission.

Customer exists.

Customer is Active.

Warehouse exists.

Currency exists.

Exchange Rate exists.

Payment Term exists.

Shipment Term exists.

Tax Profile exists.

Document Number Sequence exists.

---

# Input

Company

Customer

Warehouse

Currency

Exchange Rate

Order Date

Delivery Date

Salesperson

Department

Project

Remark

Lines

Attachment

---

# Line Input

Product

Quantity

Unit

Price

Discount

Tax

Warehouse

Remark

---

# Business Rules

Customer must be Active.

Warehouse must belong to Company.

Currency must be enabled.

Quantity > 0

Price >= 0

Discount >= 0

Discount <= 100

Tax Profile must exist.

Products cannot repeat.

Product must be Active.

Product must be Saleable.

Delivery Date >= Order Date.

Order Number generated automatically.

---

# Workflow

Draft

↓

Validate

↓

Generate Number

↓

Calculate Amount

↓

Calculate Tax

↓

Save

↓

Audit

↓

Approval

↓

Inventory Reservation

↓

Completed

---

# Validation

Validate Customer.

Validate Company.

Validate Warehouse.

Validate Currency.

Validate Permission.

Validate Tax.

Validate Product.

Validate Unit.

Validate Quantity.

Validate Price.

Validate Discount.

Validate Workflow.

---

# Permission

Sales.Create

Sales.View

Customer.View

Warehouse.View

Inventory.View

Approval.Submit

Attachment.Upload

---

# Transaction Boundary

Single Aggregate

SalesOrder

Everything succeeds.

Everything rolls back.

---

# Aggregate

SalesOrder

↓

SalesOrderLine

↓

SalesOrderTax

↓

SalesOrderAttachment

---

# Domain Services

SalesPricingService

InventoryReservationService

TaxCalculationService

ExchangeRateService

ApprovalService

DocumentNumberService

---

# Commands

CreateSalesOrder

ReserveInventory

SubmitApproval

---

# Queries

GetSalesOrder

SearchSalesOrder

GetCustomerPrice

GetInventory

GetExchangeRate

---

# Events

SalesOrderCreated

SalesOrderSubmitted

SalesOrderApproved

InventoryReserved

SalesOrderCancelled

SalesOrderDeleted

---

# External Events

CustomerUpdated

PriceChanged

ExchangeRateChanged

InventoryAdjusted

WorkflowChanged

---

# REST API

POST

/api/sales/orders

GET

/api/sales/orders/{id}

GET

/api/sales/orders

PUT

/api/sales/orders/{id}

DELETE

/api/sales/orders/{id}

PATCH

/api/sales/orders/{id}/submit

PATCH

/api/sales/orders/{id}/cancel

---

# UI

Sales Order List

Sales Order Detail

Create Order

Edit Order

Approval

Print

History

Attachment

---

# Buttons

New

Save

Submit

Approve

Reject

Delete

Print

Export PDF

Export Excel

Email

Copy

Duplicate

---

# Database Tables

SalesOrder

SalesOrderLine

SalesOrderTax

SalesOrderAttachment

SalesOrderHistory

---

# Audit

Create

Update

Delete

Approval

Print

Export

Attachment

Status Change

---

# Notification

Sales Manager

Warehouse

Finance

Customer

Workflow Engine

---

# Reports

Sales Order

Sales Order Detail

Sales Summary

Sales By Customer

Sales By Product

Sales By Salesperson

Pending Shipment

Pending Approval

---

# Dashboard

Today's Orders

Monthly Orders

Pending Approval

Pending Shipment

Sales Amount

Top Customers

Top Products

---

# Failure

Customer Missing

↓

Reject

Inventory Missing

↓

Reject

Workflow Error

↓

Rollback

Tax Error

↓

Rollback

Database Error

↓

Rollback

---

# Unit Test

Create Success

Duplicate Product

Negative Quantity

Negative Price

Missing Customer

Missing Warehouse

Missing Currency

Permission Denied

Approval Required

Tax Calculation

Discount Calculation

---

# Integration Test

Inventory

Workflow

Customer

Pricing

Finance

Notification

Audit

Document Number

---

# AI Generation

Claude Code must generate

Aggregate

Entities

DTO

CQRS

Repository

EF Configuration

Migration

REST API

Swagger

Validation

Permission

Audit

Localization

Unit Tests

Integration Tests

Frontend Page

PrimeVue Form

PrimeVue DataTable

Dashboard Widget

Report Definition

No additional business rule may be invented.

Business logic must strictly follow this specification.