# Enterprise ERP Definition of Done

Version: 1.0

Priority: Highest

Status: Active

This document defines the minimum completion requirements for every ERP module, feature, entity, API and page.

No task may be marked as completed unless every applicable checklist item has passed.

This document overrides all AI assumptions regarding task completion.

---

# General Rules

Done does not mean

- Code Compiles
- API Works
- UI Displays

Done means

- Business Requirement Complete
- Architecture Complete
- Security Complete
- Testing Complete
- Documentation Complete
- Review Complete

---

# Module Definition Of Done

Every module must include

Domain Layer

Application Layer

Infrastructure Layer

Presentation Layer

Database Layer

Integration Layer

Configuration Layer

Documentation

Testing

Deployment

---

# Domain Layer

Completed

Aggregate Root

Entities

Value Objects

Domain Events

Repository Interfaces

Specifications

Factories

Business Rules

Validation

Status Management

State Transition

Concurrency

Audit Fields

Soft Delete

---

# Application Layer

Completed

Commands

Queries

Handlers

DTO

Validators

Authorization

Application Services

Transactions

Pipeline Behaviors

---

# Infrastructure Layer

Completed

Repository Implementation

EF Core Configuration

Migration

Database Indexes

Cache

Background Jobs

Queue Publisher

Queue Consumer

Storage Provider

Logging

Monitoring

Configuration

---

# API Layer

Completed

REST API

Swagger

OpenAPI

Request DTO

Response DTO

Problem Details

Authentication

Authorization

Rate Limiting

API Versioning

Pagination

Filtering

Sorting

Search

---

# Frontend

Completed

List Page

Detail Page

Create Dialog

Edit Dialog

Delete Confirmation

Search

Filter

Sorting

Pagination

Responsive Layout

Dark Mode Support

Accessibility

Localization

Permission Guard

Loading State

Empty State

Error State

---

# Dashboard

Completed

Summary Cards

Charts

KPIs

Pending Tasks

Recent Activities

Statistics

Quick Actions

Permission Control

---

# Reports

Completed

Summary Report

Detail Report

Excel Export

PDF Export

CSV Export

Print Layout

Grouping

Filtering

Drill Down

---

# Workflow

Completed

Workflow Integration

Approval

History

Timeline

Status Transition

Notification

Escalation

---

# Rule Engine

Completed

Rule Integration

Rule Validation

Decision Engine

Runtime Evaluation

Audit

Version Support

---

# Metadata

Completed

Configuration

Document Type

Number Sequence

Workflow Configuration

Localization

Permission

Feature Toggle

---

# Security

Completed

Authentication

Authorization

Permission Validation

Input Validation

Output Encoding

CSRF Protection

SQL Injection Prevention

XSS Prevention

Sensitive Data Protection

Secrets Management

OWASP Top 10 Review

---

# Database

Completed

Migration

Indexes

Constraints

Foreign Keys

Unique Constraints

Soft Delete

Concurrency Token

Seed Data

Performance Review

---

# Performance

Completed

API Response < 500ms

Database Query Optimized

Indexes Verified

Caching Applied

Large Dataset Tested

Concurrent User Tested

---

# Logging

Completed

Business Log

Audit Log

Error Log

Performance Log

Security Log

---

# Notification

Completed

Email

System Notification

Webhook

Queue

Retry

Failure Handling

---

# Localization

Completed

Traditional Chinese

English

Resource Files

Date Format

Number Format

Currency Format

Timezone

---

# Import / Export

Completed

Excel Import

Excel Export

CSV Import

CSV Export

Validation Report

Error Report

Duplicate Detection

---

# Testing

Completed

Unit Tests

Integration Tests

API Tests

Permission Tests

Workflow Tests

Rule Tests

Performance Tests

Regression Tests

Coverage >= 90%

---

# Documentation

Completed

Architecture

API

Database

Module Guide

Developer Guide

Release Notes

Known Limitations

---

# Code Quality

Completed

Build Success

No Warning

No TODO

No FIXME

No Stub

No Placeholder

No Dead Code

Naming Standard Passed

Formatting Passed

---

# AI Self Review

Before marking Done

Claude Code shall verify

Architecture

DDD

CQRS

Module Boundary

Business Rules

Workflow

Metadata

Rule Engine

Permission

Localization

Performance

Security

Testing

Documentation

Definition Of Done

If any check fails

Task Status = In Progress

Never Completed.

---

# Completion

Only after every applicable item is completed

Status

Completed

Otherwise

Status

In Progress