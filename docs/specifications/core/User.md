# Specification

Version: 1.0

Module: Core

Entity: User

Type: AggregateRoot

Status: Stable

---

# Description

User represents an authenticated identity inside ERP.

A User always belongs to one Tenant.

A User may belong to multiple Companies.

A User may have multiple Roles.

A User never owns permissions directly.

Permissions are inherited from Roles.

---

# Aggregate

Aggregate Root

User

---

# Child Entities

UserCompany

UserRole

UserLoginHistory

UserPreference

UserSession

---

# Value Objects

Email

Phone

PasswordHash

Locale

Timezone

Avatar

---

# Dependencies

Tenant

Company

Role

Department

Language

Timezone

Notification

Workflow

Audit

---

# Referenced By

Purchase

Sales

Inventory

Finance

Approval

HR

Project

Maintenance

Asset

Report

Dashboard

Notification

Audit

---

# Database

Table

User

Columns

Id

TenantId

UserName

DisplayName

EnglishName

Email

Phone

PasswordHash

LanguageId

TimezoneId

Status

LastLoginAt

LastPasswordChangedAt

IsLocked

CreatedAt

CreatedBy

UpdatedAt

UpdatedBy

DeletedAt

DeletedBy

Version

---

# Child Table

UserCompany

Id

UserId

CompanyId

IsDefault

---

# Child Table

UserRole

Id

UserId

RoleId

AssignedAt

AssignedBy

---

# Child Table

UserPreference

Id

UserId

Theme

Language

Dashboard

SidebarMode

DefaultCompany

DefaultWarehouse

---

# Relationships

Tenant

1:N

User

Company

N:N

Role

N:N

Department

N:1

Workflow

1:N

Audit

1:N

Notification

1:N

---

# Business Rules

Username must be unique inside Tenant.

Email must be unique.

Phone optional.

Password never stored as plaintext.

Inactive users cannot login.

Locked users cannot login.

Deleted users cannot login.

Default Company required.

At least one Role required.

At least one Company required.

Administrator cannot delete himself.

---

# Validation

Username

Required

5-50

Email

RFC5322

Phone

Optional

Password

Minimum 12 Characters

Uppercase

Lowercase

Number

Special Character

---

# Lifecycle

Created

↓

Activated

↓

PasswordChanged

↓

Locked

↓

Unlocked

↓

Disabled

↓

Archived

---

# Commands

CreateUser

UpdateUser

ChangePassword

ResetPassword

AssignRole

RemoveRole

AssignCompany

RemoveCompany

LockUser

UnlockUser

DisableUser

EnableUser

DeleteUser

---

# Queries

GetUser

GetUserProfile

SearchUser

GetUserPermission

GetUserDashboard

GetUserSession

---

# Events

UserCreated

UserUpdated

PasswordChanged

UserLocked

UserUnlocked

RoleAssigned

RoleRemoved

CompanyAssigned

CompanyRemoved

UserDeleted

---

# Permission

User.Create

User.Read

User.Update

User.Delete

User.Lock

User.Unlock

User.AssignRole

User.AssignCompany

---

# REST API

GET

/api/core/users

GET

/api/core/users/{id}

POST

/api/core/users

PUT

/api/core/users/{id}

DELETE

/api/core/users/{id}

PATCH

/api/core/users/{id}/lock

PATCH

/api/core/users/{id}/unlock

PATCH

/api/core/users/{id}/password

PATCH

/api/core/users/{id}/role

PATCH

/api/core/users/{id}/company

---

# UI

Pages

User List

User Detail

User Profile

User Dashboard

User Login History

Dialogs

Create User

Edit User

Assign Role

Assign Company

Reset Password

Lock User

Unlock User

---

# Reports

User Master

User Login

Permission Matrix

Company Assignment

Role Assignment

Inactive Users

Locked Users

---

# Dashboard

Active Users

Locked Users

Recent Login

Failed Login

Permission Statistics

Role Statistics

Company Distribution

---

# Notification

User Created

Password Changed

Role Changed

Company Changed

Account Locked

Account Disabled

---

# Audit

Create

Update

Delete

Password

Role

Company

Permission

Login

Logout

Session

---

# AI Generation

Generate

Entity

Aggregate

Repository

CQRS

REST API

Migration

EF Core Configuration

DTO

Validator

Permission

Swagger

Unit Test

Integration Test

Localization

Seed

Do not generate any object outside this specification.