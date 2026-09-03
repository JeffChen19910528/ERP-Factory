# Company Specification

Version: 1.0

Module: Core

Type: Aggregate Root

Status: Stable

Dependencies:

- Tenant
- Currency
- Language
- Country
- Timezone

Referenced By:

- User
- Department
- Warehouse
- Customer
- Supplier
- Sales
- Purchase
- Inventory
- Finance
- Manufacturing
- Project
- Asset
- HR

---

# Purpose

Company represents an independent legal business entity.

Every business transaction belongs to one and only one Company.

Company is one of the highest isolation boundaries inside ERP.

Every business module must inherit Company isolation.

Company must support

- Single Company
- Multi Company
- Holding Company
- Group Company

---

# Business Definition

Company is responsible for

Financial Reporting

Tax Reporting

Business Operation

Warehouse Ownership

Employee Ownership

Asset Ownership

Customer Ownership

Supplier Ownership

Currency Definition

Localization

Workflow Ownership

Permission Scope

---

# Aggregate

Aggregate Root

Company

Entities

CompanyAddress

CompanyContact

CompanyTaxProfile

CompanyLogo

CompanyBankAccount

CompanySetting

CompanyNumberSequence

Value Objects

Address

Phone

Email

TaxNumber

BusinessNumber

CurrencyCode

LanguageCode

Timezone

CountryCode

---

# Entity Fields

Company

Id

TenantId

Code

Name

ShortName

EnglishName

LegalName

BusinessNumber

TaxNumber

CurrencyId

LanguageId

CountryId

TimezoneId

Status

CreatedAt

CreatedBy

UpdatedAt

UpdatedBy

DeletedAt

DeletedBy

Version

---

# Business Rules

Company Code must be unique.

Company Name must be unique within Tenant.

Business Number must be unique.

Tax Number must be unique.

Deleted Company cannot be reactivated without administrator approval.

Inactive Company cannot create new business transactions.

Only one Base Currency exists.

Language must exist.

Timezone must exist.

Country must exist.

---

# Status

Draft

↓

Pending Approval

↓

Active

↓

Suspended

↓

Inactive

↓

Archived

Transitions

Draft

↓

Pending Approval

Pending Approval

↓

Active

Active

↓

Suspended

Suspended

↓

Active

Active

↓

Inactive

Inactive

↓

Archived

Archived

No transition allowed.

---

# Workflow

Create Company

↓

Validation

↓

Approval

↓

Generate Default Settings

↓

Generate Roles

↓

Generate Permissions

↓

Generate Number Sequences

↓

Generate Default Workflow

↓

Complete

---

# Validation

Company Code

Required

Length

2~20

Uppercase

No Spaces

Company Name

Required

Length

2~200

Business Number

Required

Unique

Tax Number

Required

Unique

Currency

Must Exist

Language

Must Exist

Timezone

Must Exist

Country

Must Exist

---

# Permission Matrix

Create Company

System Administrator

View Company

Authenticated User

Update Company

Company Administrator

Delete Company

System Administrator

Suspend Company

System Administrator

Activate Company

System Administrator

Manage Settings

Company Administrator

---

# Database

Table

Company

Primary Key

Id

Indexes

TenantId

Code

BusinessNumber

TaxNumber

Status

Foreign Keys

TenantId

CurrencyId

LanguageId

CountryId

TimezoneId

Soft Delete

Enabled

Optimistic Lock

Enabled

---

# APIs

GET

/api/core/companies

GET

/api/core/companies/{id}

POST

/api/core/companies

PUT

/api/core/companies/{id}

DELETE

/api/core/companies/{id}

PATCH

/api/core/companies/{id}/activate

PATCH

/api/core/companies/{id}/suspend

PATCH

/api/core/companies/{id}/archive

GET

/api/core/companies/search

---

# Query Parameters

Keyword

Status

Country

Currency

Language

Page

PageSize

Sort

Order

---

# Commands

CreateCompany

UpdateCompany

ActivateCompany

SuspendCompany

ArchiveCompany

DeleteCompany

---

# Queries

GetCompany

GetCompanyList

SearchCompany

GetCompanySetting

GetCompanyDashboard

---

# Domain Events

CompanyCreated

CompanyUpdated

CompanyActivated

CompanySuspended

CompanyArchived

CompanyDeleted

CompanySettingChanged

CompanyCurrencyChanged

CompanyLanguageChanged

---

# Integration Events

NotifyIdentityModule

NotifyWorkflowModule

NotifyFinanceModule

NotifyInventoryModule

NotifyNotificationModule

NotifyAuditModule

---

# UI

Pages

Company List

Company Detail

Company Settings

Company Dashboard

Dialogs

Create Company

Edit Company

Suspend Company

Archive Company

Delete Company

---

# Buttons

New

Edit

Activate

Suspend

Archive

Delete

Export

Import

Refresh

---

# Dashboard Widgets

Company Count

Active Companies

Inactive Companies

Pending Approval

Currency Distribution

Country Distribution

Recent Activities

---

# Reports

Company Master

Company Status

Company Audit

Company Settings

Company Usage

---

# Notifications

Company Created

Company Activated

Company Suspended

Company Archived

Company Deleted

---

# Audit

Audit Required

Yes

Audit Fields

Create

Update

Delete

Activate

Suspend

Archive

Settings

Permission Changes

Workflow Changes

---

# Extension Points

Additional Tax Profile

Multiple Addresses

Multiple Logos

Custom Fields

Regional Compliance

Electronic Invoice

Electronic Tax

---

# Performance

Cache

Company Master

TTL

30 Minutes

Search

Indexed

Pagination

Required

---

# Unit Tests

Create Company

Duplicate Code

Duplicate Tax Number

Duplicate Business Number

Activate Company

Suspend Company

Archive Company

Permission Validation

Workflow Validation

Status Validation

---

# Integration Tests

Identity

Workflow

Notification

Finance

Audit

Localization

Number Sequence

---

# AI Generation Rules

When generating Company module

Always create

Aggregate Root

Repository

CQRS

FluentValidation

REST API

OpenAPI

Migration

Unit Test

Integration Test

Permission

Audit

Swagger

Localization

No implementation may violate this specification.

This specification has higher priority than any generated code.
