# Architecture Decision Records (ADR)

This directory contains Architecture Decision Records (ADRs) for the Vacation Allocation Pilot Project.

## What is an ADR?

An Architecture Decision Record (ADR) captures an important architectural decision made along with its context and consequences.

## ADR Format

Each ADR follows this structure:

- **Title**: Short present tense imperative phrase
- **Status**: Proposed, Accepted, Deprecated, Superseded
- **Context**: What is the issue that we're seeing that is motivating this decision?
- **Decision**: What is the change that we're proposing and/or doing?
- **Consequences**: What becomes easier or more difficult to do because of this change?

## ADR Index (Chronological Order)

> **Note**: ADRs are numbered chronologically according to the decision timeline, not discovery order.

### Phase 1: Infrastructure Foundation (September 2024)

| ADR | Title | Status | Date | Scope |
|-----|-------|--------|------|-------|
| [ADR-001](001-docker-deployment.md) | Use Docker for Consistent Deployment | ✅ Accepted | 2024-09-10 | All Pilots |
| [ADR-002](002-observability-stack.md) | Observability Stack Selection | ✅ Accepted | 2024-09-15 | All Pilots |
| [ADR-003](003-api-contract-design.md) | RESTful API Contract Design | ✅ Accepted | 2024-09-20 | All Pilots |
| [ADR-004](004-3-tier-monolithic-architecture.md) | Adopt 3-Tier Monolithic Architecture | ✅ Accepted | 2024-09-25 | All Pilots |

### Phase 2: Core Patterns (September-October 2024)

| ADR | Title | Status | Date | Scope |
|-----|-------|--------|------|-------|
| [ADR-005](005-use-pessimistic-locking.md) | Use Pessimistic Locking for Concurrency Control | ✅ Accepted | 2024-10-01 | NodeJs, .NET |
| [ADR-006](006-implement-idempotency-pattern.md) | Implement Idempotency Pattern for Safe Retries | ✅ Accepted | 2024-10-05 | NodeJs, .NET |
| [ADR-007](007-two-phase-commit-for-weeks.md) | Use Two-Phase Commit for Week Allocations | ✅ Accepted | 2024-10-10 | NodeJs, .NET |
| [ADR-008](008-complete-audit-trail.md) | Implement Complete Audit Trail | ✅ Accepted | 2024-10-15 | NodeJs, .NET |

### Phase 3: Pilot-0 Baseline Implementation (September 2024)

| ADR | Title | Status | Date | Focus |
|-----|-------|--------|------|-------|
| [ADR-009](009-mongodb-for-pilot0.md) | MongoDB Selection for Pilot-0 | ✅ Accepted | 2024-09-01 | Database |
| [ADR-010](010-nodejs-platform-pilot0.md) | Node.js 18 Platform for Pilot-0 | ✅ Accepted | 2024-09-01 | Platform |
| [ADR-011](011-express-framework-nodejs.md) | Express Framework for Node.js Pilots | ✅ Accepted | 2024-09-05 | Web Framework |

### Phase 4: Pilot-NodeJs Modernization (November-December 2024)

| ADR | Title | Status | Date | Focus |
|-----|-------|--------|------|-------|
| [ADR-012](012-split-mysql-for-nodejs.md) | MySQL Selection for piloto-NodeJs | ✅ Accepted | 2024-11-10 | Database |
| [ADR-013](013-split-typeorm-for-nodejs.md) | TypeORM Selection for piloto-NodeJs | ✅ Accepted | 2024-12-05 | ORM |
| [ADR-014](014-react-frontend-shared.md) | React + Vite Frontend Framework | ✅ Accepted | 2024-11-25 | Frontend |
| [ADR-015](015-jest-testing-framework.md) | Jest Testing Framework for piloto-NodeJs | ✅ Accepted | 2024-12-01 | Testing |
| [ADR-016](016-testing-strategy-all-pilots.md) | Comprehensive Testing Strategy | ✅ Accepted | 2024-11-20 | Testing |

### Phase 5: Pilot-.NET Advanced Implementation (January-February 2025)

| ADR | Title | Status | Date | Focus |
|-----|-------|--------|------|-------|
| [ADR-017](017-dotnet10-csharp13-platform.md) | .NET 10 Preview + C# 13 Platform | ✅ Accepted | 2025-01-05 | Platform |
| [ADR-018](018-split-postgresql-for-dotnet.md) | PostgreSQL Selection for piloto-Net | ✅ Accepted | 2025-01-08 | Database |
| [ADR-019](019-minimal-apis-dotnet.md) | Minimal APIs for ASP.NET Core | ✅ Accepted | 2025-01-08 | Web Framework |
| [ADR-020](020-split-dapper-for-dotnet.md) | Dapper Micro-ORM for piloto-Net | ✅ Accepted | 2025-01-12 | ORM |
| [ADR-021](021-xunit-testing-framework-dotnet.md) | xUnit Testing Framework for piloto-Net | ✅ Accepted | 2025-01-15 | Testing |
| [ADR-022](022-http-files-api-testing.md) | .http Files for Manual API Testing | ✅ Accepted | 2025-01-20 | Development Tools |
| [ADR-023](023-adopt-cqrs-pattern.md) | CQRS Pattern for Command/Query Separation | ✅ Accepted | 2025-01-22 | Architecture |
| [ADR-024](024-decorator-pattern-cross-cutting.md) | Decorator Pattern for Cross-Cutting Concerns | ✅ Accepted | 2025-01-25 | Architecture |
| [ADR-025](025-blazor-wasm-dotnet.md) | Blazor WebAssembly Frontend for piloto-Net | ✅ Accepted | 2025-01-25 | Frontend |
| [ADR-026](026-scrutor-decorator-pattern.md) | Scrutor for Automatic Decorator Registration | ✅ Accepted | 2025-01-28 | Architecture |
| [ADR-027](027-fscheck-property-based-testing.md) | FsCheck for Property-Based Testing | ✅ Accepted | 2025-01-30 | Testing |
| [ADR-028](028-stryker-mutation-testing.md) | Stryker.NET for Mutation Testing | ✅ Accepted | 2025-02-01 | Testing |
| [ADR-029](029-http3-support-dotnet.md) | HTTP/3 (QUIC) Support in .NET Pilot | ✅ Accepted | 2025-01-10 | Performance |
| [ADR-030](030-adopt-languageext-functional-programming.md) | LanguageExt for Functional Programming | ✅ Accepted | 2025-02-05 | Architecture |
| [ADR-035](035-repr-pattern-strong-typing.md) | REPR Pattern - Strong Typing for Requests/Responses | ✅ Accepted | 2025-01-09 | Architecture |
| [ADR-036](036-functional-mappers.md) | Functional Mappers for Type Conversions | ✅ Accepted | 2025-01-09 | Architecture |
| [ADR-037](037-csharp-scripts-migration.md) | Migrate PowerShell Scripts to C# Scripts | ✅ Accepted | 2025-01-09 | Development Tools |

### Phase 6: TypeScript Migration (November 2024)

| ADR | Title | Status | Date | Focus |
|-----|-------|--------|------|-------|
| [ADR-031](031-typescript-nodejs-pilot.md) | TypeScript Migration for piloto-NodeJs | ✅ Accepted | 2024-11-08 | Type Safety |

### Phase 7: HATEOAS Implementation (November 2025)

| ADR | Title | Status | Date | Focus |
|-----|-------|--------|------|-------|
| [ADR-032](032-adopt-hateoas-pattern.md) | Adopt HATEOAS Pattern for RESTful API Maturity | 📋 Proposed | 2025-11-07 | REST Level 3 |
| [ADR-033](033-vitest-react-frontend-testing.md) | Vitest for React Frontend Testing | ✅ Accepted | 2025-11-08 | Testing |
| [ADR-034](034-bunit-blazor-component-testing.md) | bUnit for Blazor WebAssembly Component Testing | ✅ Accepted | 2025-11-08 | Testing |

## How to Create a New ADR

1. Copy the [template](000-template.md)
2. Rename to `NNN-short-title.md` where NNN is the next number
3. Fill in all sections
4. Submit for review
5. Update this index

## ADR Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Proposed: New ADR
    Proposed --> Accepted: Team agrees
    Proposed --> Rejected: Team disagrees
    Accepted --> Deprecated: No longer relevant
    Accepted --> Superseded: Replaced by new ADR
    Rejected --> [*]
    Deprecated --> [*]
    Superseded --> [*]
```

## Related Documentation

- [Architecture Overview](../architecture/OVERVIEW.md)
- [Pilot-0 Problems Analysis](../architecture/PILOT0_PROBLEMS.md)
- [Functional Requirements](../requirements/REQUIREMENTS.md)
