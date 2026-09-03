# Scenario Specification

Version: 1.0

Scenario ID: SALES-001

Module: Sales

Category: Credit Control

Priority: Critical

Difficulty: High

---

# Scenario

Customer Exceeds Credit Limit

---

# Business Goal

Prevent financial loss caused by accepting orders from customers whose available credit is insufficient.

The Sales module must request a credit decision from Finance before approval.

Sales must never bypass the credit policy.

---

# Actors

Sales Representative

Sales Manager

Finance Manager

Workflow Engine

Rule Engine

Notification Service

Customer

---

# Preconditions

Customer Status = Active

Sales Order = Draft

Workflow = Enabled

Credit Control = Enabled

Accounting Period = Open

---

# Business Data

Customer Credit Limit

500,000

Outstanding Balance

420,000

Current Order

150,000

Available Credit

80,000

Current Order exceeds available credit.

---

# Execution Flow

Create Sales Order

↓

Calculate Outstanding Balance

↓

Read Credit Limit

↓

Calculate Available Credit

↓

Available Credit >= Order Amount ?

YES

↓

Continue Workflow

NO

↓

Rule Engine

↓

Determine Approval Level

↓

Workflow

↓

Finance Review

↓

Decision

---

# Decision Matrix

Condition

Available Credit >= Order Amount

Result

Approve

---

Condition

Available Credit < Order Amount

Risk = Low

Result

Finance Manager Approval

---

Condition

Available Credit < Order Amount

Risk = Medium

Result

Finance Director Approval

---

Condition

Customer Blocked

Result

Reject

---

Condition

Accounting Period Closed

Result

Reject

---

# Rule Engine

Execute

CreditPolicy

CustomerRisk

ApprovalRule

NotificationRule

AuditRule

No business rule shall be hardcoded.

---

# Workflow

Draft

↓

Submitted

↓

Pending Finance Approval

↓

Approved

↓

Inventory Reservation

↓

Shipment

↓

Invoice

↓

Completed

---

# Notifications

Finance Manager

Sales Manager

Applicant

Customer (Optional)

---

# Audit

Store

Customer

Credit Limit

Outstanding Balance

Order Amount

Approval Level

Approver

Reason

Decision Time

Workflow Instance

Rule Version

---

# UI Behavior

Sales Order Page

Display

Credit Limit

Outstanding Balance

Available Credit

Risk Level

Approval Status

Reason

Warning Banner

---

# API Calls

Customer API

Finance API

Rule Engine API

Workflow API

Notification API

Audit API

---

# Database Impact

SalesOrder

Read

CustomerCredit

Read

WorkflowInstance

Insert

AuditLog

Insert

NotificationQueue

Insert

FinanceVoucher

No Change

Inventory

No Change

---

# Expected Result

Sales Order

Pending Finance Approval

No Inventory Reserved

No Shipment

No Invoice

No Accounting Entry

---

# Error Handling

Finance Service Offline

↓

Retry

↓

Queue

↓

Notify Administrator

Rule Engine Failure

↓

Reject Approval

Workflow Failure

↓

Rollback

Database Failure

↓

Rollback Transaction

---

# Unit Tests

Credit Within Limit

Credit Exceeded

Blocked Customer

Finance Approval

Director Approval

Rule Failure

Workflow Failure

Notification Failure

---

# Integration Tests

Sales

Finance

Workflow

Rule Engine

Audit

Notification

Customer Service

---

# Performance Target

Credit Check

<200ms

Workflow Creation

<500ms

Notification

Async

Dashboard Refresh

<2s

---

# AI Generation Rules

Claude Code shall generate

Credit Check Service

Workflow Integration

Rule Engine Integration

Notification

Audit

Dashboard

Permission

Unit Tests

Integration Tests

No credit calculation may be hardcoded.

Finance owns the decision.

Sales owns the order.

Inventory waits for approval.

This scenario overrides default behavior.