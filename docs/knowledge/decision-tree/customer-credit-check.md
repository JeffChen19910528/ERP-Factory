# Decision Tree

Version: 1.0

Name: Customer Credit Check

Module: Sales

Category: Business Decision

Priority: Critical

---

# Purpose

Determine whether a Sales Order may proceed based on the customer's credit condition.

This decision is evaluated before Sales Order Approval.

Sales never decides credit policy.

Finance owns credit policy.

---

# Inputs

CustomerId

CompanyId

OrderAmount

OutstandingBalance

CreditLimit

OverdueAmount

OverdueDays

RiskLevel

CustomerStatus

OrderType

ManualOverride

---

# Decision Flow

Customer Exists?

No

↓

Reject

Yes

↓

Customer Active?

No

↓

Reject

Yes

↓

Customer Blocked?

Yes

↓

Reject

No

↓

Credit Check Enabled?

No

↓

Approve

Yes

↓

Outstanding Balance

+

Current Order

>

Credit Limit?

No

↓

Continue

Yes

↓

Risk Level

High?

Yes

↓

Manager Approval

No

↓

Overdue Check

---

# Overdue Decision

Overdue Days

0

↓

Continue

1~30

↓

Sales Manager Approval

31~60

↓

Finance Approval

61~90

↓

Director Approval

>90

↓

Reject

---

# Risk Level

Low

↓

Continue

Medium

↓

Department Approval

High

↓

Finance Approval

Critical

↓

Reject

---

# Manual Override

Enabled?

No

↓

Continue Decision

Yes

↓

Require

Finance Director

Reason

Audit

Approval

---

# Order Amount Decision

0~10,000

↓

Normal Approval

10,001~100,000

↓

Sales Manager

100,001~500,000

↓

Finance Manager

500,001~1,000,000

↓

Director

Above 1,000,000

↓

CEO

Threshold configurable.

---

# Decision Result

Approve

Reject

Manager Approval

Finance Approval

Director Approval

CEO Approval

Manual Review

---

# Business Rules

Blocked customer

Never approved.

Inactive customer

Never approved.

Negative credit limit

Invalid.

Outstanding balance calculated in real time.

Credit limit evaluated using company currency.

Exchange rate frozen at order date.

---

# Exceptions

Government Customer

Ignore Credit Limit

Cash Customer

Ignore Outstanding Balance

Prepaid Customer

No Credit Check

Internal Company

Configurable

VIP Customer

Custom Credit Policy

---

# Required Services

Customer Service

Finance Service

Exchange Rate Service

Risk Service

Approval Service

Workflow Engine

---

# Events

CreditCheckStarted

CreditApproved

CreditRejected

ManualReviewRequested

ApprovalRequired

---

# REST API

POST

/api/sales/credit-check

GET

/api/sales/customer-credit/{customerId}

---

# Audit

Customer

Order

Credit Limit

Outstanding Balance

Risk

Decision

Approver

Reason

Timestamp

---

# Unit Tests

Customer Blocked

Customer Inactive

Credit Limit Exceeded

Overdue 15 Days

Overdue 45 Days

Overdue 120 Days

VIP Customer

Cash Customer

Government Customer

Manual Override

Risk High

Risk Critical

---

# Integration Tests

Customer

Finance

Approval

Workflow

Exchange Rate

Notification

Audit

---

# AI Generation Rules

Claude Code must generate

CreditCheckService

CreditPolicy

Decision Engine

Unit Tests

Integration Tests

Workflow Integration

Audit

Permission

No module except Finance may define credit policy.

Sales requests the decision.

Finance owns the decision.