# Vacation Management System - Pilot Comparison

**[🇪🇸 Leer en Español](#sistema-de-gestión-de-vacaciones---comparación-de-pilotos)** | **[🇬🇧 Read in English](#vacation-management-system---pilot-comparison)**

> **Project status: frozen (read-only).** This repository documents a technology comparison made at a specific moment, in October and November 2025, and is kept as it was. It has three sub-projects: a baseline pilot (`piloto-0`) that is **flawed on purpose**, built on the outdated stack and with the concurrency and security problems the comparison starts from; and two correct solutions to the same problem, one in Node.js (`piloto-NodeJs`) and one in .NET (`piloto-Net`). Nothing here is under development: dependencies are not updated, and issues, pull requests and vulnerability reports are not handled. It is meant to be read. See [SECURITY.md](./SECURITY.md).

<!-- Tech Stack -->
[![Node.js](https://img.shields.io/badge/Node.js-20.x-339933?logo=node.js&logoColor=white)](https://nodejs.org/)
[![TypeScript](https://img.shields.io/badge/TypeScript-5.x-3178C6?logo=typescript&logoColor=white)](https://www.typescriptlang.org/)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-14-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![Express](https://img.shields.io/badge/Express-4.x-000000?logo=express&logoColor=white)](https://expressjs.com/)
[![React](https://img.shields.io/badge/React-18-61DAFB?logo=react&logoColor=000)](https://react.dev/)
[![Vite](https://img.shields.io/badge/Vite-5-646CFF?logo=vite&logoColor=white)](https://vitejs.dev/)
[![TypeORM](https://img.shields.io/badge/TypeORM-0.3-FF5A3E)](https://typeorm.io/)
[![Dapper](https://img.shields.io/badge/Dapper-microORM-512BD4)](https://github.com/DapperLib/Dapper)
[![MySQL](https://img.shields.io/badge/MySQL-8.0-4479A1?logo=mysql&logoColor=white)](https://www.mysql.com/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Redis](https://img.shields.io/badge/Redis-7-DC382D?logo=redis&logoColor=white)](https://redis.io/)

<!-- Observability -->
[![OpenTelemetry](https://img.shields.io/badge/OpenTelemetry-Enabled-000000?logo=opentelemetry&logoColor=white)](https://opentelemetry.io/)
[![Prometheus](https://img.shields.io/badge/Prometheus-Metrics-E6522C?logo=prometheus&logoColor=white)](https://prometheus.io/)
[![Grafana](https://img.shields.io/badge/Grafana-Dashboards-F46800?logo=grafana&logoColor=white)](https://grafana.com/)
[![Loki](https://img.shields.io/badge/Loki-Logs-4A8B3D)](https://grafana.com/oss/loki/)
[![Promtail](https://img.shields.io/badge/Promtail-Log%20Shipping-4A8B3D)](https://grafana.com/docs/loki/latest/clients/promtail/)

<!-- DevOps / CI / Security -->
[![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)](https://docs.docker.com/compose/)
[![CodeQL](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/codeql.yml/badge.svg)](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/codeql.yml)
[![SBOM](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/sbom.yml/badge.svg)](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/sbom.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](./LICENSE)

<!-- Quality / Governance -->
[![CodeFactor](https://www.codefactor.io/repository/github/dlrivada/workforce-vacation-manager/badge)](https://www.codefactor.io/repository/github/dlrivada/workforce-vacation-manager)
[![.NET Tests](https://img.shields.io/badge/Tests-.NET%20322%20passing-success?logo=dotnet)](./piloto-Net/README.md#testing)
[![Node.js Tests](https://img.shields.io/badge/Tests-Node.js%2062%20passing-success?logo=node.js)](./piloto-NodeJs/README.md#testing)
[![Baseline Tests](https://img.shields.io/badge/Tests-Baseline%2014%20passing-yellow?logo=javascript)](./piloto-0/README.md#testing)
[![xUnit](https://img.shields.io/badge/Framework-xUnit-5D2C88)](https://xunit.net/)
[![Jest](https://img.shields.io/badge/Framework-Jest-C21325?logo=jest&logoColor=white)](https://jestjs.io/)
[![Artillery](https://img.shields.io/badge/Perf-Artillery-EF3B2D)](https://www.artillery.io/)
[![ESLint](https://img.shields.io/badge/Lint-ESLint-4B32C3?logo=eslint&logoColor=white)](https://eslint.org/)
[![Prettier](https://img.shields.io/badge/Format-Prettier-F7B93E?logo=prettier&logoColor=000)](https://prettier.io/)
[![Node Coverage](./badges/node-coverage.svg)](./badges/node-coverage.svg)
[![.NET Coverage](./badges/dotnet-coverage.svg)](./badges/dotnet-coverage.svg)
[![Conventional Commits](https://img.shields.io/badge/Conventional%20Commits-1.0.0-FE5196)](https://www.conventionalcommits.org/)
[![Docker](https://img.shields.io/badge/Docker-Linux%20Containers-2496ED?logo=docker&logoColor=white)](https://docs.docker.com/)

This project evaluates modern technology stacks for a high-concurrency vacation allocation system.

[📘 Full Documentation (English)](./docs/en/README.md) | [📘 Documentación Completa (Español)](./docs/es/README.md)

[🧭 Onboarding Tour (EN)](./docs/en/guides/ONBOARDING_TOUR.md) | [🧭 Gira de Onboarding (ES)](./docs/es/guides/GIRA_ONBOARDING.md)

[🗺️ Documentation Map](./docs/en/maps/DOCUMENTATION_MAP.md) | [🗺️ Mapa de Documentación](./docs/es/maps/MAPA_DOCUMENTACION.md)

[👔 Executive Summary](./docs/en/executive/EXECUTIVE_SUMMARY.md) | [👔 Resumen Ejecutivo](./docs/es/executive/RESUMEN_EJECUTIVO.md)

[ℹ️ About This Project](./docs/en/about/ABOUT_THIS_PROJECT.md) | [ℹ️ Acerca de Este Proyecto](./docs/es/about/ACERCA_DE_ESTE_PROYECTO.md)

---

## Requirements

### System Requirements

- **Operating System**: Windows 10/11, macOS 13+, or a modern 64-bit Linux distribution
- **Docker Desktop** (or Docker Engine + docker compose plugin): For running the pilots and observability stack
- **.NET SDK** 10.0.100 or later: Required for all automation (`dotnet run --file ...`)
- **Node.js** 20.x and **npm** 10.x: Needed only for local builds outside Docker
- **Git**: For cloning the repository
- **Optional**: PowerShell 7+ if you prefer the shell experience used in the docs

### Automation Tooling (Cross-Platform)

All orchestration scripts are now single-file C# apps executed with the .NET CLI, so every workflow runs the same way on Windows, macOS, or Linux:

- Benchmarking (`scripts/benchmark-*.cs`, `scripts/run-benchmarks-comparison.cs`)
- Load testing (`scripts/EXTREME-load-test.cs`, `piloto-NodeJs/tests/scripts/benchmark-simple.cs`)
- Test data management (`scripts/initialize-test-data.cs`, `scripts/reset-test-data.cs`)
- Observability helpers (`scripts/start-benchmarks.cs`, `scripts/monitor-system.cs`)

Windows remains a first-class option (especially if you already use PowerShell), but it is no longer a requirement—the .NET CLI provides the same experience on every platform.

---

## Quick Start

### Node.js Pilot

```bash
cd piloto-NodeJs
docker-compose up -d
# API available at http://localhost:3000
# Frontend available at http://localhost:5173
# Swagger UI at http://localhost:3000/api-docs
```

### .NET Pilot ⭐ **Recommended**

```bash
cd piloto-Net
docker-compose up -d
# API available at https://localhost:5000 (HTTP/3, HTTP/2, HTTP/1.1)
# Frontend: Blazor (5173) or React (5174)
# Swagger UI at https://localhost:5000/swagger
```

### Baseline Pilot

```bash
cd piloto-0
docker-compose up -d
# API available at http://localhost:3001
# Web UI available at http://localhost:3001/app
# Swagger UI at http://localhost:3001/api-docs
```

### API Documentation

- **OpenAPI 3.0 Specification**:
  - Node.js: [`piloto-NodeJs/api-specification.json`](./piloto-NodeJs/api-specification.json)
  - .NET: [`piloto-Net/api-specification.json`](./piloto-Net/api-specification.json)
- **Interactive API Docs (Swagger UI)**:
  - Node.js Pilot: [http://localhost:3000/api-docs](http://localhost:3000/api-docs)
  - .NET Pilot: [http://localhost:5000/swagger](http://localhost:5000/swagger)
  - Baseline Pilot: [http://localhost:3001/api-docs](http://localhost:3001/api-docs)
- **HTTP Request Files** (VS Code, Visual Studio, Rider, Postman):
  - [piloto-Net/api-requests.http](./piloto-Net/api-requests.http)
  - [piloto-NodeJs/api-requests.http](./piloto-NodeJs/api-requests.http)
  - [piloto-0/api-requests.http](./piloto-0/api-requests.http)
  - [📖 HTTP Requests Guide](./docs/en/http/HTTP_REQUESTS_GUIDE.md)

---

  ## Automation Overview

  ```mermaid
  flowchart LR
    Dev[Developer]
    Dev -->|dotnet run --file scripts/start-benchmarks.cs| Benchmarks[Benchmark Orchestrator]
    Benchmarks --> Observability[(Prometheus / Grafana)]
    Dev -->|dotnet run --file scripts/test-api.cs| Quality[Test Suites]
    Quality --> Reports{Pass?}
    Reports -- yes --> Deploy[Deploy Pilots]
    Reports -- no --> Fix[Investigate & Fix]
    Dev -->|dotnet run --file scripts/initialize-test-data.cs| Data[Seed Databases]
    Data --> Pilots["Pilots (.NET / Node.js / Baseline)"]
  ```

  Every automation entrypoint is a `dotnet run --file` command, so the same workflow runs consistently on any operating system with the .NET 10 SDK.

  ---

## Security results and SBOMs (no Advanced Security)

This repository does not use GitHub Advanced Security (Code Scanning UI is disabled). While the project was active, CodeQL ran and SBOMs were generated on every push; both cover the two modern pilots. The baseline pilot (`piloto-0`) is left out of CodeQL on purpose, because its flaws are the starting point of the comparison. The results are workflow artifacts in Actions, which GitHub keeps for a limited time:

- CodeQL SARIF artifacts
  - Actions → CodeQL → latest run → Artifacts
  - Files: `codeql-sarif-csharp/*.sarif`, `codeql-sarif-javascript-typescript/*.sarif`
- SBOMs (CycloneDX)
  - Actions → Generate SBOMs → latest run → Artifacts
  - Files:
    - `piloto-NodeJs/sbom-node.json` (Node API)
    - `piloto-NodeJs/sbom-node-front.json` (Node Front)
    - `piloto-Net/sbom-dotnet/*.json` (.NET API)
    - `piloto-Net/sbom-dotnet-front.json` (.NET React Front)
    - `piloto-Net/sbom-dotnet-blazor/*.json` (.NET Blazor Front)

---

## Project Structure

```
vacations-pilot/
├── scripts/                     # Cross-pilot automation (dotnet run --file ...)
│   ├── Shared/ScriptSupport/    # Shared helpers for single-file C# tooling
│   └── benchmark-*, EXTREME-load-test.cs, start-benchmarks.cs, etc.
├── piloto-0/                    # Baseline implementation (MongoDB) - demonstrates problems
├── piloto-NodeJs/               # Node.js + TypeScript + MySQL implementation
├── piloto-Net/                  # .NET 10 + C# 14 + PostgreSQL implementation ⭐ Recommended
├── observability/               # Prometheus, Grafana, Loki, Promtail provisioning
├── docs/
│   ├── en/                      # English docs (maps/, architecture/, guides/, benchmarks/, observability/, standards/)
│   └── es/                      # Spanish docs (mapa, arquitectura, guías, benchmarks, observabilidad, procedencia)
├── tests/
│   └── artillery/               # Shared load-testing scenarios
├── badges/                      # Coverage and quality SVG badges
├── .backup/                     # Archived PowerShell scripts and historical utilities
└── docker-compose.observability.yml
```

---

## Pilots Overview

### Piloto-0 (Baseline - For Comparison)

**MongoDB-based implementation with intentional issues**

**Problems demonstrated:**

- ❌ Race conditions in slot allocation
- ❌ No transaction support
- ❌ Overbooking under concurrent load
- ❌ No idempotency handling

**Purpose:** Shows what problems need to be solved and what NOT to do.

[📖 See detailed problems analysis](./docs/en/architecture/PILOT0_PROBLEMS.md)

---

### Piloto-NodeJs (Production Ready)

**Modern asynchronous architecture**

**Technology Stack:**

- Node.js 20 + TypeScript
- Express.js for HTTP handling
- MySQL 8.0 with TypeORM
- Docker containerization

**Key Features:**

- ✅ Transaction-based slot allocation
- ✅ Pessimistic locking (FOR UPDATE SKIP LOCKED)
- ✅ Idempotency support
- ✅ Complete audit trail
- ✅ Health checks and monitoring

**Architecture Highlights:**

- Asynchronous, event-driven model
- Structured logging with correlation IDs
- RESTful API design
- Comprehensive error handling

**Best For:** Low-moderate load scenarios (<50 concurrent users), teams with JavaScript/TypeScript expertise

[📖 Node.js README](./piloto-NodeJs/README.md)

---

### Piloto-Net (Production Ready) ⭐ **Recommended**

**Modern compiled architecture with superior concurrency and advanced patterns**

**Technology Stack:**

- .NET 10 + C# 14
- ASP.NET Core for HTTP handling
- PostgreSQL 16 with Dapper
- Redis for caching
- Docker containerization

**Key Features:**

- ✅ Transaction-based slot allocation
- ✅ Pessimistic locking (FOR UPDATE SKIP LOCKED)
- ✅ Idempotency support
- ✅ Complete audit trail
- ✅ Health checks and monitoring
- ✅ **Superior concurrency handling** (5-10X better latency under stress)
- ✅ **Multi-core utilization** (scales with hardware)
- ✅ **Stable performance** (100-200ms p95 under extreme load)

**Advanced Architecture:**

- **CQRS Pattern** - Command Query Responsibility Segregation for clarity
- **Functional Programming** - LanguageExt with Either<Error, T> railway-oriented programming
- **Decorator Pattern** - Scrutor-based service decoration (validation, retry, auditing, rate limiting)
- **Multi-threaded execution** - Scalable ThreadPool model
- **Minimal API** - High-performance endpoints
- **Micro-ORM** - Dapper for performance

**Quality & Testing:**

- **290 passing tests** - Unit, integration, property-based, snapshot, contracts
- **84.1% code coverage** - Line coverage with branch and method tracking
- **Mutation testing** - Stryker.NET for test quality verification
- **Benchmarking** - BenchmarkDotNet for performance profiling
- **Production-proven** - Extensively stress-tested under realistic conditions

**Best For:** High-concurrency production environments, multiple concurrent users, business-critical applications requiring advanced patterns

[📖 .NET README](./piloto-Net/README.md)

---

## API Endpoints (Both Pilots)

### Worker Endpoints

#### POST `/requests/day`

Allocate a single vacation day

**Request:**

```json
{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "day": "2025-12-25"
}
```

**Responses:**

- `200 OK` - Allocation successful
- `409 Conflict` - No slots available
- `400 Bad Request` - Invalid input

#### POST `/requests/week`

Allocate 7 consecutive vacation days

**Request:**

```json
{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "startDay": "2025-12-25"
}
```

**Responses:**

- `200 OK` - Week allocated successfully
- `409 Conflict` - Not all 7 days available
- `400 Bad Request` - Invalid input

### HR/Admin Endpoints

#### GET `/admin/day-allocations`

View all allocations for a specific day (integrity checking)

#### GET `/admin/check-duplicates`

Find employees with multiple slots on the same day

#### GET `/admin/audit-trail`

Query audit events for investigation and compliance

#### GET `/admin/check-constraints`

Find days violating the 3-slot limit

#### GET `/admin/stats`

System statistics (utilization, audit event count)

#### POST `/admin/bootstrap`

Reset and initialize database for testing

### System Endpoints

#### GET `/health`

Health check endpoint

#### GET `/metrics`

Prometheus metrics endpoint

---

## Key Features (Both Implementations)

### Concurrency Control

Both pilots use database-level pessimistic locking to prevent race conditions.

```sql
-- Prevents two requests from booking the same slot
SELECT * FROM day_slots
WHERE ... AND status = 'AVAILABLE'
FOR UPDATE SKIP LOCKED
LIMIT 1
```

### Idempotency

Duplicate requests (due to retries) are handled safely without creating duplicate bookings.

### Audit Trail

Every allocation attempt is logged for debugging and compliance.

### Week Allocation

All 7 days must be available or the entire week request fails (atomic operation).

---

## Testing

> 📊 **Total Test Coverage**: 398 tests across all pilots
>
> - **Backend Tests**: 336 tests (Mocha, Jest, xUnit)
> - **Frontend Tests**: 62 tests (Vitest, bUnit)
> - **Load Tests**: 9 Artillery configurations
>
> For complete testing reference, see [Test Catalog](./docs/en/guides/TEST_CATALOG.md)

### Baseline (Piloto-0)

```bash
cd piloto-0
npm test                                   # 14 unit tests (Mocha + Chai)
docker-compose up artillery                # Load test (opening window scenario)
```

**Tests document pre-modern patterns**: No idempotency, race conditions, no transactions

### Node.js (Piloto-NodeJs)

```bash
cd piloto-NodeJs/api

# Backend tests
npm test                                     # Full Jest suite (unit + integration)
npm run test:unit                            # Unit tests only
npm run test:integration                     # Integration tests
npm run test:coverage                        # Coverage report
```

```bash
cd ../tests/artillery
npx artillery run stress-controlled.yml      # Load testing scenario
```

### .NET (Piloto-Net)

```bash
cd piloto-Net

# Backend tests (290 tests total)
dotnet test                                # All tests (unit, integration, property-based)
dotnet test --collect:"XPlat Code Coverage" # Generate coverage report (84.1%)
dotnet test --filter "Category=Integration" # Integration tests only
dotnet test --filter "Category=Property"    # Property-based tests (FsCheck)

# Advanced testing
cd tests
dotnet stryker                             # Mutation testing (test quality verification)
cd ../Benchmarks
dotnet run -c Release                      # Performance benchmarks (BenchmarkDotNet)

# Frontend tests
cd ../blazor-front.Tests
dotnet test                                # 24 Blazor component tests (bUnit)
cd ../front
npm test                                   # 8 React component tests (Vitest)

# Load tests
cd ..
docker-compose run --rm artillery run opening-window.yml  # Opening day scenario
```

**Test coverage**: 290 backend + 24 Blazor + 8 React = 322 tests total

**Advanced testing features**:

- **Property-based testing** (FsCheck): 36+ tests verifying invariants
- **Mutation testing** (Stryker.NET): Verifies test quality (target 90%+ score)
- **Snapshot testing** (Verify): API contract validation
- **Benchmarking** (BenchmarkDotNet): Performance profiling

### Stress Testing (All Pilots)

```bash
# Run extreme concurrent load test across all pilots
dotnet run --file scripts/EXTREME-load-test.cs

# Monitor results in Grafana
# http://localhost:3002 - "Node.js vs .NET Comparative Analysis" dashboard
```

### .http Files (Manual API Testing)

All pilots include `.http` files for manual testing with REST Client extensions:

- [piloto-0/api-requests.http](./piloto-0/api-requests.http)
- [piloto-NodeJs/api-requests.http](./piloto-NodeJs/api-requests.http)
- [piloto-Net/api-requests.http](./piloto-Net/api-requests.http)

See [HTTP Requests Guide](./docs/en/http/HTTP_REQUESTS_GUIDE.md) for usage instructions.

### Testing Documentation

For detailed testing procedures and reference:

- 📖 [Complete Testing Guide](./docs/en/guides/TESTING.md) - In-depth testing procedures
- 📊 [Test Catalog](./docs/en/guides/TEST_CATALOG.md) - Test locations, commands, and workflows
- 🎯 [Testing Strategy ADR](./docs/en/adr/016-testing-strategy-all-pilots.md) - Overall testing approach

---

## Performance Summary

### Moderate Load (Artillery Benchmarks - 200 req/s)

| Metric | Node.js | .NET |
|--------|---------|------|
| Avg Latency | ~22ms | ~5.5ms |
| P99 Latency | ~51ms | ~14ms |
| Success Rate | 100% | 100% |
| Errors | 0 | 0 |

### Extreme Concurrent Load (Grafana Monitoring - 100 workers)

| Metric | Node.js | .NET | Winner |
|--------|---------|------|--------|
| **P95 Latency (stress)** | 500-1000ms ⚠️ | 100-200ms ✅ | **.NET** |
| **CPU Utilization** | ~1 core (limited) | Multiple cores | **.NET** |
| **Concurrency Model** | Single-threaded | ThreadPool (10-50+ threads) | **.NET** |
| **Latency Stability** | Degrades under stress | Remains stable | **.NET** |

**Test Script:** `scripts/EXTREME-load-test.cs`
**Monitoring Dashboard:** Grafana at <http://localhost:3002> - "Node.js vs .NET Comparative Analysis"

### Recommendation

✅ **.NET is recommended for production deployment**

Both implementations are functionally correct. However, stress testing reveals .NET provides 5-10X better latency stability under realistic concurrent load conditions, making it the superior choice for this vacation management system where multiple users compete for limited slots. See [Executive Summary](./docs/en/executive/EXECUTIVE_SUMMARY.md) for complete analysis.

---

## Documentation

### For Technical Teams

- [Architecture Overview](./docs/en/architecture/OVERVIEW.md) - System design and patterns
- [Code Documentation Standards](./docs/en/standards/CODE_DOCUMENTATION_STANDARDS.md) - How to document code
- [Pilot-0 Problems Analysis](./docs/en/architecture/PILOT0_PROBLEMS.md) - What went wrong and how it was fixed

### For Decision Makers

- [Executive Summary (EN)](./docs/en/executive/EXECUTIVE_SUMMARY.md) - Business context and recommendations
- [Project Leadership Playbook](./docs/en/executive/LEADERSHIP_PLAYBOOK.md) - Orientation and governance checklist for tech leads
- [Resumen Ejecutivo (ES)](./docs/es/executive/RESUMEN_EJECUTIVO.md) - Contexto de negocio y recomendaciones
- [Guion de Liderazgo del Proyecto](./docs/es/executive/GUION_LIDERAZGO.md) - Orientación y checklist de gobierno para liderazgo técnico

### For Developers

- [Baseline Pilot README](./piloto-0/README.md) - Understanding the problems
- [Node.js README](./piloto-NodeJs/README.md) - Setup and development guide
- [.NET README](./piloto-Net/README.md) - Setup and development guide

---

## Technology Comparison

| Aspect | Node.js Pilot | .NET Pilot ⭐ |
|--------|---------------|------------|
| **Language** | TypeScript | C# |
| **Runtime** | Node.js 20 | .NET 10 |
| **HTTP Framework** | Express.js | ASP.NET Core |
| **Database** | MySQL 8.0 | PostgreSQL 16 |
| **ORM** | TypeORM | Dapper (micro-ORM) |
| **Caching** | - | Redis |
| **Execution Model** | Asynchronous (single-threaded) | Multi-threaded (ThreadPool) |
| **Concurrency** | Event loop (~1 core) | ThreadPool (multi-core) |
| **P95 Latency (stress)** | 500-1000ms | 100-200ms ✅ |
| **Scalability** | Degrades under stress | Stable under stress ✅ |
| **Deployment** | Docker | Docker |

Both are functionally production-ready. ✅ **.NET is recommended** due to superior latency stability and scalability under realistic concurrent load conditions (5-10X better performance under stress). See [Executive Summary](./docs/en/executive/EXECUTIVE_SUMMARY.md) for detailed analysis.

---

## Getting Help

**Technical Questions:**

- See `/docs/en/architecture/OVERVIEW.md` for system design
- Check code comments for specific implementation details
- Review test files for usage examples

**Business Questions:**

- See `/docs/en/executive/EXECUTIVE_SUMMARY.md` for decision framework
- Review performance metrics in documentation

---

## License

MIT License — see [LICENSE](./LICENSE).

---

## Next Steps

1. **Review** [Executive Summary](./docs/en/executive/EXECUTIVE_SUMMARY.md) for comprehensive decision analysis
2. **Run stress test** `dotnet run --file scripts/EXTREME-load-test.cs` to validate .NET advantages
3. **Monitor in Grafana** <http://localhost:3002> - "Node.js vs .NET Comparative Analysis" dashboard
4. **Review** [Performance Results](./docs/en/benchmarks/PERFORMANCE_RESULTS.md) for detailed metrics

### Recommended Deployment Path

✅ **Start with .NET pilot** for production deployment due to:

- Proven latency stability under concurrent load (100-200ms p95 vs 500-1000ms)
- Better hardware utilization (multi-core support)
- Scalable ThreadPool architecture
- Superior performance under realistic stress conditions

**If you need Node.js:** The Node.js pilot remains an excellent choice for:

- Low-moderate traffic scenarios (<50 concurrent users)
- Teams with strong JavaScript/TypeScript expertise
- I/O-bound workloads with minimal CPU processing

**Remember:** Both solutions are functionally correct and maintain data integrity. The .NET recommendation is based on proven superior performance under the realistic concurrent load conditions expected in a vacation management system.

---

# Sistema de Gestión de Vacaciones - Comparación de Pilotos

> **Estado del proyecto: congelado (solo lectura).** Este repositorio documenta una comparación de tecnologías hecha en un momento concreto, en octubre y noviembre de 2025, y se conserva tal cual. Tiene tres subproyectos: un piloto base (`piloto-0`) **defectuoso a propósito**, hecho con la pila tecnológica antigua y con los problemas de concurrencia y de seguridad de los que parte la comparación; y dos soluciones correctas al mismo problema, una en Node.js (`piloto-NodeJs`) y otra en .NET (`piloto-Net`). Nada de esto está en desarrollo: las dependencias no se actualizan y no se atienden incidencias, pull requests ni avisos de vulnerabilidades. Está hecho para leerse. Ver [SECURITY.md](./SECURITY.md).

Este proyecto evalúa stacks tecnológicos modernos para un sistema de asignación de vacaciones de alta concurrencia.

[📘 Documentación Completa (Español)](./docs/es/README.md) | [📘 Full Documentation (English)](./docs/en/README.md)

[🧭 Gira de Onboarding (ES)](./docs/es/guides/GIRA_ONBOARDING.md) | [🧭 Onboarding Tour (EN)](./docs/en/guides/ONBOARDING_TOUR.md)

[🗺️ Mapa de Documentación](./docs/es/maps/MAPA_DOCUMENTACION.md) | [🗺️ Documentation Map](./docs/en/maps/DOCUMENTATION_MAP.md)

[👔 Resumen Ejecutivo](./docs/es/executive/RESUMEN_EJECUTIVO.md) | [👔 Executive Summary](./docs/en/executive/EXECUTIVE_SUMMARY.md)

[ℹ️ Acerca de Este Proyecto](./docs/es/about/ACERCA_DE_ESTE_PROYECTO.md) | [ℹ️ About This Project](./docs/en/about/ABOUT_THIS_PROJECT.md)

---

## Requisitos

### Requisitos del Sistema

- **Sistema Operativo**: Windows 10/11, macOS 13+ o una distro Linux moderna de 64 bits
- **Docker Desktop** (o Docker Engine + plugin compose): Para levantar los pilotos y la observabilidad
- **.NET SDK** 10.0.100 o superior: Requisito para ejecutar la automatización (`dotnet run --file ...`)
- **Node.js** 20.x y **npm** 10.x: Solo necesario si deseas compilar los proyectos fuera de Docker
- **Git**: Para clonar el repositorio
- **Opcional**: PowerShell 7+ si prefieres la misma experiencia de terminal que muestran los ejemplos

### Automatización Multiplataforma

Toda la orquestación se migró a aplicaciones C# de archivo único, por lo que cada flujo funciona igual en cualquier plataforma con .NET 10:

- Benchmarking (`scripts/benchmark-*.cs`, `scripts/run-benchmarks-comparison.cs`)
- Pruebas de carga (`scripts/EXTREME-load-test.cs`, `piloto-NodeJs/tests/scripts/benchmark-simple.cs`)
- Gestión de datos (`scripts/initialize-test-data.cs`, `scripts/reset-test-data.cs`)
- Observabilidad (`scripts/start-benchmarks.cs`, `scripts/monitor-system.cs`)

Windows sigue siendo una opción de primera clase (especialmente si ya usas PowerShell), pero dejó de ser un requisito; la CLI de .NET brinda el mismo flujo en cualquier sistema operativo.

---

## Inicio Rápido

### Piloto Node.js

```bash
cd piloto-NodeJs
docker-compose up -d
# API disponible en http://localhost:3000
# Frontend disponible en http://localhost:5173
# Swagger UI en http://localhost:3000/api-docs
```

### Piloto .NET ⭐ **Recomendado**

```bash
cd piloto-Net
docker-compose up -d
# API disponible en https://localhost:5000 (HTTP/3, HTTP/2, HTTP/1.1)
# Frontend: Blazor (5173) o React (5174)
# Swagger UI en https://localhost:5000/swagger
```

### Piloto Base

```bash
cd piloto-0
docker-compose up -d
# API disponible en http://localhost:3001
# Interfaz Web disponible en http://localhost:3001/app
# Swagger UI en http://localhost:3001/api-docs
```

### Documentación de la API

- **Especificación OpenAPI 3.0**:
  - Node.js: [`piloto-NodeJs/api-specification.json`](./piloto-NodeJs/api-specification.json)
  - .NET: [`piloto-Net/api-specification.json`](./piloto-Net/api-specification.json)
- **Documentación Interactiva de la API (Swagger UI)**:
  - Piloto Node.js: <http://localhost:3000/api-docs>
  - Piloto .NET: <http://localhost:5000/swagger>
  - Piloto Base: <http://localhost:3001/api-docs>
- **Archivos de Peticiones HTTP** (VS Code, Visual Studio, Rider, Postman):
  - [piloto-Net/api-requests.http](./piloto-Net/api-requests.http)
  - [piloto-NodeJs/api-requests.http](./piloto-NodeJs/api-requests.http)
  - [piloto-0/api-requests.http](./piloto-0/api-requests.http)
  - [📖 Guía de Peticiones HTTP](./docs/es/http/GUIA_PETICIONES_HTTP.md)

---

  ## Visión de Automatización

  ```mermaid
  flowchart LR
    Dev[Equipo Técnico]
    Dev -->|dotnet run --file scripts/start-benchmarks.cs| Benchmarks[Orquestador de Benchmarks]
    Benchmarks --> Observabilidad[(Prometheus / Grafana)]
    Dev -->|dotnet run --file scripts/test-api.cs| Calidad[Suites de Pruebas]
    Calidad --> Resultado{¿Pasa?}
    Resultado -- sí --> Entrega[Despliegue de Pilotos]
    Resultado -- no --> Correccion[Diagnóstico y Correcciones]
    Dev -->|dotnet run --file scripts/initialize-test-data.cs| Datos[Siembra de Datos]
    Datos --> Pilotos["Pilotos (.NET / Node.js / Base)"]
  ```

  La automatización se basa íntegramente en la CLI de .NET, así que todos los comandos funcionan igual en Windows, macOS o Linux.

  ---

## Estructura del Proyecto

```
vacations-pilot/
├── scripts/                     # Automatización multiplataforma (dotnet run --file ...)
│   ├── Shared/ScriptSupport/    # Utilidades compartidas para los scripts C#
│   └── benchmark-*, EXTREME-load-test.cs, start-benchmarks.cs, etc.
├── piloto-0/                    # Implementación base (MongoDB) - documenta problemas
├── piloto-NodeJs/               # Implementación Node.js + TypeScript + MySQL
├── piloto-Net/                  # Implementación .NET 10 + C# 14 + PostgreSQL ⭐ Recomendado
├── observability/               # Configuración de Prometheus, Grafana, Loki y Promtail
├── docs/
│   ├── en/                      # Documentación en inglés (maps/, architecture/, guides/, benchmarks/, observability/, standards/)
│   └── es/                      # Documentación en español (mapa, arquitectura, guías, benchmarks, observabilidad, procedencia)
├── tests/
│   └── artillery/               # Escenarios compartidos de pruebas de carga
├── badges/                      # Insignias SVG de cobertura y calidad
├── .backup/                     # Scripts PowerShell archivados y utilidades históricas
└── docker-compose.observability.yml
```

---

## Descripción de los Pilotos

### Piloto-0 (Implementación base - Para comparación)

**Implementación basada en MongoDB con problemas intencionales**

**Problemas demostrados:**

- ❌ Condiciones de carrera en asignación de slots
- ❌ Sin soporte de transacciones
- ❌ Sobreventa bajo carga concurrente
- ❌ Sin manejo de idempotencia

**Propósito:** Muestra qué problemas deben resolverse y qué NO hacer.

[📖 Ver análisis detallado de problemas](./docs/en/architecture/PILOT0_PROBLEMS.md)

---

### Piloto-NodeJs (Listo para Producción)

**Arquitectura asíncrona moderna**

**Stack Tecnológico:**

- Node.js 20 + TypeScript
- Express.js para manejo HTTP
- MySQL 8.0 con TypeORM
- Containerización con Docker

**Características Clave:**

- ✅ Asignación de slots basada en transacciones
- ✅ Bloqueo pesimista (FOR UPDATE SKIP LOCKED)
- ✅ Soporte de idempotencia
- ✅ Pista de auditoría completa
- ✅ Health checks y monitoreo

**Aspectos Destacados de la Arquitectura:**

- Modelo asíncrono orientado a eventos
- Logging estructurado con IDs de correlación
- Diseño de API RESTful
- Manejo de errores comprehensivo

**Mejor Para:** Escenarios de carga baja-moderada (<50 usuarios concurrent), equipos con experiencia en JavaScript/TypeScript

[📖 README de Node.js](./piloto-NodeJs/README.md)

---

### Piloto-Net (Listo para Producción) ⭐ **Recomendado**

**Arquitectura compilada moderna con concurrencia superior y patrones avanzados**

**Stack Tecnológico:**

- .NET 10 + C# 14
- ASP.NET Core para manejo HTTP
- PostgreSQL 16 con Dapper
- Redis para caché
- Containerización con Docker

**Características Clave:**

- ✅ Asignación de slots basada en transacciones
- ✅ Bloqueo pesimista (FOR UPDATE SKIP LOCKED)
- ✅ Soporte de idempotencia
- ✅ Pista de auditoría completa
- ✅ Health checks y monitoreo
- ✅ **Manejo superior de concurrencia** (latencia 5-10X mejor bajo estrés)
- ✅ **Utilización multi-core** (escala con hardware)
- ✅ **Rendimiento estable** (100-200ms p95 bajo carga extrema)

**Arquitectura Avanzada:**

- **Patrón CQRS** - Separación de responsabilidades Command/Query para claridad
- **Programación Funcional** - LanguageExt con Either<Error, T> railway-oriented programming
- **Patrón Decorador** - Decoración de servicios con Scrutor (validación, reintentos, auditoría, rate limiting)
- **Ejecución multi-hilo** - Modelo ThreadPool escalable
- **API Mínima** - Endpoints de alto rendimiento
- **Micro-ORM** - Dapper para performance

**Calidad y Testing:**

- **290 tests pasando** - Unit, integración, property-based, snapshot, contratos
- **84.1% cobertura de código** - Cobertura de líneas con seguimiento de ramas y métodos
- **Mutation testing** - Stryker.NET para verificación de calidad de tests
- **Benchmarking** - BenchmarkDotNet para perfilado de rendimiento
- **Probado en producción** - Extensivamente testeado bajo condiciones realistas de estrés

**Mejor Para:** Entornos de producción de alta concurrencia, múltiples usuarios concurrentes, aplicaciones críticas de negocio que requieren patrones avanzados

[📖 README de .NET](./piloto-Net/README.md)

---

## Endpoints de API (Ambos Pilotos)

### POST `/requests/day`

Asignar un día de vacaciones individual

**Solicitud:**

```json
{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "day": "2025-12-25"
}
```

**Respuestas:**

- `200 OK` - Asignación exitosa
- `409 Conflict` - No hay slots disponibles
- `400 Bad Request` - Entrada inválida

### POST `/requests/week`

Asignar 7 días consecutivos de vacaciones

**Solicitud:**

```json
{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "startDay": "2025-12-25"
}
```

**Respuestas:**

- `200 OK` - Semana asignada exitosamente
- `409 Conflict` - No todos los 7 días disponibles
- `400 Bad Request` - Entrada inválida

### GET `/health`

Endpoint de verificación de salud

---

## Características Clave (Ambas Implementaciones)

### Control de Concurrencia

Ambos pilotos usan bloqueo pesimista a nivel de base de datos para prevenir condiciones de carrera.

```sql
-- Previene que dos solicitudes reserven el mismo slot
SELECT * FROM day_slots
WHERE ... AND status = 'AVAILABLE'
FOR UPDATE SKIP LOCKED
LIMIT 1
```

### Idempotencia

Las solicitudes duplicadas (debido a reintentos) se manejan de forma segura sin crear reservas duplicadas.

### Pista de Auditoría

Cada intento de asignación se registra para depuración y cumplimiento.

### Asignación de Semana

Los 7 días deben estar disponibles o la solicitud de semana completa falla (operación atómica).

---

## Pruebas

> 📊 **Cobertura total de pruebas**: 398 pruebas entre todos los pilotos
>
> - **Backend**: 336 pruebas (Mocha, Jest, xUnit)
> - **Frontend**: 62 pruebas (Vitest, bUnit)
> - **Carga**: 9 configuraciones de Artillery
>
> Para más detalles consulta el [Catálogo de Pruebas](./docs/en/guides/TEST_CATALOG.md)

### Base (Piloto-0)

```bash
cd piloto-0
npm test                                   # 14 pruebas unitarias (Mocha + Chai)
docker-compose up artillery                # Escenario de inicio de ventana
```

**Estas pruebas documentan los anti-patrones previos**: sin idempotencia, condiciones de carrera, sin transacciones

### Node.js

```bash
cd piloto-NodeJs/api

# Pruebas backend
npm test                                     # Suite completa de Jest (unitarias + integración)
npm run test:unit                            # Solo pruebas unitarias
npm run test:integration                     # Solo pruebas de integración
npm run test:coverage                        # Reporte de cobertura
```

```bash
cd ../tests/artillery
npx artillery run stress-controlled.yml      # Escenario de pruebas de carga
```

### .NET

```bash
cd piloto-Net

# Pruebas backend (290 pruebas en total)
dotnet test                                # Todas las pruebas (unitarias, integración, property-based)
dotnet test --collect:"XPlat Code Coverage" # Generar reporte de cobertura (84.1%)
dotnet test --filter "Category=Integration" # Solo pruebas de integración
dotnet test --filter "Category=Property"    # Pruebas property-based (FsCheck)

# Pruebas avanzadas
cd tests
dotnet stryker                             # Mutation testing (verificación de calidad de pruebas)
cd ../Benchmarks
dotnet run -c Release                      # Benchmarks de rendimiento (BenchmarkDotNet)

# Pruebas frontend
cd ../blazor-front.Tests
dotnet test                                # 24 pruebas de componentes Blazor (bUnit)
cd ../front
npm test                                   # 8 pruebas de componentes React (Vitest)

# Pruebas de carga
cd ..
docker-compose run --rm artillery run opening-window.yml  # Escenario de apertura
```

### Pruebas de Estrés (Ambos)

```bash
# Ejecutar prueba de carga concurrente extrema
dotnet run --file scripts/EXTREME-load-test.cs
```

---

## Resumen de Rendimiento

### Carga Moderada (Benchmarks Artillery - 200 req/s)

| Métrica | Node.js | .NET |
|---------|---------|------|
| Latencia Promedio | ~22ms | ~5.5ms |
| Latencia P99 | ~51ms | ~14ms |
| Tasa de Éxito | 100% | 100% |
| Errores | 0 | 0 |

### Carga Concurrente Extrema (Monitoreo Grafana - 100 workers)

| Métrica | Node.js | .NET | Ganador |
|---------|---------|------|---------|
| **Latencia P95 (estrés)** | 500-1000ms ⚠️ | 100-200ms ✅ | **.NET** |
| **Utilización de CPU** | ~1 núcleo (limitado) | Múltiples núcleos | **.NET** |
| **Modelo de Concurrencia** | Un solo hilo | ThreadPool (10-50+ hilos) | **.NET** |
| **Estabilidad de Latencia** | Se degrada bajo estrés | Permanece estable | **.NET** |

**Script de Prueba:** `scripts/EXTREME-load-test.cs`
**Dashboard de Monitoreo:** Grafana en <http://localhost:3002> - "Node.js vs .NET Comparative Analysis"

### Recomendación

✅ **Se recomienda .NET para despliegue en producción**

Ambas implementaciones son funcionalmente correctas. Sin embargo, las pruebas de estrés revelan que .NET proporciona estabilidad de latencia 5-10X mejor bajo condiciones de carga concurrente realistas, haciéndolo la elección superior para este sistema de gestión de vacaciones donde múltiples usuarios compiten por slots limitados. Ver [Resumen Ejecutivo](./docs/es/executive/RESUMEN_EJECUTIVO.md) para análisis completo.

---

## Documentación

### Para Equipos Técnicos

- [Resumen de Arquitectura](./docs/en/architecture/OVERVIEW.md) - Diseño del sistema y patrones
- [Estándares de Documentación de Código](./docs/en/standards/CODE_DOCUMENTATION_STANDARDS.md) - Cómo documentar código
- [Análisis de Problemas del Piloto-0](./docs/en/architecture/PILOT0_PROBLEMS.md) - Qué salió mal y cómo se arregló

### Para Tomadores de Decisiones

- [Resumen Ejecutivo (ES)](./docs/es/executive/RESUMEN_EJECUTIVO.md) - Contexto de negocio y recomendaciones
- [Executive Summary (EN)](./docs/en/executive/EXECUTIVE_SUMMARY.md) - Business context and recommendations

### Para Desarrolladores

- [README del Piloto Base](./piloto-0/README.md) - Entendiendo los problemas
- [README de Node.js](./piloto-NodeJs/README.md) - Guía de configuración y desarrollo
- [README de .NET](./piloto-Net/README.md) - Guía de configuración y desarrollo

---

## Comparación de Tecnologías

| Aspecto | Piloto Node.js | Piloto .NET ⭐ |
|---------|----------------|---------------|
| **Lenguaje** | TypeScript | C# |
| **Runtime** | Node.js 20 | .NET 10 |
| **Framework HTTP** | Express.js | ASP.NET Core |
| **Base de Datos** | MySQL 8.0 | PostgreSQL 16 |
| **ORM** | TypeORM | Dapper (micro-ORM) |
| **Caché** | - | Redis |
| **Modelo de Ejecución** | Asíncrono (un solo hilo) | Multi-hilo (ThreadPool) |
| **Concurrencia** | Event loop (~1 núcleo) | ThreadPool (multi-núcleo) |
| **Latencia P95 (estrés)** | 500-1000ms | 100-200ms ✅ |
| **Escalabilidad** | Se degrada bajo estrés | Estable bajo estrés ✅ |
| **Despliegue** | Docker | Docker |

Ambos están funcionalmente listos para producción. ✅ **Se recomienda .NET** debido a estabilidad de latencia y escalabilidad superiores bajo condiciones de carga concurrente realistas (rendimiento 5-10X mejor bajo estrés). Ver [Resumen Ejecutivo](./docs/es/executive/RESUMEN_EJECUTIVO.md) para análisis detallado.

---

## Obtener Ayuda

**Preguntas Técnicas:**

- Ver `/docs/en/architecture/OVERVIEW.md` para diseño del sistema
- Revisar comentarios en el código para detalles de implementación específicos
- Revisar archivos de prueba para ejemplos de uso

**Preguntas de Negocio:**

- Ver `/docs/en/executive/EXECUTIVE_SUMMARY.md` para marco de decisión
- Revisar métricas de rendimiento en documentación

---

## Licencia

Licencia MIT — ver [LICENSE](./LICENSE).

---

## Próximos Pasos

1. **Revisar** [Resumen Ejecutivo](./docs/es/executive/RESUMEN_EJECUTIVO.md) para análisis de decisión comprehensivo
2. **Ejecutar prueba de estrés** `dotnet run --file scripts/EXTREME-load-test.cs` para validar ventajas de .NET
3. **Monitorear en Grafana** <http://localhost:3002> - dashboard "Node.js vs .NET Comparative Analysis"
4. **Revisar** [Resultados de Rendimiento](./docs/en/benchmarks/PERFORMANCE_RESULTS.md) para métricas detalladas

### Ruta de Despliegue Recomendada

✅ **Comenzar con el piloto .NET** para despliegue en producción debido a:

- Estabilidad de latencia probada bajo carga concurrente (100-200ms p95 vs 500-1000ms)
- Mejor utilización de hardware (soporte multi-núcleo)
- Arquitectura escalable de ThreadPool
- Rendimiento superior bajo condiciones de estrés realistas

**Si necesita Node.js:** El piloto Node.js sigue siendo una excelente opción para:

- Escenarios de tráfico bajo-moderado (<50 usuarios concurrentes)
- Equipos con fuerte experiencia en JavaScript/TypeScript
- Cargas de trabajo orientadas a I/O con procesamiento CPU mínimo

**Recuerde:** Ambas soluciones son funcionalmente correctas y mantienen integridad de datos. La recomendación de .NET se basa en rendimiento superior probado bajo las condiciones de carga concurrente realistas esperadas en un sistema de gestión de vacaciones.
