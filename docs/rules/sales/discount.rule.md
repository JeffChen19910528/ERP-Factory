# Rule Specification

Version: 1.0

Rule Category: Sales

Rule Name: Discount Policy

Priority: Critical

Engine: Rule Engine

Execution: Runtime

---

# Purpose

This rule determines the maximum discount allowed for a Sales Order.

Discount policy must be configurable.

Business logic must not be hardcoded.

---

# Rule Context

Module

Sales

Aggregate

SalesOrder

Execution

Before Approval

Before Price Calculation

Before Order Confirmation

---

# Inputs

Company

Department

Customer

CustomerType

CustomerLevel

Salesperson

Product

ProductCategory

OrderAmount

OrderQuantity

Promotion

Campaign

CurrentDiscount

ManualOverride

OrderDate

Currency

---

# Outputs

Approved Discount

Approval Level

Override Required

Reject Reason

Audit Record

---

# Default Policy

Line Discount

Maximum

30%

Document Discount

Maximum

20%

Combined Discount

Maximum

35%

---

# Decision Rules

Rule 001

IF

CustomerType == Normal

THEN

MaximumDiscount = 10%

Approval = None

---

Rule 002

IF

CustomerType == VIP

THEN

MaximumDiscount = 20%

Approval = SalesManager

---

Rule 003

IF

CustomerLevel == Platinum

THEN

MaximumDiscount = 30%

Approval = Director

---

Rule 004

IF

OrderAmount > 1000000

THEN

FinanceReview = Required

---

Rule 005

IF

ManualOverride == True

THEN

Approval = FinanceDirector

Audit = Required

---

Rule 006

IF

ProductCategory == Clearance

THEN

PromotionStack = Disabled

---

Rule 007

IF

Promotion == Active

THEN

PromotionDiscount

↓

CustomerDiscount

↓

DocumentDiscount

Tax calculated after all discounts.

---

# Rule Priority

Manual Override

↓

Promotion

↓

Customer Level

↓

Customer Type

↓

Company Policy

↓

System Default

---

# Validation

Discount

>=0

Discount

<=100

Negative Discount

Rejected

Discount

Cannot exceed configured policy.

---

# Approval Matrix

0~10%

Auto

10~20%

Sales Manager

20~30%

Director

30%+

Finance Director

Threshold configurable.

---

# Exception Rules

Government Customer

Maximum Discount

50%

VIP Campaign

Company Policy

Distributor

Custom Contract

Internal Company

Unlimited

Must be configured explicitly.

---

# Audit

Record

Original Discount

Calculated Discount

Final Discount

Approver

Rule Applied

Override

Timestamp

Reason

---

# Rule Version

Every rule has

Version

CreatedBy

CreatedAt

ApprovedBy

ApprovedAt

EffectiveDate

ExpireDate

Rule changes never overwrite history.

---

# Simulation

Support

What If Analysis

Historical Replay

Rule Comparison

Impact Analysis

---

# Rule Engine Requirements

Support

AND

OR

NOT

IN

BETWEEN

GREATER THAN

LESS THAN

Formula

Nested Rule

Expression

Decision Table

Rule Set

---

# Runtime

Rule Engine executes

Before Save

Before Approval

Before Price Calculation

Before Invoice

Never compile rule into source code.

---

# Administration

System Administrator

Create Rule

Update Rule

Disable Rule

Enable Rule

Publish Rule

Rollback Rule

Clone Rule

Version Rule

---

# AI Generation Rules

Claude Code shall generate

Rule Entity

Rule Repository

Rule Executor

Rule Evaluator

Decision Table

Administration UI

Simulation UI

Audit

Version History

Unit Tests

Integration Tests

Business modules must call Rule Engine.

Business modules must never hardcode discount policy.

Rule evaluation must occur at runtime.

This rule overrides all hardcoded implementations.