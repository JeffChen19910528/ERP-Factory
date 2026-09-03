# Enterprise ERP Product Definition

Version: 1.0

Status: Active

Priority: Highest

This document is the highest-level product definition for the ERP platform.

Every AI Agent must read this document before generating any code.

If any lower-level document conflicts with this document, this document takes precedence.

---

# Product Vision

Build a commercial-grade Enterprise Resource Planning (ERP) platform suitable for medium and large enterprises.

The system must be production-ready.

The system must support long-term maintenance.

The system must support continuous feature evolution.

The system must never be generated as a demonstration project.

Every generated module must satisfy commercial software quality.

---

# Product Objectives

Primary Objectives

✓ Enterprise Architecture

✓ Domain Driven Design

✓ Clean Architecture

✓ Modular Design

✓ Multi Tenant

✓ Multi Company

✓ Plugin Architecture

✓ Event Driven Architecture

✓ AI Native

✓ Cloud Native

✓ Production Ready

---

# Supported Deployment

The product must support

On-Premises

Private Cloud

Public Cloud

Hybrid Cloud

Docker

Kubernetes

Windows Server

Linux

Azure

AWS

GCP

---

# Target Customers

Medium Enterprise

Large Enterprise

Manufacturing

Trading

Retail

Healthcare

Government

Education

Logistics

Finance

Construction

Technology

---

# Product Position

The product should be comparable to

Microsoft Dynamics 365

SAP Business One

Oracle NetSuite

Odoo Enterprise

Infor CloudSuite

Epicor

Acumatica

The goal is not to copy any ERP.

The goal is to provide enterprise-grade architecture.

---

# Core Principles

Configuration before Customization

Metadata before Hardcoding

Rule Engine before If Statement

Workflow before Business Logic

Plugin before Modification

Events before Direct Dependency

Composition before Inheritance

Domain before Infrastructure

Business before Technology

Automation before Manual Operation

---

# Development Principles

Every feature must be

Maintainable

Extensible

Testable

Secure

Observable

Configurable

Localized

Auditable

Performant

Documented

---

# Product Architecture

Presentation

↓

Application

↓

Domain

↓

Infrastructure

↓

Database

External systems communicate through

REST API

Message Queue

WebHook

Public API

No direct database integration.

---

# Technology Stack

Backend

ASP.NET Core (.NET 9)

Language

C#

ORM

Entity Framework Core

Database

SQL Server

Frontend

Vue 3

TypeScript

PrimeVue

TailwindCSS

Authentication

OpenID Connect

OAuth2

JWT

Cache

Redis

Queue

RabbitMQ

Storage

MinIO

Logging

Serilog

Monitoring

Prometheus

Grafana

Tracing

OpenTelemetry

Container

Docker

Orchestration

Kubernetes

CI/CD

GitHub Actions

IaC

Terraform

---

# Product Modules

Core

Identity

Organization

Company

Department

Warehouse

Currency

Language

Permission

Role

Workflow

Notification

Audit

Configuration

Document Number

Business Modules

CRM

Sales

Purchase

Inventory

Warehouse Management

Manufacturing

MRP

Finance

Accounting

Budget

Asset

Project

HR

Payroll

Quality

Maintenance

Service

POS

E-Commerce

Analytics

AI

Knowledge

Prediction

Recommendation

Forecast

Semantic Search

Copilot

---

# Product Lifecycle

Planning

↓

Analysis

↓

Architecture

↓

Specification

↓

Development

↓

Testing

↓

Review

↓

Deployment

↓

Monitoring

↓

Continuous Improvement

AI must follow this lifecycle.

---

# Development Order

Phase 1

Core Platform

Identity

Permission

Company

Organization

Workflow

Notification

Audit

Configuration

Phase 2

Master Data

Customer

Supplier

Product

Warehouse

Currency

Tax

Unit

Price List

Phase 3

Sales

Purchase

Inventory

Phase 4

Finance

Accounting

Asset

Budget

Phase 5

Manufacturing

MRP

Quality

Maintenance

Phase 6

HR

Payroll

Project

Service

Phase 7

AI

Analytics

Forecast

Recommendation

Knowledge

AI Agents must never skip phases.

---

# Definition of Completion

A module is complete only if it contains

Database

Migration

Aggregate

Entities

Repositories

CQRS

REST API

Swagger

Authorization

Validation

Workflow Integration

Notification

Audit

Localization

Frontend

Dashboard

Reports

Import

Export

Unit Tests

Integration Tests

Performance Review

Documentation

Release Notes

No TODO

No FIXME

No Stub

No Placeholder

---

# AI Development Rules

Before generating code

AI must

Read PRODUCT.md

↓

Read Architecture

↓

Read Standards

↓

Read Specification

↓

Read Knowledge

↓

Read Metadata

↓

Read Rules

↓

Read Scenarios

↓

Read Templates

↓

Read Examples

↓

Generate Implementation

↓

Execute Self Review

↓

Generate Missing Tests

↓

Update Documentation

Skipping any step is prohibited.

---

# Self Review Checklist

Before marking work complete

Verify

Architecture

DDD

CQRS

Module Boundary

Database

API

Security

Permission

Workflow

Audit

Performance

Localization

Testing

Documentation

Coding Standards

Definition Of Done

If any item fails, implementation is incomplete.

---

# Success Criteria

The generated ERP platform must

Compile successfully

Pass automated tests

Respect module boundaries

Support future extensions

Support plugins

Support multi-tenancy

Support enterprise deployment

Support commercial licensing

Support long-term maintenance

Support AI-assisted development

The final result must be suitable for commercial deployment rather than demonstration purposes.

This document is the product constitution.

Every AI Agent must obey it before any implementation.