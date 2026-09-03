# Accounting Domain Knowledge

Version: 1.0

Module: Finance

Category: Business Knowledge

Priority: Critical

Architecture: Enterprise ERP

---

# Purpose

This document defines accounting principles used by the ERP platform.

Accounting is the financial truth of the enterprise.

Every business transaction eventually affects accounting.

Business modules never create accounting records directly.

Only Finance owns accounting.

---

# Core Principle

Sales owns sales.

Purchase owns purchasing.

Inventory owns stock.

Manufacturing owns production.

HR owns employees.

Finance owns accounting.

No module except Finance may write accounting entries.

---

# Accounting Ownership

Finance owns

Chart of Accounts

General Ledger

Journal

Voucher

Accounts Receivable

Accounts Payable

Bank

Cash

Cost Center

Profit Center

Budget

Fixed Asset

Depreciation

Financial Closing

Tax Posting

Exchange Gain Loss

Period Closing

---

# Double Entry Principle

Every accounting transaction

must satisfy

Debit Total

=

Credit Total

Never allow imbalance.

Reject transaction if

Debit != Credit.

---

# Posting Principle

Business Module

↓

Accounting Request

↓

Finance Validation

↓

Voucher Generation

↓

General Ledger Posting

↓

Trial Balance Update

↓

Financial Statement

Business modules never bypass Finance.

---

# Posting Source

Sales Invoice

Purchase Invoice

Payment

Receipt

Inventory Adjustment

Inventory Cost

Asset Purchase

Depreciation

Payroll

Expense Claim

Exchange Difference

Manual Journal

---

# Journal Entry

Every Journal Entry contains

Voucher Number

Posting Date

Accounting Period

Currency

Exchange Rate

Reference Number

Source Module

Source Document

Created By

Approval Status

Lines

Audit

---

# Journal Line

Account

Debit

Credit

Currency

Exchange Rate

Department

Cost Center

Profit Center

Project

Remark

---

# Business Rules

Voucher Number unique.

Accounting Period must be Open.

Account must exist.

Account must be Active.

Currency must exist.

Debit >= 0.

Credit >= 0.

Debit + Credit > 0.

Debit Total == Credit Total.

Reject unbalanced voucher.

---

# Accounting Period

Open

↓

Locked

↓

Closed

↓

Archived

Only Open period accepts posting.

Closed period never accepts modification.

---

# Chart Of Accounts

Account Code unique.

Account Name unique.

Account Type required.

Account Category required.

Account Level configurable.

Support unlimited hierarchy.

---

# Account Types

Asset

Liability

Equity

Revenue

Expense

Cost

Other Income

Other Expense

---

# Currency Strategy

Base Currency

Transaction Currency

Reporting Currency

Historical Exchange Rate

Exchange Difference

Never overwrite historical rate.

---

# Accounts Receivable

Invoice

↓

Payment

↓

Settlement

↓

Closed

Finance owns AR.

Sales only requests invoice.

---

# Accounts Payable

Purchase Invoice

↓

Payment

↓

Settlement

↓

Closed

Purchase never posts AP directly.

---

# Inventory Cost

Inventory owns quantity.

Finance owns value.

Inventory movement

↓

Cost Calculation

↓

Accounting Posting

↓

General Ledger

---

# Fixed Asset

Purchase

↓

Capitalization

↓

Depreciation

↓

Transfer

↓

Disposal

↓

Accounting Posting

---

# Payroll

HR calculates salary.

Finance posts payroll accounting.

HR never posts journal entries.

---

# Financial Closing

Verify

Unposted Documents

Pending Approval

Inventory Cost

Exchange Difference

Depreciation

Recurring Journal

Accrual

Deferral

Then

Close Period

---

# Tax

Tax belongs to Finance.

Support

VAT

GST

Sales Tax

Withholding Tax

Import Tax

Export Tax

Tax posting generated automatically.

---

# Cost Center

Every transaction may belong to

Company

Department

Cost Center

Profit Center

Project

Support multidimensional analysis.

---

# Approval

Large Journal

↓

Approval

↓

Posting

Threshold configurable.

---

# Cancellation

Posted Voucher

↓

Reverse Voucher

Never modify original voucher.

Never delete voucher.

---

# Audit

Audit every

Posting

Modification

Reversal

Approval

Period Closing

Exchange Rate Change

Account Change

Audit is immutable.

---

# AI Recommendation

AI may recommend

Cost Analysis

Profit Analysis

Cash Forecast

Risk Analysis

Budget Forecast

Fraud Detection

Abnormal Posting Detection

Duplicate Invoice Detection

AI never posts accounting.

Finance always decides.

---

# Common ERP Mistakes

Wrong

Sales posts accounting.

Correct

Sales requests Finance.

Wrong

Inventory updates account balance.

Correct

Inventory requests posting.

Wrong

Modify posted voucher.

Correct

Reverse voucher.

Wrong

Delete accounting entry.

Correct

Archive only.

Wrong

Update closed period.

Correct

Reject operation.

---

# Module Boundary

Sales

Cannot modify GL.

Purchase

Cannot modify GL.

Inventory

Cannot modify GL.

HR

Cannot modify GL.

Finance

Owns GL.

---

# AI Generation Rules

Claude Code must understand

Finance is the accounting owner.

All accounting follows double-entry bookkeeping.

Business modules request accounting.

Finance validates accounting.

Finance generates vouchers.

Finance posts General Ledger.

Finance owns accounting period.

Finance owns financial statements.

Never generate accounting logic outside Finance module.

This document overrides generic accounting assumptions.