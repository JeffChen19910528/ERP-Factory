# Enterprise ERP API Standard

Version: 1.0

Priority: Highest

Status: Active

Framework

ASP.NET Core (.NET 9)

Architecture

RESTful API

OpenAPI 3.0

Swagger

This document defines all API standards used by the ERP platform.

Every generated API must comply with this document.

---

# General Principles

Every API shall be

Consistent

Predictable

Versioned

Secure

Documented

Idempotent when applicable

Never expose database implementation.

Never expose EF entities.

Always use DTO.

---

# API Version

Current Version

v1

Route Format

/api/v1/{module}/{resource}

Example

/api/v1/sales/orders

/api/v1/master/customers

/api/v1/core/companies

Future versions

/api/v2/

---

# REST Convention

GET

Read

POST

Create

PUT

Replace

PATCH

Partial Update

DELETE

Soft Delete

Never use GET to modify data.

---

# Resource Naming

Plural

customers

orders

products

warehouses

Use lowercase.

Use kebab-case only when necessary.

---

# HTTP Status

200 OK

201 Created

204 No Content

400 Bad Request

401 Unauthorized

403 Forbidden

404 Not Found

409 Conflict

422 Validation Error

500 Internal Server Error

---

# Request DTO

Request objects

Must contain

Validation

No business logic

No persistence logic

---

# Response DTO

Response objects

Never expose

Internal IDs

Passwords

Secrets

Internal Metadata

Only expose required business data.

---

# Standard Response

Success

{
    success,
    message,
    data
}

Error

{
    success,
    errorCode,
    message,
    details,
    traceId
}

---

# Pagination

Default

Page

PageSize

Sort

Order

Keyword

Example

GET

/customers?page=1&pageSize=20

---

# Filtering

Support

Equal

Contains

StartsWith

EndsWith

Between

IN

Date Range

---

# Sorting

Single field

Multiple fields

Ascending

Descending

---

# Search

Support

Keyword

Code

Name

Status

Date

Company

User

---

# Authentication

JWT

OpenID Connect

OAuth2

HTTPS Required

Anonymous API prohibited unless explicitly approved.

---

# Authorization

Permission Based

Role Based

Policy Based

Every API requires authorization.

---

# Validation

FluentValidation

Automatic validation

ModelState

Business validation belongs to Domain.

---

# Idempotency

Required for

Payment

Posting

Import

Webhook

Use Idempotency-Key header.

---

# Concurrency

Optimistic Concurrency

ETag optional

Version required

Return

409 Conflict

when version mismatch.

---

# File Upload

Allowed

PDF

DOCX

XLSX

PNG

JPG

ZIP

Virus Scan required.

Maximum size configurable.

---

# Import

Excel

CSV

JSON

Validation Report required.

Rollback supported.

---

# Export

Excel

CSV

PDF

JSON

Streaming supported.

---

# Error Handling

Use ProblemDetails.

Return meaningful error messages.

Never expose stack trace.

Always include traceId.

---

# Logging

Log

Request

Response

Execution Time

Error

Audit

Never log passwords.

Never log tokens.

---

# Performance

API Target

<500ms

Dashboard

<2s

Long-running task

Async

Background Queue

Streaming for large export.

---

# Documentation

Swagger required.

OpenAPI required.

Example Request

Example Response

Error Example

Permission

Workflow

Audit

Every endpoint documented.

---

# Testing

Unit Test

Integration Test

Authorization Test

Validation Test

Performance Test

---

# Naming

Controller

CustomerController

Route

/api/v1/master/customers

DTO

CustomerDto

Request

CreateCustomerRequest

Response

CustomerResponse

---

# AI Generation Rules

Claude Code shall

Generate RESTful APIs.

Generate DTOs.

Generate FluentValidation.

Generate Swagger.

Generate OpenAPI.

Generate Authorization.

Generate Pagination.

Generate Filtering.

Generate Sorting.

Generate Search.

Generate ProblemDetails.

Generate Unit Tests.

Generate Integration Tests.

Never expose EF Core entities.

Never expose internal exceptions.

Always follow REST conventions.