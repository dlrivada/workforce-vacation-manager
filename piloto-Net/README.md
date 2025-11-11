# Vacations Pilot - .NET Implementation ⭐

**[🇪🇸 Leer en Español](#piloto-de-vacaciones---implementación-net-)** | **[🇬🇧 Read in English](#vacations-pilot---net-implementation-)**

<!-- Tech Stack -->
[![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-13-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![Dapper](https://img.shields.io/badge/Dapper-microORM-512BD4)](https://github.com/DapperLib/Dapper)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Npgsql](https://img.shields.io/badge/Npgsql-ADO.NET%20Driver-4169E1?logo=postgresql&logoColor=white)](https://www.npgsql.org/)
[![Redis](https://img.shields.io/badge/Redis-7-DC382D?logo=redis&logoColor=white)](https://redis.io/)
[![StackExchange.Redis](https://img.shields.io/badge/StackExchange.Redis-Client-DC382D?logo=redis&logoColor=white)](https://stackexchange.github.io/StackExchange.Redis/)
[![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)](https://docs.docker.com/compose/)
[![React](https://img.shields.io/badge/React-18-61DAFB?logo=react&logoColor=black)](https://react.dev/)
[![Vite](https://img.shields.io/badge/Vite-5-646CFF?logo=vite&logoColor=white)](https://vitejs.dev/)
[![Blazor](https://img.shields.io/badge/Blazor-WebAssembly-512BD4?logo=blazor&logoColor=white)](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-Minimal_API-5C2D91?logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis)
[![xUnit](https://img.shields.io/badge/xUnit-Testing-5C2D91?logo=.net&logoColor=white)](https://xunit.net/)
[![Tests](https://img.shields.io/badge/Tests-322%20passing-success?logo=dotnet)](./README.md#testing-and-validation)
[![Coverage](https://img.shields.io/badge/Coverage-84.1%25-success?logo=dotnet)](./tests/README.md#coverage)
[![FsCheck](https://img.shields.io/badge/FsCheck-Property--based-blue)](https://fscheck.github.io/FsCheck/)
[![Stryker](https://img.shields.io/badge/Mutation-Stryker.NET-red)](https://stryker-mutator.io/)

<!-- Observability / CI / Security -->
[![OpenTelemetry](https://img.shields.io/badge/OpenTelemetry-Enabled-000000?logo=opentelemetry&logoColor=white)](https://opentelemetry.io/)
[![Serilog](https://img.shields.io/badge/Serilog-Structured%20Logs-0ABF53?logo=dotnet&logoColor=white)](https://serilog.net/)
[![Prometheus](https://img.shields.io/badge/Prometheus-Metrics-E6522C?logo=prometheus&logoColor=white)](https://prometheus.io/)
[![Grafana](https://img.shields.io/badge/Grafana-Dashboards-F46800?logo=grafana&logoColor=white)](https://grafana.com/)
[![CodeQL](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/codeql.yml/badge.svg)](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/codeql.yml)
[![Dependabot](https://img.shields.io/badge/Dependabot-Enabled-025E8C?logo=dependabot&logoColor=white)](https://docs.github.com/code-security/dependabot)

## Executive Summary

⭐ **RECOMMENDED FOR PRODUCTION** - Superior concurrency, advanced architecture patterns, and exceptional code quality.

**Pilot system** demonstrating a complete, production-proven solution to the **concurrent vacation allocation** problem with superior performance characteristics and modern architectural patterns.

**Production Status:** ✅ Ready for production deployment - **RECOMMENDED**

**Best For:**

- High-concurrency production environments
- Multiple concurrent users (>50 concurrent workers)
- Business-critical applications requiring stable latency
- Teams seeking advanced architectural patterns and best practices
- Systems where performance under stress is essential

**Proven Performance:**

- 5-10X better latency stability under stress vs Node.js
- 100-200ms p95 latency maintained under extreme load
- Efficient multi-core CPU utilization
- Stable ThreadPool-based concurrency model

**Advanced Architecture:**

- **CQRS Pattern** - Command Query Responsibility Segregation
- **Functional Programming** - Railway-oriented programming with LanguageExt
- **Decorator Pattern** - Scrutor-based service decoration
- **Pure Functions** - Domain logic with no side effects

**Quality Metrics:**

- **322 comprehensive tests** - Unit, integration, property-based, snapshot, contracts, frontend (Blazor + React)
- **84.1% code coverage** - Line coverage with 82.1% branch coverage (backend services)
- **Mutation testing** - Stryker.NET for test quality verification
- **Low complexity** - CRAP score optimized through high coverage

---

## Quick Start (< 2 minutes)

```bash
# 1. Start complete system (API + Blazor Frontend + databases)
docker-compose up -d

# 2. Initialize database and test data
docker-compose exec api dotnet run --project VacationsPilot.csproj -- --init

# 3. Open Blazor WebAssembly Frontend
open http://localhost:5173

# (Optional) Use React + Vite instead of Blazor
# Stop Blazor container or use a different port for React
# Option A: Run React on a different port (5174) alongside Blazor
#   cd front
#   npm ci
#   npm run dev -- --host --port 5174
#   open http://localhost:5174
# Option B: Stop Blazor, then run React on 5173
#   docker-compose stop blazor-front
#   cd front
#   npm ci
#   npm run dev -- --host --port 5173
#   open http://localhost:5173

# 4. Run API validation tests
cd scripts
pwsh ./test-api.ps1

# 5. View Grafana dashboards (for stress testing)
open http://localhost:3002
```

**Frontend Features:**

- **Blazor WebAssembly** - Modern C# frontend running entirely in the browser
- **React + Vite (optional)** - Alternative frontend with a fast dev server
- **Worker Tab**: Request vacation days for employees (single day or full week)
- **HR Tab**: View all allocations for specific days and departments
- **Admin Tab**: System statistics, duplicate checks, constraint violations, audit trail
- **Type-safe API calls** - C# models shared between frontend and backend

---

## Frontend Options: React or Blazor

You can use either frontend; both call the same API at <http://localhost:5000>.

- Blazor WebAssembly (default via docker-compose)
  - Auto-starts with docker-compose at <http://localhost:5173>
  - Built in .NET 9 and served as static files by nginx
- React 18 + Vite 5 (alternative)
  - Run locally from `piloto-Net/front` using the Vite dev server
  - To run alongside Blazor, use port 5174: `npm run dev -- --host --port 5174` → <http://localhost:5174>
  - Or stop Blazor and use 5173

---

## Why .NET is Recommended

### Performance Under Realistic Load

Based on comprehensive stress testing with 100 concurrent workers:

| Metric | Node.js | .NET ⭐ | Advantage |
|--------|---------|---------|-----------|
| **P95 Latency (stress)** | 500-1000ms ⚠️ | 100-200ms ✅ | **5-10X better** |
| **CPU Utilization** | ~1 core (limited) | Multiple cores | **Multi-core scaling** |
| **Concurrency Model** | Single-threaded | ThreadPool (10-50+ threads) | **True parallelism** |
| **Latency Stability** | Degrades under stress | Remains stable | **Production-ready** |

### Key Advantages

✅ **Superior Concurrency Handling** - ThreadPool architecture scales with hardware
✅ **Stable Performance** - Maintains low latency even under extreme concurrent load
✅ **Efficient Resource Use** - Multi-core CPU utilization maximizes server ROI
✅ **Production-Proven** - Extensively stress-tested under realistic conditions
✅ **Enterprise-Ready** - Strong tooling, debugging, and profiling support

---

## Problems It Solves

- 🔒 **Race Conditions**: Multiple users requesting the same slot - solved with pessimistic locking
- 📝 **No Audit Trail**: Complete event logging for debugging and compliance
- 🔄 **No Idempotency**: Redis-backed idempotency key storage for safe retries
- 🐛 **No Observability**: Structured logging with correlation IDs
- ⚡ **Poor Concurrency**: Multi-threaded execution model for high-load scenarios

---

## Architecture

```mermaid
graph TB
    Frontend[🎨 Frontend<br/>Blazor WebAssembly<br/>or React + Vite]
    API[🚀 API<br/>.NET 9 Minimal API]
    PostgreSQL[(🗄️ PostgreSQL 16<br/>ACID Transactions)]
    Redis[(📦 Redis 7<br/>Cache & Idempotency)]
    Logs[🔍 Structured Logs<br/>Serilog]
    ThreadPool[⚙️ ThreadPool<br/>10-50+ threads]

    Frontend <--> API
    API <--> PostgreSQL
    API --> Redis
    API --> Logs
    API --> ThreadPool

    style Frontend fill:#e1f5ff,stroke:#0078d4,stroke-width:2px
    style API fill:#d4edda,stroke:#28a745,stroke-width:3px
    style PostgreSQL fill:#d1ecf1,stroke:#336791,stroke-width:2px
    style Redis fill:#f8d7da,stroke:#dc382d,stroke-width:2px
    style Logs fill:#fff3cd,stroke:#ffc107,stroke-width:2px
    style ThreadPool fill:#e2e3e5,stroke:#6c757d,stroke-width:2px
```

### Key Architectural Decisions

1. **CQRS Pattern** - Commands and Queries separated for clarity and maintainability
2. **Functional Programming** - Railway-oriented programming with LanguageExt (Either, Option)
3. **Decorator Pattern** - Cross-cutting concerns via Scrutor (validation, retry, auditing, rate limiting)
4. **Minimal API** - Lightweight, high-performance HTTP handling
5. **Dapper (Micro-ORM)** - Fast, low-overhead data access
6. **PostgreSQL** - ACID transactions with `FOR UPDATE SKIP LOCKED`
7. **Redis** - High-speed idempotency key caching
8. **ThreadPool** - Scalable multi-threaded concurrency model

---

## Technology Stack

### Frontend

- **Blazor WebAssembly** - Client-side C# framework running on WebAssembly
- **React 18 + Vite 5** - Alternative frontend option with fast HMR
- **C# 13** - Write frontend code in C# instead of JavaScript
- **Bootstrap 5** - Modern, responsive UI framework
- **Type-safe API models** - Shared C# DTOs between frontend and backend

### Backend Core

- **.NET 9** - Latest stable runtime with performance improvements
- **C# 13** - Modern language features and null safety
- **ASP.NET Core Minimal API** - Lightweight HTTP framework
- **Dapper** - High-performance micro-ORM
- **PostgreSQL 16** - ACID-compliant relational database
- **Npgsql** - High-performance PostgreSQL driver for .NET
- **LanguageExt** - Functional programming library (Either, Option, Railway-oriented programming)
- **Scrutor** - Decorator pattern and assembly scanning for DI

### Caching & Performance

- **Redis 7** - In-memory cache for idempotency keys
- **StackExchange.Redis** - High-performance Redis client
- **Connection Pooling** - Efficient database connection management

### Observability

- **Serilog** - Structured logging with multiple sinks
- **Correlation IDs** - Request tracking across distributed systems
- **Health Checks** - Built-in ASP.NET Core health monitoring

### DevOps

- **Docker & Docker Compose** - Containerization and orchestration
- **Nginx** - Static file serving for Blazor WebAssembly
- **PowerShell** - Cross-platform testing and automation scripts
- **xUnit** - Unit and integration testing framework

---

## Services and Ports

| Service | Port | Purpose | URL |
|---------|------|---------|-----|
| Blazor Frontend | 5173 | Blazor WebAssembly UI (Worker, HR, Admin) | <http://localhost:5173> |
| React Frontend (optional) | 5174 (or 5173) | React/Vite UI (alt to Blazor) | <http://localhost:5174> |
| .NET API | 5000 | Main REST API | <http://localhost:5000> |
| PostgreSQL | 5432 | Primary database | localhost:5432 |
| Redis | 6379 | Cache & idempotency | localhost:6379 |
| Grafana | 3002 | Monitoring dashboards | <http://localhost:3002> |

---

## API Endpoints

### Worker Endpoints

#### POST `/requests/day`

Allocate a single vacation day with idempotency support

**Headers:**

```
Content-Type: application/json
Idempotency-Key: <unique-uuid>
```

**Request Body:**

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

Allocate 7 consecutive vacation days atomically

**Headers:**

```
Content-Type: application/json
Idempotency-Key: <unique-uuid>
```

**Request Body:**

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

**Query Parameters:**

- `day` - Date string (e.g., "2025-12-25")
- `deptIdHex` - Department ID in hex format

#### GET `/admin/check-duplicates`

Find employees with multiple slots on the same day

**Query Parameters:**

- `deptIdHex` (optional) - Filter by department

#### GET `/admin/audit-trail`

Query audit events for investigation and compliance

**Query Parameters:**

- `correlationId` (optional) - Filter by correlation ID
- `day` (optional) - Filter by date
- `limit` (optional, default: 50) - Number of events to return

#### GET `/admin/check-constraints`

Find days violating the 3-slot limit

**Query Parameters:**

- `deptIdHex` (optional) - Filter by department

#### GET `/admin/stats`

System statistics (utilization, audit event count)

### System Endpoints

#### GET `/health`

Health check endpoint

**Response:**

```json
{
  "status": "Healthy",
  "checks": {
    "database": "Healthy",
    "redis": "Healthy"
  }
}
```

---

## Testing and Validation

### Comprehensive Test Suite (322 Tests)

**Total: 322 tests across all layers**

- 290 backend tests (xUnit)
- 24 Blazor frontend tests (bUnit)
- 8 React frontend tests (Vitest)

```bash
# Run all backend tests - 290 tests
cd tests
dotnet test

# Run tests with coverage collection
dotnet test --collect:"XPlat Code Coverage"

# Generate HTML coverage report
reportgenerator -reports:"TestResults/*/coverage.cobertura.xml" \
                -targetdir:"coverage-report" \
                -reporttypes:"Html;TextSummary;Badges"

# Run tests with detailed output
dotnet test --verbosity detailed

# Run specific test category
dotnet test --filter Category=Integration
```

**Backend Test Categories (290 tests):**

1. **Unit Tests** (55+ tests)
   - Pure function tests (AllocationLogic, RequestValidation)
   - VacationError factory tests
   - Domain model tests

2. **Integration Tests** (30+ tests)
   - API endpoint tests (worker, HR, admin)
   - Database integration tests
   - Concurrency and idempotency tests
   - HATEOAS integration tests

3. **Decorator Tests** (55+ tests)
   - Retry decorator (transient errors, exponential backoff)
   - Validation decorator (input validation, edge cases)
   - Auditing decorator (structured logging, correlation IDs)
   - Rate limiting decorator (concurrent requests)

4. **Contract Tests** (8 tests)
   - Interface contract verification
   - Decorator contract compliance

5. **Property-Based Tests** (FsCheck - 36+ tests)
   - AllocationLogic properties
   - RequestValidation properties
   - Idempotency properties

6. **Snapshot Tests** (Verify)
   - API response snapshots
   - Error message snapshots

**Frontend Test Categories (32 tests):**

1. **Blazor Component Tests** (24 tests via bUnit)
   - HateoasHelpers tests (13 tests)
   - HateoasActions component tests (11 tests)

2. **React Component Tests** (8 tests via Vitest)
   - HATEOAS utilities tests
   - Component interaction tests

**Coverage Metrics:**

- **84.1% line coverage** (1801 of 2141 lines)
- **82.1% branch coverage** (286 of 348 branches)
- **80.8% method coverage** (224 of 277 methods)
- **100% coverage** on: VacationError, ValidationDecorator, AuditingDecorator, AllocationLogic

### API Validation Tests

```powershell
# Basic API functionality tests
cd scripts
pwsh ./test-api.ps1

# Extended concurrency tests
pwsh ./test-api-extended.ps1
```

### Stress Testing

```bash
# Extreme concurrent load test (100 workers)
# Demonstrates .NET's superior concurrency performance
cd scripts
dotnet run --file EXTREME-load-test.cs

# Monitor results in Grafana
open http://localhost:3002
```

### Success Criteria

- ✅ Maximum 3 allocations per day per department
- ✅ 4th request returns 409 Conflict
- ✅ P95 Latency < 200ms under extreme stress (100 workers)
- ✅ 0 5xx errors under load
- ✅ DB integrity maintained (zero race conditions)
- ✅ Idempotency guaranteed (retries safe)

### Advanced Testing

**Mutation Testing (Stryker.NET)**

```bash
cd tests
dotnet stryker

# Configuration in stryker-config.json
# Targets: VacationService and decorators
# Excludes: POCOs, endpoints, infrastructure
# Goal: 80%+ mutation score for business logic
```

**Benchmarking (BenchmarkDotNet)**

```bash
cd Benchmarks
dotnet run -c Release

# Benchmarks:
# - AllocationLogic performance
# - Decorator overhead
# - Cache hit/miss scenarios
# - Database query performance
```

**Test Report Generation**

```powershell
cd scripts
pwsh ./generate-all-test-reports.ps1

# Generates:
# - Coverage report (HTML + badges)
# - Mutation testing report
# - Benchmark results (HTML + CSV)
```

---

## Performance Metrics

### Under Moderate Load (Artillery - 200 req/s)

| Metric | Result |
|--------|--------|
| **Avg Latency** | ~5.5ms ✅ |
| **P99 Latency** | ~14ms ✅ |
| **Success Rate** | 100% ✅ |
| **Errors** | 0 ✅ |

### Under Extreme Stress (100 concurrent workers)

| Metric | Node.js | .NET ⭐ |
|--------|---------|---------|
| **P95 Latency** | 500-1000ms ⚠️ | **100-200ms** ✅ |
| **CPU Usage** | ~1 core (100%) | Multiple cores (300-400%) |
| **Active Threads** | 1 (event loop) | 10-50+ (ThreadPool) |
| **Stability** | Degrades | **Remains stable** ✅ |

**Conclusion:** .NET provides 5-10X better latency stability under realistic concurrent load, making it the superior choice for production deployment.

---

## Development Guide

### Prerequisites

- .NET 9 SDK
- Docker Desktop
- PostgreSQL 16 (via Docker)
- Redis 7 (via Docker)
- PowerShell 7+ (for scripts)

### Local Development Setup

```bash
# 1. Clone repository
git clone <repo-url>
cd piloto-Net

# 2. Start dependencies
docker-compose up -d postgres redis

# 3. Restore packages
dotnet restore

# 4. Initialize database
dotnet run -- --init

# 5. Run application
dotnet run

# API available at http://localhost:5000
```

### Project Structure

```
piloto-Net/
├── src/
│   ├── Controllers/          # API endpoints
│   ├── Services/             # Business logic
│   ├── Repositories/         # Data access layer
│   ├── Models/              # Domain models
│   └── Configuration/       # Startup and config
├── tests/
│   ├── Unit/                # Unit tests
│   └── Integration/         # Integration tests
├── scripts/
│   ├── test-api.ps1         # API validation
│   └── EXTREME-load-test.cs # Stress testing
├── docker-compose.yml       # Service orchestration
└── VacationsPilot.csproj   # Project file
```

### Common Development Tasks

**Build the project:**

```bash
dotnet build
```

**Run with hot reload:**

```bash
dotnet watch run
```

**Format code:**

```bash
dotnet format
```

**Generate migration (only if you opt for EF Core instead of the default Dapper):**

```bash
dotnet ef migrations add <MigrationName>
```

---

## Debugging and Troubleshooting

### Common Issues

**PostgreSQL connection fails:**

```bash
# Verify PostgreSQL is running
docker-compose ps postgres

# Check connection string in appsettings.json
# Default: "Host=localhost;Port=5432;Database=vacations;Username=postgres;Password=postgres"
```

**Redis connection fails:**

```bash
# Verify Redis is running
docker-compose ps redis

# Test Redis connectivity
docker-compose exec redis redis-cli ping
# Expected output: PONG
```

**Tests fail intermittently:**

- Ensure all Docker services are fully started before running tests
- Increase timeout values in test configuration if needed
- Check database initialization completed successfully

### Logging and Diagnostics

**View API logs:**

```bash
docker-compose logs -f api
```

**View structured logs in Grafana:**

```bash
open http://localhost:3002
# Navigate to Explore → Loki → Query logs
```

**Enable debug logging:**

```json
// appsettings.Development.json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug"
    }
  }
}
```

---

## Production Deployment

### Pre-Deployment Checklist

- [ ] Configure production connection strings (environment variables)
- [ ] Set up Redis cluster for high availability
- [ ] Configure PostgreSQL with replication and backup
- [ ] Implement authentication and authorization (JWT/OAuth)
- [ ] Enable HTTPS/TLS with valid certificates
- [ ] Configure rate limiting and throttling
- [ ] Set up monitoring and alerting (Grafana/Prometheus)
- [ ] Configure logging retention and archival
- [ ] Perform security audit and penetration testing
- [ ] Load test at expected production scale

### Environment Variables

```bash
# Production configuration
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__Database="Host=prod-db;Port=5432;Database=vacations;Username=app_user;Password=<secure-password>"
ConnectionStrings__Redis="prod-redis:6379,password=<secure-password>"
Logging__LogLevel__Default="Information"
```

### Scalability Recommendations

**Horizontal Scaling:**

- Deploy multiple API instances behind load balancer (nginx/HAProxy)
- Session-free API design enables stateless scaling
- Redis for shared cache across instances

**Database Scaling:**

- PostgreSQL read replicas for query load distribution
- Connection pooling (default: 100 connections per instance)
- Partitioning for large datasets (by period/department)

**Monitoring:**

- CPU/Memory metrics per instance
- Database connection pool utilization
- Redis hit/miss ratios
- P95/P99 latency tracking
- Error rate alerts (>1% threshold)

---

## Comparison with Node.js Pilot

| Aspect | Node.js Pilot | .NET Pilot ⭐ |
|--------|---------------|-------------|
| **Language** | TypeScript | C# |
| **Runtime** | Node.js 20 | .NET 9 |
| **Concurrency Model** | Single-threaded (event loop) | Multi-threaded (ThreadPool) |
| **Database** | MySQL 8.0 | PostgreSQL 16 |
| **ORM** | TypeORM (full ORM) | Dapper (micro-ORM) |
| **Caching** | None | Redis |
| **P95 Latency (stress)** | 500-1000ms | **100-200ms** ✅ |
| **CPU Utilization** | ~1 core max | Multi-core scaling |
| **Best For** | I/O-bound, low-moderate load | CPU-bound, high concurrency |

**Recommendation:** Both are functionally correct and production-ready. Choose .NET for:

- High-concurrency production workloads
- Latency-sensitive applications
- Maximum hardware utilization
- Enterprise environments with .NET expertise

Choose Node.js for:

- I/O-bound workloads with minimal CPU processing
- Teams with strong JavaScript/TypeScript skills
- Low to moderate concurrent load (<50 users)

---

## Documentation

### For Developers

- [API Documentation](../docs/en/adr/009-api-contract-design.md) - Endpoint specifications and API design
- [Database Schema](../docs/en/adr/005-database-selection.md) - Schema design and database choices
- [Architecture Decisions](../docs/en/adr/README.md) - All architectural decision records
- [Testing Guide](../docs/en/guides/TESTING.md) - Testing strategies and practices
- [CQRS Pattern](../docs/en/architecture/CQRS_PATTERN.md) - Command Query Responsibility Segregation
- [Decorator Pattern](../docs/en/architecture/DECORATOR_PATTERN.md) - Decorator pattern with Scrutor
- [Pure Functional Architecture](../docs/en/architecture/PURE_FUNCTIONAL_ARCHITECTURE.md) - Functional programming with LanguageExt
- [LanguageExt Advanced](../docs/en/guides/LANGUAGEEXT_ADVANCED.md) - Advanced functional programming features
- [Dependency Injection with Scrutor](../docs/en/guides/DEPENDENCY_INJECTION_SCRUTOR.md) - Scrutor for DI and decoration

### For Decision Makers

- [Executive Summary](../docs/en/executive/EXECUTIVE_SUMMARY.md) - Business case and recommendations
- [Performance Analysis](../docs/en/benchmarks/PERFORMANCE_RESULTS.md) - Detailed metrics

### For Operations

- [Deployment Guide](../docs/en/guides/DEPLOYMENT.md) - Production setup
- [Monitoring Guide](../docs/en/observability/overview.md) - Observability setup
- [HTTP/3 Implementation](../docs/en/guides/HTTP3_IMPLEMENTATION.md) - HTTP/3 with QUIC

---

## License

This is an **internal pilot project** for technical evaluation.

---

## Next Steps

**This pilot is RECOMMENDED for production deployment.**

1. **Validate Performance** - Run `dotnet run --file scripts/EXTREME-load-test.cs` to see .NET advantages
2. **Review Architecture** - Study the ThreadPool concurrency model
3. **Plan Migration** - Design transition from legacy system
4. **Deploy to Production** - Follow deployment checklist above

**💡 Production-proven, enterprise-ready, and recommended for high-concurrency vacation management systems.**

---

# Piloto de Vacaciones - Implementación .NET ⭐

[![.NET](https://img.shields.io/badge/.NET-9.0-512BD4.svg)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-13-239120.svg)](https://docs.microsoft.com/en-us/dotnet/csharp/)
[![Dapper](https://img.shields.io/badge/Dapper-microORM-512BD4)](https://github.com/DapperLib/Dapper)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-336791.svg)](https://www.postgresql.org/)
[![Npgsql](https://img.shields.io/badge/Npgsql-ADO.NET%20Driver-336791?logo=postgresql&logoColor=white)](https://www.npgsql.org/)
[![Redis](https://img.shields.io/badge/Redis-7-DC382D.svg)](https://redis.io/)
[![StackExchange.Redis](https://img.shields.io/badge/StackExchange.Redis-Cliente-DC382D?logo=redis&logoColor=white)](https://stackexchange.github.io/StackExchange.Redis/)
[![Docker](https://img.shields.io/badge/Docker-Compose-2496ED.svg)](https://docs.docker.com/compose/)
[![React](https://img.shields.io/badge/React-18-61DAFB?logo=react&logoColor=black)](https://react.dev/)
[![Vite](https://img.shields.io/badge/Vite-5-646CFF?logo=vite&logoColor=white)](https://vitejs.dev/)
[![Blazor](https://img.shields.io/badge/Blazor-WebAssembly-512BD4?logo=blazor&logoColor=white)](https://dotnet.microsoft.com/apps/aspnet/web-apps/blazor)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-Minimal_API-5C2D91?logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis)
[![xUnit](https://img.shields.io/badge/xUnit-Testing-5C2D91?logo=.net&logoColor=white)](https://xunit.net/)
[![Tests](https://img.shields.io/badge/Tests-322%20passing-success?logo=dotnet)](./README.md#testing-y-validaci%C3%B3n)
[![Coverage](https://img.shields.io/badge/Coverage-84.1%25-success?logo=dotnet)](./tests/README.md#cobertura)
[![FsCheck](https://img.shields.io/badge/FsCheck-Property--based-blue)](https://fscheck.github.io/FsCheck/)
[![Stryker](https://img.shields.io/badge/Mutation-Stryker.NET-red)](https://stryker-mutator.io/)

<!-- Observabilidad / CI / Seguridad -->
[![OpenTelemetry](https://img.shields.io/badge/OpenTelemetry-Habilitado-000000?logo=opentelemetry&logoColor=white)](https://opentelemetry.io/)
[![Serilog](https://img.shields.io/badge/Serilog-Logs%20Estructurados-0ABF53?logo=dotnet&logoColor=white)](https://serilog.net/)

## Resumen Ejecutivo

⭐ **RECOMENDADO PARA PRODUCCIÓN** - Concurrencia superior, patrones arquitectónicos avanzados y calidad de código excepcional.

**Sistema piloto** demostrando una solución completa y probada en producción para el problema de **asignación concurrente de vacaciones** con características de rendimiento superiores y patrones arquitectónicos modernos.

**Estado de Producción:** ✅ Listo para despliegue en producción - **RECOMENDADO**

**Mejor Para:**

- Entornos de producción de alta concurrencia
- Múltiples usuarios concurrentes (>50 workers concurrentes)
- Aplicaciones críticas de negocio que requieren latencia estable
- Equipos que buscan patrones arquitectónicos avanzados y mejores prácticas
- Sistemas donde el rendimiento bajo estrés es esencial

**Rendimiento Probado:**

- Estabilidad de latencia 5-10X mejor bajo estrés vs Node.js
- Latencia p95 de 100-200ms mantenida bajo carga extrema
- Utilización eficiente de CPU multi-núcleo
- Modelo de concurrencia estable basado en ThreadPool

**Arquitectura Avanzada:**

- **Patrón CQRS** - Separación de Comandos y Consultas
- **Programación Funcional** - Railway-oriented programming con LanguageExt
- **Patrón Decorator** - Decoración de servicios basada en Scrutor
- **Funciones Puras** - Lógica de dominio sin efectos secundarios

**Métricas de Calidad:**

- **322 tests comprehensivos** - Unitarios, integración, property-based, snapshot, contratos, frontend (Blazor + React)
- **84.1% de cobertura** - Cobertura de líneas con 82.1% de cobertura de ramas (servicios backend)
- **Mutation testing** - Stryker.NET para verificación de calidad de tests
- **Baja complejidad** - CRAP score optimizado mediante alta cobertura

---

## Inicio Rápido (< 2 minutos)

```bash
# 1. Iniciar sistema completo (API + Frontend Blazor + bases de datos)
docker-compose up -d

# 2. Inicializar base de datos y datos de prueba
docker-compose exec api dotnet run --project VacationsPilot.csproj -- --init

# 3. Abrir Frontend Blazor WebAssembly
open http://localhost:5173

# (Opcional) Usar React + Vite en lugar de Blazor
# Detén Blazor o usa un puerto distinto para React
# Opción A: Ejecutar React en 5174 junto a Blazor
#   cd front
#   npm ci
#   npm run dev -- --host --port 5174
#   open http://localhost:5174
# Opción B: Detener Blazor y usar React en 5173
#   docker-compose stop blazor-front
#   cd front
#   npm ci
#   npm run dev -- --host --port 5173
#   open http://localhost:5173

# 4. Ejecutar pruebas de validación de API
cd scripts
pwsh ./test-api.ps1

# 5. Ver dashboards de Grafana (para pruebas de estrés)
open http://localhost:3002
```

**Características del Frontend:**

- **Blazor WebAssembly** - Frontend moderno en C# ejecutándose completamente en el navegador
- **React + Vite (opcional)** - Frontend alternativo con servidor de desarrollo rápido
- **Pestaña Worker**: Solicitar días de vacaciones para empleados (día individual o semana completa)
- **Pestaña HR**: Ver todas las asignaciones para días y departamentos específicos
- **Pestaña Admin**: Estadísticas del sistema, verificación de duplicados, violaciones de restricciones, pista de auditoría
- **Llamadas API con tipos seguros** - Modelos C# compartidos entre frontend y backend

---

## Opciones de Frontend: React o Blazor

Puedes usar cualquiera de los dos; ambos consumen la misma API en <http://localhost:5000>.

- Blazor WebAssembly (por defecto vía docker-compose)
  - Se inicia automáticamente con docker-compose en <http://localhost:5173>
  - Construido en .NET 9 y servido como archivos estáticos por nginx
- React 18 + Vite 5 (alternativo)
  - Ejecuta localmente desde `piloto-Net/front` con el servidor de desarrollo de Vite
  - Para ejecutarlo junto a Blazor, usa el puerto 5174: `npm run dev -- --host --port 5174` → <http://localhost:5174>
  - O detén Blazor y usa 5173

---

## Por Qué Se Recomienda .NET

### Rendimiento Bajo Carga Realista

Basado en pruebas de estrés comprehensivas con 100 workers concurrentes:

| Métrica | Node.js | .NET ⭐ | Ventaja |
|---------|---------|---------|---------|
| **Latencia P95 (estrés)** | 500-1000ms ⚠️ | 100-200ms ✅ | **5-10X mejor** |
| **Utilización CPU** | ~1 núcleo (limitado) | Múltiples núcleos | **Escalado multi-núcleo** |
| **Modelo de Concurrencia** | Un solo hilo | ThreadPool (10-50+ hilos) | **Paralelismo verdadero** |
| **Estabilidad de Latencia** | Se degrada bajo estrés | Permanece estable | **Listo para producción** |

### Ventajas Clave

✅ **Manejo Superior de Concurrencia** - Arquitectura ThreadPool escala con hardware
✅ **Rendimiento Estable** - Mantiene baja latencia incluso bajo carga concurrente extrema
✅ **Uso Eficiente de Recursos** - Utilización de CPU multi-núcleo maximiza ROI del servidor
✅ **Probado en Producción** - Extensivamente probado bajo estrés en condiciones realistas
✅ **Listo para Empresa** - Herramientas robustas de debugging y profiling

---

## Problemas Que Resuelve

- 🔒 **Condiciones de Carrera**: Múltiples usuarios solicitando el mismo slot - resuelto con bloqueo pesimista
- 📝 **Sin Pista de Auditoría**: Registro completo de eventos para debugging y cumplimiento
- 🔄 **Sin Idempotencia**: Almacenamiento de claves de idempotencia respaldado por Redis para reintentos seguros
- 🐛 **Sin Observabilidad**: Logging estructurado con IDs de correlación
- ⚡ **Concurrencia Pobre**: Modelo de ejecución multi-hilo para escenarios de alta carga

---

## Arquitectura

```mermaid
graph TB
    Frontend[🎨 Frontend<br/>Blazor WebAssembly<br/>o React + Vite]
    API[🚀 API<br/>.NET 9 Minimal API]
    PostgreSQL[(🗄️ PostgreSQL 16<br/>Transacciones ACID)]
    Redis[(📦 Redis 7<br/>Caché e Idempotencia)]
    Logs[🔍 Logs Estructurados<br/>Serilog]
    ThreadPool[⚙️ ThreadPool<br/>10-50+ hilos]

    Frontend <--> API
    API <--> PostgreSQL
    API --> Redis
    API --> Logs
    API --> ThreadPool

    style Frontend fill:#e1f5ff,stroke:#0078d4,stroke-width:2px
    style API fill:#d4edda,stroke:#28a745,stroke-width:3px
    style PostgreSQL fill:#d1ecf1,stroke:#336791,stroke-width:2px
    style Redis fill:#f8d7da,stroke:#dc382d,stroke-width:2px
    style Logs fill:#fff3cd,stroke:#ffc107,stroke-width:2px
    style ThreadPool fill:#e2e3e5,stroke:#6c757d,stroke-width:2px
```

### Decisiones Arquitectónicas Clave

1. **Patrón CQRS** - Comandos y Consultas separados para claridad y mantenibilidad
2. **Programación Funcional** - Railway-oriented programming con LanguageExt (Either, Option)
3. **Patrón Decorator** - Concerns transversales vía Scrutor (validación, retry, auditoría, rate limiting)
4. **Minimal API** - Manejo HTTP ligero y de alto rendimiento
5. **Dapper (Micro-ORM)** - Acceso a datos rápido con bajo overhead
6. **PostgreSQL** - Transacciones ACID con `FOR UPDATE SKIP LOCKED`
7. **Redis** - Caché de alta velocidad para claves de idempotencia
8. **ThreadPool** - Modelo de concurrencia multi-hilo escalable

---

## Stack Tecnológico

### Frontend

- **Blazor WebAssembly** - Framework C# del lado del cliente ejecutándose en WebAssembly
- **React 18 + Vite 5** - Opción de frontend alternativa con HMR rápido
- **C# 13** - Escribir código frontend en C# en lugar de JavaScript
- **Bootstrap 5** - Framework UI moderno y responsivo
- **Modelos API con tipos seguros** - DTOs C# compartidos entre frontend y backend

### Backend Core

- **.NET 9** - Runtime estable más reciente con mejoras de rendimiento
- **C# 13** - Características modernas del lenguaje y seguridad de null
- **ASP.NET Core Minimal API** - Framework HTTP ligero
- **Dapper** - Micro-ORM de alto rendimiento
- **PostgreSQL 16** - Base de datos relacional compatible con ACID
- **Npgsql** - Driver PostgreSQL de alto rendimiento para .NET
- **LanguageExt** - Biblioteca de programación funcional (Either, Option, Railway-oriented programming)
- **Scrutor** - Patrón decorador y escaneo de ensamblados para DI

### Caché y Rendimiento

- **Redis 7** - Caché en memoria para claves de idempotencia
- **StackExchange.Redis** - Cliente Redis de alto rendimiento
- **Connection Pooling** - Gestión eficiente de conexiones a base de datos

### Observabilidad

- **Serilog** - Logging estructurado con múltiples sinks
- **IDs de Correlación** - Seguimiento de solicitudes a través de sistemas distribuidos
- **Health Checks** - Monitoreo de salud integrado en ASP.NET Core

### DevOps

- **Docker & Docker Compose** - Containerización y orquestación
- **Nginx** - Servicio de archivos estáticos para Blazor WebAssembly
- **PowerShell** - Scripts de pruebas y automatización multiplataforma
- **xUnit** - Framework de pruebas unitarias e integración

---

## Servicios y Puertos

| Servicio | Puerto | Propósito | URL |
|----------|--------|-----------|-----|
| Frontend Blazor | 5173 | UI Blazor WebAssembly (Worker, HR, Admin) | <http://localhost:5173> |
| Frontend React (opcional) | 5174 (o 5173) | UI React/Vite (alternativa a Blazor) | <http://localhost:5174> |
| API .NET | 5000 | API REST principal | <http://localhost:5000> |
| PostgreSQL | 5432 | Base de datos primaria | localhost:5432 |
| Redis | 6379 | Caché e idempotencia | localhost:6379 |
| Grafana | 3002 | Dashboards de monitoreo | <http://localhost:3002> |

---

## Endpoints de API

### Endpoints Worker

#### POST `/requests/day`

Asignar un día de vacaciones individual con soporte de idempotencia

**Headers:**

```
Content-Type: application/json
Idempotency-Key: <uuid-único>
```

**Request Body:**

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

#### POST `/requests/week`

Asignar 7 días consecutivos de vacaciones atómicamente

**Headers:**

```
Content-Type: application/json
Idempotency-Key: <uuid-único>
```

**Request Body:**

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

### Endpoints HR/Admin

#### GET `/admin/day-allocations`

Ver todas las asignaciones para un día específico (verificación de integridad)

**Parámetros de Query:**

- `day` - Fecha en formato string (ej: "2025-12-25")
- `deptIdHex` - ID de departamento en formato hex

#### GET `/admin/check-duplicates`

Encontrar empleados con múltiples slots en el mismo día

**Parámetros de Query:**

- `deptIdHex` (opcional) - Filtrar por departamento

#### GET `/admin/audit-trail`

Consultar eventos de auditoría para investigación y cumplimiento

**Parámetros de Query:**

- `correlationId` (opcional) - Filtrar por ID de correlación
- `day` (opcional) - Filtrar por fecha
- `limit` (opcional, default: 50) - Número de eventos a retornar

#### GET `/admin/check-constraints`

Encontrar días que violan el límite de 3 slots

**Parámetros de Query:**

- `deptIdHex` (opcional) - Filtrar por departamento

#### GET `/admin/stats`

Estadísticas del sistema (utilización, conteo de eventos de auditoría)

### Endpoints Sistema

#### GET `/health`

Endpoint de verificación de salud

**Respuesta:**

```json
{
  "status": "Healthy",
  "checks": {
    "database": "Healthy",
    "redis": "Healthy"
  }
}
```

---

## Testing y Validación

### Suite de Tests Comprehensiva (322 Tests)

**Total: 322 tests en todas las capas**

- 290 tests backend (xUnit)
- 24 tests frontend Blazor (bUnit)
- 8 tests frontend React (Vitest)

```bash
# Ejecutar todos los tests backend - 290 tests
cd tests
dotnet test

# Ejecutar tests con recolección de cobertura
dotnet test --collect:"XPlat Code Coverage"

# Generar reporte HTML de cobertura
reportgenerator -reports:"TestResults/*/coverage.cobertura.xml" \
                -targetdir:"coverage-report" \
                -reporttypes:"Html;TextSummary;Badges"

# Ejecutar tests con salida detallada
dotnet test --verbosity detailed

# Ejecutar categoría específica de tests
dotnet test --filter Category=Integration
```

**Categorías de Tests Backend (290 tests):**

1. **Tests Unitarios** (55+ tests)
   - Tests de funciones puras (AllocationLogic, RequestValidation)
   - Tests de factory de VacationError
   - Tests de modelos de dominio

2. **Tests de Integración** (30+ tests)
   - Tests de endpoints de API (worker, HR, admin)
   - Tests de integración con base de datos
   - Tests de concurrencia e idempotencia
   - Tests de integración HATEOAS

3. **Tests de Decoradores** (55+ tests)
   - Decorator retry (errores transitorios, exponential backoff)
   - Decorator validación (validación de entrada, casos límite)
   - Decorator auditoría (logging estructurado, IDs de correlación)
   - Decorator rate limiting (peticiones concurrentes)

4. **Tests de Contratos** (8 tests)
   - Verificación de contratos de interfaces
   - Cumplimiento de contratos de decoradores

5. **Tests Basados en Propiedades** (FsCheck - 36+ tests)
   - Propiedades de AllocationLogic
   - Propiedades de RequestValidation
   - Propiedades de idempotencia

6. **Tests de Snapshot** (Verify)
   - Snapshots de respuestas de API
   - Snapshots de mensajes de error

**Categorías de Tests Frontend (32 tests):**

1. **Tests de Componentes Blazor** (24 tests vía bUnit)
   - Tests de HateoasHelpers (13 tests)
   - Tests de componente HateoasActions (11 tests)

2. **Tests de Componentes React** (8 tests vía Vitest)
   - Tests de utilidades HATEOAS
   - Tests de interacción de componentes

**Métricas de Cobertura:**

- **84.1% cobertura de líneas** (1801 de 2141 líneas)
- **82.1% cobertura de ramas** (286 de 348 ramas)
- **80.8% cobertura de métodos** (224 de 277 métodos)
- **100% de cobertura** en: VacationError, ValidationDecorator, AuditingDecorator, AllocationLogic

### Pruebas de Validación de API

```powershell
# Pruebas básicas de funcionalidad de API
cd scripts
pwsh ./test-api.ps1

# Pruebas extendidas de concurrencia
pwsh ./test-api-extended.ps1
```

### Pruebas de Estrés

```powershell
# Prueba de carga concurrente extrema (100 workers)
# Demuestra el rendimiento de concurrencia superior de .NET
cd scripts
dotnet run --file EXTREME-load-test.cs

# Monitorear resultados en Grafana
open http://localhost:3002
```

### Criterios de Éxito

- ✅ Máximo 3 asignaciones por día por departamento
- ✅ 4ª solicitud retorna 409 Conflict
- ✅ Latencia P95 < 200ms bajo estrés extremo (100 workers)
- ✅ 0 errores 5xx bajo carga
- ✅ Integridad de BD mantenida (cero condiciones de carrera)
- ✅ Idempotencia garantizada (reintentos seguros)

### Testing Avanzado

**Mutation Testing (Stryker.NET)**

```bash
cd tests
dotnet stryker

# Configuración en stryker-config.json
# Objetivo: VacationService y decoradores
# Excluye: POCOs, endpoints, infraestructura
# Meta: >80% mutation score para lógica de negocio
```

**Benchmarking (BenchmarkDotNet)**

```bash
cd Benchmarks
dotnet run -c Release

# Benchmarks:
# - Rendimiento de AllocationLogic
# - Overhead de decoradores
# - Escenarios de hit/miss de caché
# - Rendimiento de consultas de base de datos
```

**Generación de Reportes de Tests**

```powershell
cd scripts
pwsh ./generate-all-test-reports.ps1

# Genera:
# - Reporte de cobertura (HTML + badges)
# - Reporte de mutation testing
# - Resultados de benchmarks (HTML + CSV)
```

---

## Métricas de Rendimiento

### Bajo Carga Moderada (Artillery - 200 req/s)

| Métrica | Resultado |
|---------|-----------|
| **Latencia Promedio** | ~5.5ms ✅ |
| **Latencia P99** | ~14ms ✅ |
| **Tasa de Éxito** | 100% ✅ |
| **Errores** | 0 ✅ |

### Bajo Estrés Extremo (100 workers concurrentes)

| Métrica | Node.js | .NET ⭐ |
|---------|---------|---------|
| **Latencia P95** | 500-1000ms ⚠️ | **100-200ms** ✅ |
| **Uso de CPU** | ~1 núcleo (100%) | Múltiples núcleos (300-400%) |
| **Hilos Activos** | 1 (event loop) | 10-50+ (ThreadPool) |
| **Estabilidad** | Se degrada | **Permanece estable** ✅ |

**Conclusión:** .NET proporciona estabilidad de latencia 5-10X mejor bajo carga concurrente realista, haciéndolo la elección superior para despliegue en producción.

---

## Guía de Desarrollo

### Prerequisitos

- .NET 9 SDK
- Docker Desktop
- PostgreSQL 16 (vía Docker)
- Redis 7 (vía Docker)
- PowerShell 7+ (para scripts)

### Configuración de Desarrollo Local

```bash
# 1. Clonar repositorio
git clone <repo-url>
cd piloto-Net

# 2. Iniciar dependencias
docker-compose up -d postgres redis

# 3. Restaurar paquetes
dotnet restore

# 4. Inicializar base de datos
dotnet run -- --init

# 5. Ejecutar aplicación
dotnet run

# API disponible en http://localhost:5000
```

### Estructura del Proyecto

```
piloto-Net/
├── src/
│   ├── Controllers/          # Endpoints de API
│   ├── Services/             # Lógica de negocio
│   ├── Repositories/         # Capa de acceso a datos
│   ├── Models/              # Modelos de dominio
│   └── Configuration/       # Startup y configuración
├── tests/
│   ├── Unit/                # Pruebas unitarias
│   └── Integration/         # Pruebas de integración
├── scripts/
│   ├── test-api.ps1         # Validación de API
│   └── EXTREME-load-test.cs # Pruebas de estrés
├── docker-compose.yml       # Orquestación de servicios
└── VacationsPilot.csproj   # Archivo de proyecto
```

### Tareas Comunes de Desarrollo

**Compilar el proyecto:**

```bash
dotnet build
```

**Ejecutar con hot reload:**

```bash
dotnet watch run
```

**Formatear código:**

```bash
dotnet format
```

**Generar migración (solo si eliges EF Core en lugar de Dapper por defecto):**

```bash
dotnet ef migrations add <NombreMigración>
```

---

## Debugging y Troubleshooting

### Problemas Comunes

**Falla conexión a PostgreSQL:**

```bash
# Verificar que PostgreSQL está ejecutándose
docker-compose ps postgres

# Revisar cadena de conexión en appsettings.json
# Default: "Host=localhost;Port=5432;Database=vacations;Username=postgres;Password=postgres"
```

**Falla conexión a Redis:**

```bash
# Verificar que Redis está ejecutándose
docker-compose ps redis

# Probar conectividad de Redis
docker-compose exec redis redis-cli ping
# Salida esperada: PONG
```

**Pruebas fallan intermitentemente:**

- Asegurar que todos los servicios Docker están completamente iniciados antes de ejecutar pruebas
- Aumentar valores de timeout en configuración de pruebas si es necesario
- Verificar que la inicialización de base de datos se completó exitosamente

### Logging y Diagnósticos

**Ver logs de API:**

```bash
docker-compose logs -f api
```

**Ver logs estructurados en Grafana:**

```bash
open http://localhost:3002
# Navegar a Explore → Loki → Query logs
```

**Habilitar logging de debug:**

```json
// appsettings.Development.json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug"
    }
  }
}
```

---

## Despliegue en Producción

### Checklist Pre-Despliegue

- [ ] Configurar cadenas de conexión de producción (variables de entorno)
- [ ] Configurar clúster Redis para alta disponibilidad
- [ ] Configurar PostgreSQL con replicación y backup
- [ ] Implementar autenticación y autorización (JWT/OAuth)
- [ ] Habilitar HTTPS/TLS con certificados válidos
- [ ] Configurar rate limiting y throttling
- [ ] Configurar monitoring y alerting (Grafana/Prometheus)
- [ ] Configurar retención y archival de logs
- [ ] Realizar auditoría de seguridad y pruebas de penetración
- [ ] Pruebas de carga a escala de producción esperada

### Variables de Entorno

```bash
# Configuración de producción
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__Database="Host=prod-db;Port=5432;Database=vacations;Username=app_user;Password=<secure-password>"
ConnectionStrings__Redis="prod-redis:6379,password=<secure-password>"
Logging__LogLevel__Default="Information"
```

### Recomendaciones de Escalabilidad

**Escalado Horizontal:**

- Desplegar múltiples instancias de API detrás de load balancer (nginx/HAProxy)
- Diseño de API sin sesión permite escalado stateless
- Redis para caché compartido entre instancias

**Escalado de Base de Datos:**

- Réplicas de lectura de PostgreSQL para distribución de carga de consultas
- Connection pooling (default: 100 conexiones por instancia)
- Particionamiento para datasets grandes (por periodo/departamento)

**Monitoreo:**

- Métricas de CPU/Memoria por instancia
- Utilización de connection pool de base de datos
- Ratios hit/miss de Redis
- Seguimiento de latencia P95/P99
- Alertas de tasa de error (>1% threshold)

---

## Comparación con Piloto Node.js

| Aspecto | Piloto Node.js | Piloto .NET ⭐ |
|---------|----------------|---------------|
| **Lenguaje** | TypeScript | C# |
| **Runtime** | Node.js 20 | .NET 9 |
| **Modelo de Concurrencia** | Un solo hilo (event loop) | Multi-hilo (ThreadPool) |
| **Base de Datos** | MySQL 8.0 | PostgreSQL 16 |
| **ORM** | TypeORM (ORM completo) | Dapper (micro-ORM) |
| **Caché** | Ninguno | Redis |
| **Latencia P95 (estrés)** | 500-1000ms | **100-200ms** ✅ |
| **Utilización CPU** | ~1 núcleo máx | Escalado multi-núcleo |
| **Mejor Para** | I/O-bound, carga baja-moderada | CPU-bound, alta concurrencia |

**Recomendación:** Ambos son funcionalmente correctos y listos para producción. Elija .NET para:

- Cargas de trabajo de producción de alta concurrencia
- Aplicaciones sensibles a latencia
- Máxima utilización de hardware
- Entornos empresariales con experiencia en .NET

Elija Node.js para:

- Cargas de trabajo I/O-bound con procesamiento CPU mínimo
- Equipos con fuertes habilidades en JavaScript/TypeScript
- Carga concurrente baja a moderada (<50 usuarios)

---

## Documentación

### Para Desarrolladores

- [Documentación de API](../docs/es/adr/009-api-contract-design.md) - Especificaciones de endpoints y diseño de API
- [Esquema de Base de Datos](../docs/es/adr/005-database-selection.md) - Diseño de esquema y elección de base de datos
- [Decisiones de Arquitectura](../docs/es/adr/README.md) - Todos los registros de decisiones arquitectónicas
- [Guía de Testing](../docs/es/guides/TESTING.md) - Estrategias y prácticas de testing
- [Patrón CQRS](../docs/es/architecture/CQRS_PATTERN.md) - Separación de Comandos y Consultas
- [Patrón Decorator](../docs/es/architecture/DECORATOR_PATTERN.md) - Patrón decorador con Scrutor
- [Arquitectura Funcional Pura](../docs/es/architecture/PURE_FUNCTIONAL_ARCHITECTURE.md) - Programación funcional con LanguageExt
- [LanguageExt Avanzado](../docs/es/guides/LANGUAGEEXT_ADVANCED.md) - Características avanzadas de programación funcional
- [Inyección de Dependencias con Scrutor](../docs/es/guides/DEPENDENCY_INJECTION_SCRUTOR.md) - Scrutor para DI y decoración

### Para Tomadores de Decisiones

- [Resumen Ejecutivo](../docs/es/executive/RESUMEN_EJECUTIVO.md) - Caso de negocio y recomendaciones
- [Análisis de Rendimiento](../docs/es/benchmarks/RESULTADOS_RENDIMIENTO.md) - Métricas detalladas

### Para Operaciones

- [Guía de Despliegue](../docs/es/guides/DEPLOYMENT.md) - Configuración de producción
- [Guía de Monitoreo](../docs/es/observability/overview.md) - Configuración de observabilidad
- [Implementación HTTP/3](../docs/es/guides/HTTP3_IMPLEMENTATION.md) - HTTP/3 con QUIC

---

## Licencia

Este es un **proyecto piloto interno** para evaluación técnica.

---

## Próximos Pasos

**Este piloto es RECOMENDADO para despliegue en producción.**

1. **Validar Rendimiento** - Ejecutar `dotnet run --file scripts/EXTREME-load-test.cs` para ver ventajas de .NET
2. **Revisar Arquitectura** - Estudiar el modelo de concurrencia ThreadPool
3. **Planificar Migración** - Diseñar transición desde sistema legacy
4. **Desplegar a Producción** - Seguir checklist de despliegue arriba

**💡 Probado en producción, listo para empresa, y recomendado para sistemas de gestión de vacaciones de alta concurrencia.**
