# Documentation Map - Vacation Allocation Pilot Project

Last Updated: October 13, 2025
Language: English
Version: 2.1

This document provides a complete map of all available documentation for the Vacation Allocation Pilot Project.

---

## Quick Navigation

```mermaid
mindmap
  root((Documentation))
    Getting Started
      README
      Executive Summary
    Architecture
      System Overview
      Pilot-0 Problems
    Implementation Guides
      Deployment
      Testing
      Performance Testing
      HTTP/3 Setup
      Security CI
    Results & Benchmarks
      Performance Results
    Standards
      Code Documentation
      Observability
```

---

## 📚 Documentation Structure

### Root Level

| Document | Description | Audience |
|----------|-------------|----------|
| [README.md](../README.md) | Project overview and introduction | Everyone |
| [EXECUTIVE_SUMMARY.md](../executive/EXECUTIVE_SUMMARY.md) | High-level summary for decision makers | Executives, Managers |

---

## 🏗️ Architecture Documentation

Location: `/docs/en/architecture/`

| Document | Description | Key Topics |
|----------|-------------|------------|
| [OVERVIEW.md](../architecture/OVERVIEW.md) | Complete system architecture | Concurrency control, Locking strategy, Data model, Design patterns |
| [STACK_EVOLUTION.md](../architecture/STACK_EVOLUTION.md) | Technology stack evolution and Tech Lead decision-making | MEAN→TypeScript→.NET progression, Team maturation, ROI analysis |
| [PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md) | Problems found in Pilot-0 and solutions | Race conditions, Idempotency, Atomicity, Audit trail |
| [PARALLELISM_VS_CONCURRENCY.md](../architecture/PARALLELISM_VS_CONCURRENCY.md) | Clarifies .NET parallelism vs Node concurrency | ThreadPool, Event loop, Hardware utilization |

What you'll learn:

- How pessimistic locking prevents race conditions
- Why idempotency is critical for network reliability
- Two-phase commit pattern for week allocations
- Complete data model and state machines

Diagrams included:

- System component architecture
- Sequence diagrams for allocation flows
- State machines for slot status
- Deployment architecture
- Error handling flows

---

## 🚀 Implementation Guides

Location: `/docs/en/guides/`

### Deployment Guide

File: [DEPLOYMENT.md](../guides/DEPLOYMENT.md)

### Testing Guide

File: [TESTING.md](../guides/TESTING.md)

### Performance Testing Guide

File: [performance-testing.md](../guides/performance-testing.md)

### HTTP/3 Implementation Guide

File: [HTTP3_IMPLEMENTATION.md](../guides/HTTP3_IMPLEMENTATION.md)

### Security in CI Guide

File: [SECURITY_CI.md](../guides/SECURITY_CI.md)

---

## 📈 Benchmarks & Results

Location: `/docs/en/benchmarks/`

### Performance Results

File: [benchmarks/PERFORMANCE_RESULTS.md](../benchmarks/PERFORMANCE_RESULTS.md)

---

## 📖 Standards & Best Practices

### Code Documentation Standards

File: [standards/CODE_DOCUMENTATION_STANDARDS.md](../standards/CODE_DOCUMENTATION_STANDARDS.md)

### Observability Guide

File: [observability/overview.md](../observability/overview.md)

---

## 🗂️ By User Role

### For Developers

Start here:

1. [README.md](../README.md) - Project overview
2. [architecture/OVERVIEW.md](../architecture/OVERVIEW.md) - System design
3. [standards/CODE_DOCUMENTATION_STANDARDS.md](../standards/CODE_DOCUMENTATION_STANDARDS.md) - Coding standards
4. [guides/DEPLOYMENT.md](../guides/DEPLOYMENT.md) - Local setup
5. [guides/TESTING.md](../guides/TESTING.md) - Running tests

Advanced topics:

- [architecture/PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md) - Lessons learned
- [guides/HTTP3_IMPLEMENTATION.md](../guides/HTTP3_IMPLEMENTATION.md) - HTTP/3 deep dive
- [guides/performance-testing.md](../guides/performance-testing.md) - Performance optimization

### For DevOps/SRE

Start here:

1. [guides/DEPLOYMENT.md](../guides/DEPLOYMENT.md) - Deployment procedures
2. [observability/overview.md](../observability/overview.md) - Monitoring setup
3. [guides/performance-testing.md](../guides/performance-testing.md) - Performance baselines

Key references:

- Environment variables (guides/DEPLOYMENT.md)
- Health check endpoints (guides/DEPLOYMENT.md)
- Metrics endpoints (observability/overview.md)
- Docker compose configurations (in pilot directories)

### For Architects & Tech Leads

Start here:

1. [EXECUTIVE_SUMMARY.md](../executive/EXECUTIVE_SUMMARY.md) - High-level overview
2. [architecture/STACK_EVOLUTION.md](../architecture/STACK_EVOLUTION.md) - **Technology stack evolution and Tech Lead decision-making**
3. [architecture/OVERVIEW.md](../architecture/OVERVIEW.md) - Complete architecture
4. [architecture/PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md) - Design decisions
5. [architecture/PARALLELISM_VS_CONCURRENCY.md](../architecture/PARALLELISM_VS_CONCURRENCY.md) - Parallelism vs Concurrency
6. [benchmarks/PERFORMANCE_RESULTS.md](../benchmarks/PERFORMANCE_RESULTS.md) - Performance analysis

### For Decision Makers

Start here:

1. [EXECUTIVE_SUMMARY.md](../executive/EXECUTIVE_SUMMARY.md) - Business context
2. [benchmarks/PERFORMANCE_RESULTS.md](../benchmarks/PERFORMANCE_RESULTS.md) - Test results
3. [README.md](../README.md) - Technology comparison

---

## 🔎 By Topic

### Concurrency Control

- Primary: [architecture/OVERVIEW.md](../architecture/OVERVIEW.md) - Database Locking Strategy
- Deep Dive: [architecture/PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md) - Race Conditions
- Validation: [benchmarks/PERFORMANCE_RESULTS.md](../benchmarks/PERFORMANCE_RESULTS.md)

### Parallelism vs Concurrency

- Comparison: [architecture/PARALLELISM_VS_CONCURRENCY.md](../architecture/PARALLELISM_VS_CONCURRENCY.md)
- Observability: [observability/overview.md](../observability/overview.md)

### Idempotency

- Primary: [architecture/OVERVIEW.md](../architecture/OVERVIEW.md)
- Deep Dive: [architecture/PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md)
- Validation: [benchmarks/PERFORMANCE_RESULTS.md](../benchmarks/PERFORMANCE_RESULTS.md)

### Week Allocations

- Primary: [architecture/OVERVIEW.md](../architecture/OVERVIEW.md)
- Deep Dive: [architecture/PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md)
- Validation: [benchmarks/PERFORMANCE_RESULTS.md](../benchmarks/PERFORMANCE_RESULTS.md)

### Performance Optimization

- Primary: [guides/performance-testing.md](../guides/performance-testing.md)
- HTTP/3: [guides/HTTP3_IMPLEMENTATION.md](../guides/HTTP3_IMPLEMENTATION.md)
- Results: [benchmarks/PERFORMANCE_RESULTS.md](../benchmarks/PERFORMANCE_RESULTS.md)

---

## 🌐 Language Versions

| English | Spanish |
|---------|---------|
| `/docs/en/` | `/docs/es/` |

For the Spanish version of this map, see: [../../es/maps/MAPA_DOCUMENTACION.md](../../es/maps/MAPA_DOCUMENTACION.md)
