# Enterprise ERP Coding Standard

Version: 1.0

Priority: Highest

Status: Active

This document defines the mandatory coding standards for the ERP platform.

Every generated source file must follow these standards.

If generated code conflicts with this document, this document takes precedence.

---

# General Principles

Write code for maintainability.

Write code for readability.

Write code for extensibility.

Never optimize prematurely.

Prefer explicit code over implicit behavior.

Business correctness has higher priority than code brevity.

---

# SOLID

Every implementation shall follow

Single Responsibility Principle

Open Closed Principle

Liskov Substitution Principle

Interface Segregation Principle

Dependency Inversion Principle

---

# Architecture

Every module shall follow

Clean Architecture

DDD

CQRS

Repository Pattern

Unit Of Work

Event Driven Architecture

Dependency Injection

---

# Naming

Namespaces

PascalCase

Classes

PascalCase

Interfaces

Prefix I

Methods

PascalCase

Properties

PascalCase

Private Fields

_camelCase

Parameters

camelCase

Variables

camelCase

Constants

UPPER_SNAKE_CASE

Enums

PascalCase

Enum Values

PascalCase

Database Tables

PascalCase

Database Columns

PascalCase

API Routes

kebab-case

Vue Components

PascalCase

---

# File Organization

One public class per file.

One Aggregate per folder.

One Feature per folder.

Maximum file length

500 lines

Recommended

300 lines

Maximum method length

50 lines

Recommended

30 lines

---

# Comments

Write comments only when business intent is unclear.

Do not explain obvious code.

Prefer expressive naming over comments.

Do not leave commented-out code.

---

# Error Handling

Never swallow exceptions.

Never use empty catch blocks.

Throw domain-specific exceptions.

Return meaningful validation messages.

Log unexpected exceptions.

---

# Null Handling

Nullable Reference Types enabled.

Never suppress nullable warnings.

Always validate external input.

Prefer guard clauses.

---

# Async

Use async/await.

Never block async code.

Avoid Task.Result.

Avoid Task.Wait().

Support cancellation tokens.

---

# Dependency Injection

Never instantiate services directly.

Always inject dependencies.

Prefer constructor injection.

Avoid service locator pattern.

---

# Logging

Log

Errors

Warnings

Business Events

Security Events

Performance Metrics

Never log

Passwords

Tokens

Sensitive Personal Data

---

# Validation

Business validation belongs to Domain.

Input validation belongs to Application.

API validation belongs to Controllers.

Never duplicate validation.

---

# Business Logic

Business rules belong only to Domain Layer.

Controllers must not contain business logic.

Repositories must not contain business logic.

DTOs must not contain business logic.

---

# Repository

Repositories only access persistence.

Repositories never implement business rules.

Repositories return Aggregates.

Repositories never expose EF Core entities.

---

# Entity Framework

Use Fluent Configuration.

Never use Data Annotations.

Use Migrations.

Disable Lazy Loading.

Use Explicit Loading when necessary.

---

# API

RESTful design.

Consistent response format.

Use ProblemDetails for errors.

Support pagination.

Support filtering.

Support sorting.

Support versioning.

---

# Frontend

Vue 3 Composition API.

TypeScript required.

Pinia for state management.

Reusable components.

Responsive layout.

Accessibility support.

No inline styles.

---

# Security

Validate every request.

Authorize every operation.

Use least privilege.

Never trust client input.

Escape output.

Protect against OWASP Top 10.

---

# Testing

Every feature requires

Unit Tests

Integration Tests

Permission Tests

Workflow Tests

Rule Engine Tests

Minimum Coverage

90%

---

# Performance

Avoid N+1 queries.

Use indexes.

Use pagination.

Cache read-heavy data.

Optimize large datasets.

Measure before optimizing.

---

# Localization

No hardcoded text.

All UI strings in resource files.

Support Traditional Chinese.

Support English.

---

# AI Generation Rules

Claude Code shall

Generate readable code.

Never generate duplicate code.

Prefer composition over inheritance.

Prefer explicit code over magic.

Never bypass architecture.

Never bypass standards.

Always run formatter before completion.

Always verify Definition Of Done before marking a task complete.