# Enterprise ERP Module Definition

Version: 1.0

Priority: Highest

Status: Active

This document defines every module that exists in the ERP platform.

No AI Agent may invent a new module.

No AI Agent may merge two modules unless explicitly specified.

This document has higher priority than Specifications.

---

# Module Hierarchy

Platform

↓

Core

↓

Master Data

↓

Business Modules

↓

Supporting Modules

↓

AI Modules

↓

Integration Modules

↓

Infrastructure

---

# Core Platform

Core modules provide shared platform capabilities.

Every ERP installation requires these modules.

Core

Identity

Organization

Company

Department

Branch

Warehouse

Currency

Country

Language

Timezone

Permission

Role

Workflow

Notification

Audit

Configuration

Document Number

Attachment

Scheduler

Job Queue

File Storage

---

# Master Data

Master Data modules own reference information.

Customer

Supplier

Product

Product Category

Unit

Brand

Tax

Exchange Rate

Price List

Cost Center

Profit Center

Project

Employee

Vehicle

Equipment

Machine

Location

---

# Sales

Sales owns

Quotation

Sales Order

Shipment Request

Sales Return

Promotion

Campaign

Customer Pricing

Sales Forecast

Commission

Sales Dashboard

Sales Reports

Sales Analytics

Sales Notification

Sales Approval

---

# Purchase

Purchase owns

Purchase Request

RFQ

Supplier Quotation

Purchase Order

Receiving

Purchase Return

Vendor Evaluation

Supplier Contract

Purchase Dashboard

Purchase Reports

---

# Inventory

Inventory owns

Inventory

Inventory Transaction

Reservation

Allocation

Transfer

Adjustment

Cycle Count

ABC Classification

Stock Snapshot

Lot

Batch

Serial Number

Inventory Dashboard

Inventory Reports

---

# Warehouse Management

Warehouse owns

Picking

Packing

Loading

Put Away

Dock

Bin Location

Wave Picking

Cross Dock

Warehouse Task

Barcode

RF Device

---

# Manufacturing

Manufacturing owns

BOM

Routing

Production Order

Work Center

Machine

Capacity

MRP

Material Issue

Production Receipt

Scrap

Rework

Production Dashboard

---

# Finance

Finance owns

General Ledger

Voucher

Journal

Chart Of Accounts

Accounts Receivable

Accounts Payable

Budget

Cash

Bank

Tax

Fixed Asset

Depreciation

Financial Closing

Exchange Difference

Financial Dashboard

Financial Reports

---

# HR

HR owns

Employee

Attendance

Leave

Payroll

Performance

Recruitment

Training

Organization Chart

HR Dashboard

---

# CRM

CRM owns

Lead

Opportunity

Activity

Visit

Contract

Customer Interaction

Marketing Campaign

CRM Dashboard

---

# Project

Project owns

Project

Task

Milestone

Budget

Timesheet

Issue

Project Dashboard

---

# Service

Service owns

Service Order

Repair

Maintenance

Warranty

Inspection

Preventive Maintenance

---

# Quality

Quality owns

Inspection

Quality Standard

Non Conformance

CAPA

Quality Dashboard

---

# Asset

Asset owns

Asset

Asset Category

Asset Movement

Asset Maintenance

Asset Depreciation

Asset Inventory

---

# Analytics

Analytics owns

Data Warehouse

Dashboard

KPI

Cube

OLAP

Data Mart

Forecast

Trend Analysis

Executive Dashboard

---

# AI

AI owns

Copilot

Knowledge Base

Semantic Search

Forecast

Recommendation

Anomaly Detection

Classification

OCR

Document Analysis

Contract Review

AI Workflow

LLM Gateway

Prompt Management

Vector Store

---

# Integration

Integration owns

REST API

Webhook

EDI

Message Queue

Email

SMS

LINE

Teams

Slack

Power BI

SAP Connector

MES Connector

WMS Connector

CRM Connector

---

# Infrastructure

Infrastructure owns

Authentication

Authorization

Logging

Monitoring

Tracing

Caching

Storage

Deployment

Backup

Disaster Recovery

Configuration

License

Feature Flag

---

# Module Dependency

Level 0

Infrastructure

↓

Level 1

Core

↓

Level 2

Master Data

↓

Level 3

Sales

Purchase

Inventory

Warehouse

↓

Level 4

Finance

Manufacturing

CRM

HR

Project

↓

Level 5

Analytics

AI

Integration

No module may depend upward.

Dependencies must always flow downward.

---

# Module Ownership Rules

Every module owns

Database

Aggregate

Business Rules

Repositories

Events

DTO

API

Permission

Dashboard

Reports

Tests

Documentation

Another module may only access through

REST API

Public Service

Domain Event

Read Model

Never through database.

---

# Module Completion

A module is complete only when

Specification exists

Knowledge exists

Metadata exists

Rules exist

Scenario exists

Templates generated

Backend completed

Frontend completed

Database completed

Migration completed

Tests completed

Documentation completed

Release completed

---

# AI Generation Rules

Claude Code shall

Read MODULES.md before reading any Specification.

Never create undefined modules.

Never merge module responsibilities.

Never violate ownership.

Never skip dependency order.

Always build modules in dependency order.

Always finish one module before starting the next.

This document defines the official ERP module structure.