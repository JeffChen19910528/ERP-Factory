# Enterprise ERP Performance Standard

Version: 1.0

Priority: Highest

Status: Active

Framework

ASP.NET Core (.NET 9)

SQL Server 2022

Redis

RabbitMQ

This document defines the performance requirements for the ERP platform.

Every generated module must comply with these requirements.

Performance optimization shall never compromise correctness.

---

# Performance Principles

Correctness

↓

Reliability

↓

Maintainability

↓

Performance

Premature optimization is prohibited.

Measure before optimizing.

---

# API Performance

Simple Query

Target

<200ms

Business Query

Target

<500ms

Dashboard

Target

<2s

Export

Target

<30s

Long-running operations must execute asynchronously.

---

# Database Performance

Every table requires

Primary Key

Indexes

Foreign Key Index

Tenant Index

Company Index

Status Index

Frequently searched columns indexed.

Avoid table scan.

Avoid SELECT *.

Avoid unnecessary joins.

---

# Query Optimization

Always use pagination.

Always project only required columns.

Avoid N+1 query.

Prefer compiled queries for hot paths.

Review execution plans.

---

# Caching

Use Redis for

Reference Data

Metadata

Permissions

Menus

Configuration

Exchange Rates

Price Lists

Cache invalidation required.

Cache expiration configurable.

---

# Background Processing

Use RabbitMQ or Background Service for

Email

Notification

Import

Export

Report Generation

Workflow

AI Processing

OCR

Document Analysis

Long-running tasks must not block HTTP requests.

---

# Frontend Performance

Lazy Load Pages

Lazy Load Components

Virtual Scroll

Debounced Search

Image Compression

Tree Shaking

Code Splitting

Bundle Optimization

---

# Dashboard

Dashboard must load within

2 Seconds

Charts loaded asynchronously.

Widgets independently refreshable.

---

# Import

Support

100,000+ records

Chunk Processing

Resume

Error Report

Validation Report

Rollback configurable.

---

# Export

Support

Streaming

Excel

CSV

PDF

Large dataset export must not consume excessive memory.

---

# Concurrent Users

Minimum Target

500 Concurrent Users

Recommended Target

2,000 Concurrent Users

Architecture must support horizontal scaling.

---

# Memory

Avoid unnecessary allocations.

Dispose unmanaged resources.

Use pooled objects when appropriate.

No memory leaks.

---

# Logging

Business Log

Async

Audit Log

Async

Performance Log

Async

Avoid synchronous disk writes.

---

# File Storage

Large files stored outside application server.

Use object storage.

Streaming upload/download required.

---

# Monitoring

Enable

OpenTelemetry

Prometheus Metrics

Health Check

Application Metrics

Database Metrics

Queue Metrics

---

# Health Check

Application

Database

Redis

RabbitMQ

Storage

External API

Health endpoint required.

---

# Load Testing

Every major module shall include

API Load Test

Database Load Test

Import Test

Export Test

Dashboard Test

Concurrent User Test

---

# Performance Budget

API

<500ms

Dashboard

<2s

Login

<1s

Page Navigation

<1s

Search

<300ms

Import

100,000 rows <10min

Export

100,000 rows <5min

---

# AI Generation Rules

Claude Code shall

Generate asynchronous operations.

Generate pagination.

Generate caching.

Generate optimized EF Core queries.

Generate indexes.

Generate background jobs.

Generate health checks.

Generate performance metrics.

Generate load tests.

Never generate blocking long-running APIs.

Never generate N+1 queries.

Always consider scalability.

Performance validation is mandatory before task completion.