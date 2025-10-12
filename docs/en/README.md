# Vacation Allocation System - Pilot Comparison

[![CodeQL](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/codeql.yml/badge.svg)](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/codeql.yml)
[![SBOM](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/sbom.yml/badge.svg)](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/sbom.yml)
[![Dependabot](https://img.shields.io/badge/Dependabot-Enabled-025E8C?logo=dependabot&logoColor=white)](https://docs.github.com/code-security/dependabot)

**Version:** 1.0
**Date:** October 2025
**Status:** Production-Ready Evaluation

---

## Executive Summary

This pilot project evaluates two modern technology stacks for implementing a high-concurrency vacation allocation system. Both implementations demonstrate production-ready code quality and solve the complex challenge of concurrent vacation slot booking without conflicts.

### Business Context

Employee vacation management requires:

- **High Availability:** System must handle concurrent requests from multiple employees
- **Data Integrity:** Prevent double-booking of vacation slots
- **Scalability:** Support growing number of employees and periods
- **Performance:** Fast response times even under load

### Pilot Implementations

| Pilot | Technology Stack | Status |
|-------|------------------|---------|
| **Node.js** | Node.js + TypeScript + MySQL | ✅ Production-Ready |
| **.NET** | .NET 9 + C# + PostgreSQL | ✅ Production-Ready |

Both implementations successfully solve the core business problem with different architectural approaches.

---

## Key Findings

### Functional Requirements: ✅ Both Pass

Both pilots correctly implement:

- ✅ Vacation slot allocation (day and week)
- ✅ Concurrency control (prevents double-booking)
- ✅ Idempotency (duplicate requests handled safely)
- ✅ Data integrity (no race conditions detected)
- ✅ Audit trail (full traceability)

### Performance Evaluation

**Load Testing Results (200 req/s sustained):**

| Metric | Node.js Pilot | .NET Pilot |
|--------|---------------|------------|
| Average Latency | ~22ms | ~5.5ms |
| P99 Latency | ~51ms | ~14ms |
| Success Rate | 100% | 100% |
| Errors | 0 | 0 |

**Key Observations:**

- Both implementations maintain 100% success rate under load
- No data corruption or race conditions detected in either implementation
- Both demonstrate production-ready stability

### Technical Architecture

**Node.js Pilot:**

- Asynchronous, event-driven architecture
- MySQL with TypeORM for data access
- Express.js for HTTP handling

**.NET Pilot:**

- Multi-threaded, compiled architecture
- PostgreSQL with Dapper for data access
- ASP.NET Core for HTTP handling

Both architectures are proven, enterprise-grade solutions.

---

## Recommendations

### For Technical Teams

Both codebases demonstrate:

- Clear separation of concerns
- Proper error handling
- Comprehensive logging
- Good test coverage
- Production-ready code quality

### For Decision Makers

**Selection criteria should consider:**

1. **Team Expertise:** Which stack does your team know best?
2. **Existing Infrastructure:** What database systems are already in use?
3. **Integration Needs:** What systems need to integrate with this service?
4. **Long-term Maintenance:** Who will maintain this code?

**Both solutions are technically sound.** The choice depends on organizational context rather than technical limitations.

---

## Documentation Structure

### For Technical Audiences

- `/en/architecture/` - System design and patterns
- `/en/guides/` - Implementation guides
- `/en/benchmarks/` - Performance analysis

### For Spanish Readers

- `/es/` - Full documentation in Spanish

---

## Next Steps

1. **Review** technical documentation for your chosen stack
2. **Evaluate** against your team's expertise
3. **Consider** integration with existing systems
4. **Plan** migration strategy from Pilot-0

---

## Security & Compliance

- Code security scanning: CodeQL (see repo badges)
- Dependency updates: Dependabot
- SBOM generation: CycloneDX (see workflow badge)
- How CI security is configured: [Security CI Guide](./guides/SECURITY_CI.md)

---

## Technical Contact

For detailed technical questions, refer to:

- `architecture/` folder for system design
- `guides/` folder for implementation details
- Code comments for specific functionality

Both implementations are extensively documented with inline comments explaining the "why" behind key decisions.
