# Documentation Map - Vacation Allocation Pilot Project

Last Updated: November 12, 2025
Language: English
Version: 2.3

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
| [LEADERSHIP_PLAYBOOK.md](../executive/LEADERSHIP_PLAYBOOK.md) | **Comprehensive project methodology from problem analysis to production-ready solution** | Engineering Leaders, Project Managers, Senior Developers transitioning to leadership roles |

---

## 🏗️ Architecture Documentation

Location: `/docs/en/architecture/`

| Document | Description | Key Topics |
|----------|-------------|------------|
| [OVERVIEW.md](../architecture/OVERVIEW.md) | Complete system architecture | Concurrency control, Locking strategy, Data model, Design patterns |
| [STACK_EVOLUTION.md](../architecture/STACK_EVOLUTION.md) | Technology stack evolution and Tech Lead decision-making | MEAN→TypeScript→.NET progression, Team maturation, ROI analysis |
| [PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md) | Problems found in Pilot-0 and solutions | Race conditions, Idempotency, Atomicity, Audit trail |
| [PARALLELISM_VS_CONCURRENCY.md](../architecture/PARALLELISM_VS_CONCURRENCY.md) | Clarifies .NET parallelism vs Node concurrency | ThreadPool, Event loop, Hardware utilization |
| [PURE_FUNCTIONAL_ARCHITECTURE.md](../architecture/PURE_FUNCTIONAL_ARCHITECTURE.md) | Pure functional architecture with LanguageExt (.NET) | Functional Core/Imperative Shell, Railway-oriented programming, Decorator pattern |
| [FUNCTIONAL_TESTING_ADVANCED.md](../architecture/FUNCTIONAL_TESTING_ADVANCED.md) | Advanced functional testing techniques (.NET) | Mutation testing, Snapshot testing, Integration benchmarks, Property-based testing |
| [DECORATOR_PATTERN.md](../architecture/DECORATOR_PATTERN.md) | Decorator pattern implementation (.NET) | 11 decorators for cross-cutting concerns, Dependency injection with Scrutor |
| [CQRS_PATTERN.md](../architecture/CQRS_PATTERN.md) | CQRS pattern implementation (.NET) | Command/Query separation, Handlers, Validation pipeline |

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

Covers comprehensive testing methodologies:

- **Unit Testing** - 55 tests covering core business logic
- **Integration Testing** - 30 tests for API endpoints and database operations
- **Decorator Testing** - 55 tests for cross-cutting concerns
- **Contract Testing** - 8 tests ensuring interface compliance
- **Property-Based Testing** - FsCheck for universal properties validation
- **Snapshot Testing** - Verify for regression detection
- **Mutation Testing** - Stryker.NET for test effectiveness (90%+ mutation score)
- **Performance Benchmarking** - BenchmarkDotNet for micro-benchmarks
- **Load Testing** - Artillery for stress testing

**Total: 258 passing tests with 84.1% code coverage in piloto-Net**

### Performance Testing Guide

File: [performance-testing.md](../guides/performance-testing.md)

### HTTP/3 Implementation Guide

File: [HTTP3_IMPLEMENTATION.md](../guides/HTTP3_IMPLEMENTATION.md)

### Onboarding Tour

File: [ONBOARDING_TOUR.md](../guides/ONBOARDING_TOUR.md)

### Security in CI Guide

File: [SECURITY_CI.md](../guides/SECURITY_CI.md)

### Advanced LanguageExt Guide

File: [LANGUAGEEXT_ADVANCED.md](../guides/LANGUAGEEXT_ADVANCED.md)

Covers: Either, Option, Try, Validation, Railway-oriented programming, TryAsync, Eff, Reader monad, Memoization

### Dependency Injection with Scrutor

File: [DEPENDENCY_INJECTION_SCRUTOR.md](../guides/DEPENDENCY_INJECTION_SCRUTOR.md)

Covers: Automatic decorator registration, Assembly scanning, Decorator ordering, Migration from manual DI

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

1. [LEADERSHIP_PLAYBOOK.md](../executive/LEADERSHIP_PLAYBOOK.md) - **Complete project methodology, decision-making process, and technical governance** (50+ pages)
2. [EXECUTIVE_SUMMARY.md](../executive/EXECUTIVE_SUMMARY.md) - High-level overview
3. [architecture/STACK_EVOLUTION.md](../architecture/STACK_EVOLUTION.md) - Technology stack evolution and Tech Lead decision-making
4. [architecture/OVERVIEW.md](../architecture/OVERVIEW.md) - Complete architecture
5. [architecture/PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md) - Design decisions
6. [architecture/PARALLELISM_VS_CONCURRENCY.md](../architecture/PARALLELISM_VS_CONCURRENCY.md) - Parallelism vs Concurrency
7. [benchmarks/PERFORMANCE_RESULTS.md](../benchmarks/PERFORMANCE_RESULTS.md) - Performance analysis

### For Decision Makers

Start here:

1. [EXECUTIVE_SUMMARY.md](../executive/EXECUTIVE_SUMMARY.md) - Business context
2. [benchmarks/PERFORMANCE_RESULTS.md](../benchmarks/PERFORMANCE_RESULTS.md) - Test results
3. [README.md](../README.md) - Technology comparison

---

## 🎯 Advanced Architecture Topics (.NET Pilot)

The .NET pilot demonstrates enterprise-grade architectural patterns:

### CQRS (Command Query Responsibility Segregation)

- Primary: [architecture/CQRS_PATTERN.md](../architecture/CQRS_PATTERN.md)
- Implementation: Clear separation of read/write operations
- Benefits: Better maintainability, scalability, testability

### Functional Programming with LanguageExt

- Primary: [architecture/PURE_FUNCTIONAL_ARCHITECTURE.md](../architecture/PURE_FUNCTIONAL_ARCHITECTURE.md)
- Guide: [guides/LANGUAGEEXT_ADVANCED.md](../guides/LANGUAGEEXT_ADVANCED.md)
- Patterns: Railway-oriented programming, Either<Error, T>, pure functions
- Benefits: Explicit error handling, easier reasoning, no side effects

### Decorator Pattern with Scrutor

- Primary: [architecture/DECORATOR_PATTERN.md](../architecture/DECORATOR_PATTERN.md)
- Guide: [guides/DEPENDENCY_INJECTION_SCRUTOR.md](../guides/DEPENDENCY_INJECTION_SCRUTOR.md)
- Implementation: 11 decorators for cross-cutting concerns
- Benefits: Minimal code duplication, easy to add/remove behaviors

### Advanced Testing Methodologies

- Primary: [architecture/FUNCTIONAL_TESTING_ADVANCED.md](../architecture/FUNCTIONAL_TESTING_ADVANCED.md)
- Guide: [guides/TESTING.md](../guides/TESTING.md)
- Techniques: Property-based (FsCheck), Mutation (Stryker.NET), Snapshot (Verify)
- Metrics: 258 tests, 84.1% coverage, 90%+ mutation score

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
