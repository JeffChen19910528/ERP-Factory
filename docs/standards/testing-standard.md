# Enterprise ERP Testing Standard

Version: 1.0

Priority: Highest

Status: Active

Framework

xUnit

FluentAssertions

Moq

Playwright

ASP.NET Core TestHost

This document defines the testing standards for the ERP platform.

Every generated module must include automated tests.

Manual testing alone is not acceptable.

---

# Testing Principles

Every business feature must be testable.

Every bug must have a regression test.

Every public API must have automated tests.

Every business rule must have unit tests.

Testing is mandatory.

---

# Test Pyramid

UI Test

↓

API Test

↓

Integration Test

↓

Unit Test

Unit Tests should be the majority.

---

# Required Test Types

Every module shall include

Unit Tests

Integration Tests

API Tests

Permission Tests

Workflow Tests

Rule Engine Tests

Validation Tests

Regression Tests

Performance Tests

Security Tests

---

# Unit Test

Target

Domain Layer

Application Layer

Business Rules

Validation

Value Objects

Domain Events

Factories

Coverage

Required

---

# Integration Test

Target

Repository

Database

Migration

Workflow

Message Queue

Caching

Notification

External Services

---

# API Test

Target

REST API

Authentication

Authorization

Pagination

Filtering

Sorting

Validation

ProblemDetails

Status Code

---

# UI Test

Framework

Playwright

Target

Pages

Dialogs

Forms

DataTable

Navigation

Permission

Localization

Responsive Layout

---

# End To End Test

Business Scenario

Sales Order

Purchase Order

Inventory Transfer

Approval Workflow

Invoice Posting

User Login

Import

Export

---

# Performance Test

Target

API

Dashboard

Report

Database Query

Large Dataset

Concurrent Users

---

# Security Test

Authentication

Authorization

JWT

Permission

SQL Injection

XSS

CSRF

Rate Limiting

Sensitive Data

---

# Coverage

Domain

100%

Application

95%

Infrastructure

80%

API

90%

Overall

90%

Coverage below target is not acceptable.

---

# Mock Strategy

Mock

External API

SMTP

SMS

Payment Gateway

Storage

Clock

Never Mock

Domain Logic

Business Rules

Validation

---

# Test Data

Use

Builder Pattern

Factory Pattern

Seed Data

Random Data

Avoid

Hardcoded IDs

Shared Mutable Data

---

# Naming Convention

Class

CustomerTests

Method

CreateCustomer_Should_CreateSuccessfully

Pattern

MethodName_Should_ExpectedResult_When_Condition

---

# Assertions

Use FluentAssertions.

One logical assertion per test.

Readable assertion messages.

---

# Test Isolation

Each test must be independent.

No shared state.

Database reset between integration tests.

---

# Database Testing

Use Test Database.

Never use Production Database.

Migration tested automatically.

Rollback supported.

---

# Continuous Integration

Every Pull Request shall execute

Build

Unit Tests

Integration Tests

Static Analysis

Security Scan

Coverage Report

Build fails if any test fails.

---

# Regression

Every production bug

↓

Regression Test

↓

Fix

↓

Merge

Regression tests are mandatory.

---

# AI Generation Rules

Claude Code shall

Generate Unit Tests.

Generate Integration Tests.

Generate API Tests.

Generate Playwright Tests.

Generate Test Builders.

Generate Mock Objects.

Generate Seed Data.

Generate Coverage Report.

Never generate code without tests.

Never mark a feature complete if tests fail.

Testing is part of the Definition Of Done.