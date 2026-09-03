# Enterprise ERP Security Standard

Version: 1.0

Priority: Highest

Status: Active

Framework

ASP.NET Core (.NET 9)

Authentication

OpenID Connect

OAuth2

JWT

Authorization

RBAC + Permission Based

This document defines the minimum security requirements for the ERP platform.

Every generated component must comply with this standard.

---

# Security Principles

Security is enabled by default.

Every request must be authenticated unless explicitly configured.

Every operation must be authorized.

Every business action must be auditable.

Never trust client input.

Least privilege always applies.

---

# Authentication

Supported

OpenID Connect

OAuth2

JWT Bearer

Refresh Token

Multi-Factor Authentication (MFA)

External Identity Provider

Session Timeout

Configurable

---

# Authorization

Authorization Model

Role Based Access Control (RBAC)

Permission Based Access Control (PBAC)

Policy Based Authorization

Every API must require authorization.

Every UI function must verify permission.

Every menu must verify permission.

Every button must verify permission.

---

# Permission Model

Permission Format

Module.Resource.Action

Examples

Sales.Order.Create

Sales.Order.Read

Sales.Order.Update

Sales.Order.Delete

Inventory.Stock.Read

Finance.Voucher.Post

Permissions are assigned to Roles.

Users inherit permissions from Roles.

Never assign business permissions directly to users unless explicitly required.

---

# Password Policy

Minimum Length

12

Require Uppercase

Yes

Require Lowercase

Yes

Require Number

Yes

Require Special Character

Yes

Password History

10

Maximum Age

90 Days

Password Hash

Argon2id preferred

BCrypt acceptable

Never store plain text passwords.

---

# Session Management

JWT Expiration

15 Minutes

Refresh Token

7 Days

Sliding Expiration

Supported

Concurrent Login

Configurable

Forced Logout

Supported

Token Revocation

Required

---

# Multi-Factor Authentication

Support

Authenticator App

Email OTP

SMS OTP

Passkey (Future)

MFA configurable by

Tenant

Company

Role

User

---

# Sensitive Data

Encrypt

Personal Information

Tax Number

Business Number

Bank Account

API Secrets

Connection Strings

Never encrypt

Primary Keys

Foreign Keys

Search Fields

---

# Data Protection

Encrypt at Rest

Required

Encrypt in Transit

TLS 1.3

Secrets

Environment Variables

Secret Manager

Never hardcode

Passwords

API Keys

Certificates

Tokens

---

# API Security

HTTPS Only

JWT Required

Rate Limiting

Required

Input Validation

Required

Output Encoding

Required

Request Size Limit

Configurable

Idempotency

Supported

---

# File Upload Security

Allowed Types

Configured by Metadata

Virus Scan

Required

File Size Limit

Configurable

Rename Uploaded Files

Required

Store Outside Web Root

Required

---

# OWASP Top 10

Protect Against

Broken Access Control

Cryptographic Failures

Injection

Insecure Design

Security Misconfiguration

Vulnerable Components

Authentication Failures

Software Integrity Failures

Logging Failures

SSRF

---

# SQL Injection

Always use parameterized queries.

Never concatenate SQL.

Never execute raw SQL without validation.

---

# Cross Site Scripting (XSS)

Encode all output.

Validate HTML input.

Sanitize rich text.

Content Security Policy supported.

---

# Cross Site Request Forgery (CSRF)

Required for Cookie Authentication.

Anti-forgery token enabled.

Not required for JWT APIs.

---

# CORS

Whitelist origins.

No wildcard in production.

Allow only required methods.

Allow only required headers.

---

# Logging

Log

Login

Logout

Permission Denied

Security Exception

Token Revocation

Password Change

Role Change

Never log

Passwords

Tokens

Secrets

Credit Card Numbers

Personal Sensitive Data

---

# Audit

Audit

Authentication

Authorization

Permission Changes

Role Changes

Workflow Approval

Business Data Changes

Audit records are immutable.

---

# Backup Security

Encrypted Backup

Required

Backup Verification

Required

Point-In-Time Recovery

Supported

---

# Dependency Security

Enable dependency scanning.

Check CVE vulnerabilities.

Reject critical vulnerabilities.

Generate SBOM.

---

# Security Headers

Enable

HSTS

X-Content-Type-Options

X-Frame-Options

Referrer-Policy

Content-Security-Policy

Permissions-Policy

---

# AI Generation Rules

Claude Code shall

Generate JWT Authentication.

Generate RBAC.

Generate Permission Policies.

Generate Secure API.

Generate Audit Logging.

Generate Secret Configuration.

Generate OWASP Protection.

Generate Security Headers.

Generate Dependency Validation.

Generate Unit Tests.

Generate Security Tests.

Never generate hardcoded secrets.

Never bypass authorization.

Never expose internal exceptions.

Never disable HTTPS.

Security requirements are mandatory and cannot be skipped.