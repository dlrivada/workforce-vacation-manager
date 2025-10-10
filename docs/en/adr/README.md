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

## ADR Index

| ADR | Title | Status | Date |
|-----|-------|--------|------|
| [ADR-001](001-use-pessimistic-locking.md) | Use Pessimistic Locking for Concurrency Control | ✅ Accepted | 2025-10-01 |
| [ADR-002](002-implement-idempotency-pattern.md) | Implement Idempotency Pattern for Safe Retries | ✅ Accepted | 2025-10-01 |
| [ADR-003](003-two-phase-commit-for-weeks.md) | Use Two-Phase Commit for Week Allocations | ✅ Accepted | 2025-10-01 |
| [ADR-004](004-complete-audit-trail.md) | Implement Complete Audit Trail | ✅ Accepted | 2025-10-01 |
| [ADR-005](005-database-selection.md) | Database Selection: MySQL vs PostgreSQL | ✅ Accepted | 2025-10-01 |
| [ADR-006](006-orm-vs-micro-orm.md) | ORM Strategy: TypeORM vs Dapper | ✅ Accepted | 2025-10-01 |
| [ADR-007](007-http3-support-dotnet.md) | Enable HTTP/3 (QUIC) Support in .NET Pilot | ✅ Accepted | 2025-10-01 |
| [ADR-008](008-observability-stack.md) | Observability Stack Selection | ✅ Accepted | 2025-10-01 |
| [ADR-009](009-api-contract-design.md) | RESTful API Contract Design | ✅ Accepted | 2025-10-01 |
| [ADR-010](010-docker-deployment.md) | Use Docker for Consistent Deployment | ✅ Accepted | 2025-10-01 |
| [ADR-011](011-3-tier-monolithic-architecture.md) | Adopt 3-Tier Monolithic Architecture | ✅ Accepted | 2025-10-06 |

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
- [Functional Requirements](../Functional%20Requirements/REQUIREMENTS.md)
