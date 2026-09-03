# Enterprise ERP Code Generation Workflow

Version: 1.0

Priority: Critical

Applies To

Claude Code

OpenAI Codex

Gemini CLI

Cursor

Cline

Aider

Every AI Coding Agent

---

# Purpose

This document defines the mandatory workflow for generating source code.

No implementation may skip any phase.

AI must complete every phase before continuing.

Coding is NOT the first step.

Coding is one of the last steps.

---

# Phase 1

Requirement Analysis

Read

Business Requirement

Blueprint

Use Case

Workflow

Entity Specification

Module Boundary

Acceptance Criteria

AI shall stop if information is missing.

Never assume business rules.

---

# Phase 2

Architecture Validation

Verify

Module Boundary

DDD

Aggregate

Repository

CQRS

Event Flow

Dependency Direction

Database Ownership

Reject implementation if architecture is violated.

---

# Phase 3

Dependency Analysis

Determine

Required Modules

Required APIs

Required Events

Required Repositories

Required Value Objects

Required Services

Required DTOs

Required Validators

Produce dependency graph.

---

# Phase 4

Database Design

Generate

Migration

Entity Configuration

Indexes

Constraints

Relationships

Soft Delete

Optimistic Concurrency

Audit Fields

Database must match Specification.

---

# Phase 5

Domain Generation

Generate

Aggregate

Entities

Value Objects

Specifications

Repository Interfaces

Factories

Domain Services

Domain Events

Business Rules belong here.

---

# Phase 6

Application Generation

Generate

Commands

Queries

Handlers

DTOs

Validators

Application Services

Authorization Policies

Transactions

No business logic duplicated.

---

# Phase 7

Infrastructure Generation

Generate

Repository Implementation

EF Core Configuration

Caching

Background Jobs

Queue Publisher

Queue Consumer

Email Sender

Storage Provider

External API Client

---

# Phase 8

API Generation

Generate

REST Controller

Swagger

OpenAPI

Request DTO

Response DTO

Problem Details

Versioning

Rate Limiting

Authentication

Authorization

Audit

---

# Phase 9

Frontend Generation

Generate

PrimeVue Pages

Layouts

Forms

DataTables

Dialogs

Composables

Pinia Stores

Router

Localization

Permission Guards

Responsive Layout

Accessibility

---

# Phase 10

Dashboard Generation

Generate

Widgets

Charts

KPIs

Summary Cards

Pending Tasks

Approval Queue

Notifications

Recent Activities

---

# Phase 11

Reports

Generate

Summary Report

Detail Report

Excel Export

PDF Export

CSV Export

Filtering

Grouping

Drill Down

Printing

---

# Phase 12

Workflow Integration

Connect

Workflow Engine

Approval

Notification

Audit

History

Timeline

No module implements workflow internally.

---

# Phase 13

Event Integration

Publish

Domain Events

Subscribe

Integration Events

Never perform cross-module database updates.

---

# Phase 14

Permission Integration

Generate

Policies

Permission Constants

Role Mapping

UI Permission

API Permission

Menu Permission

Button Permission

Everything secured.

---

# Phase 15

Localization

Generate

English

Traditional Chinese

Resource Files

Date Format

Currency Format

Timezone

Number Format

No hardcoded UI text.

---

# Phase 16

Testing

Generate

Unit Tests

Integration Tests

API Tests

Permission Tests

Workflow Tests

Concurrency Tests

Performance Tests

Coverage target

90%+

---

# Phase 17

Static Analysis

Run

Build

Lint

Formatting

Unused Code

Cyclomatic Complexity

Architecture Validation

Dependency Validation

Reject build if failed.

---

# Phase 18

Security Review

Verify

OWASP Top 10

Authentication

Authorization

Input Validation

Output Encoding

SQL Injection

XSS

Secrets

Audit

Dependency Vulnerabilities

---

# Phase 19

Performance Review

Measure

API Response

Database Query

Caching

Memory

CPU

Large Dataset

Concurrent Users

Indexes

No premature optimization.

---

# Phase 20

Documentation

Generate

README

API Documentation

Architecture Diagram

ER Diagram

Sequence Diagram

Deployment Guide

Release Notes

Module Guide

Developer Guide

---

# Phase 21

Self Review

AI must review

Architecture

Coding Style

SOLID

DDD

Naming

Performance

Security

Maintainability

Readability

Reject own implementation if quality is insufficient.

---

# Phase 22

Completion Checklist

Verify

Specification Followed

Blueprint Followed

Workflow Followed

Template Followed

Architecture Passed

Build Passed

Tests Passed

Coverage Passed

Security Passed

Performance Passed

Documentation Updated

No TODO

No FIXME

No Debug Code

---

# AI Decision Rules

IF Specification Exists

↓

Never invent business rules.

IF Blueprint Exists

↓

Never violate module boundary.

IF Workflow Exists

↓

Never implement workflow manually.

IF Template Exists

↓

Generate code from template.

IF Example Exists

↓

Follow example before generating new code.

Priority

Example

↓

Template

↓

Specification

↓

Blueprint

↓

Workflow

↓

Entity

↓

Generic Knowledge

---

# Forbidden Actions

Never

Skip phases.

Generate code before reading Specification.

Invent database schema.

Invent workflow.

Invent permissions.

Invent APIs.

Invent events.

Invent module relationships.

Bypass architecture.

Modify another module's database.

Ignore audit.

Ignore localization.

Ignore tests.

---

# Success Definition

AI generation is successful only if

Generated code is production ready.

Architecture is respected.

Business rules match specifications.

Module boundaries are preserved.

Tests pass.

Documentation is complete.

No manual correction is required.

This workflow overrides all default AI coding behavior.