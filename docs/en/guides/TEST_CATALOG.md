# Test Catalog - Complete Testing Reference

Last Updated: 2025-11-09

This document provides a comprehensive catalog of all tests across the three pilots, including locations, types, execution commands, and when to run each test suite.

---

## Table of Contents

- [Overview](#overview)
- [Test Organization](#test-organization)
- [Test Types by Pilot](#test-types-by-pilot)
  - [Piloto-0 (Baseline)](#piloto-0-baseline)
  - [Piloto-NodeJs](#piloto-nodejs)
  - [Piloto-Net](#piloto-net)
- [Test Execution Workflows](#test-execution-workflows)
- [Prerequisites and Setup](#prerequisites-and-setup)
- [Quick Reference](#quick-reference)

---

## Overview

The project implements comprehensive testing across three technology stacks:

```mermaid
graph TB
    subgraph "Test Coverage Across Pilots"
        P0["Piloto-0<br/>14 tests<br/>Mocha + Chai"]
        PN["Piloto-NodeJs<br/>32 tests<br/>Jest + Vitest"]
        PD["Piloto-Net<br/>322 tests<br/>xUnit + bUnit + FsCheck"]
    end

    P0 --> Legacy["Documents<br/>Legacy Patterns"]
    PN --> Modern["Modern<br/>Node.js Stack"]
    PD --> Advanced["Advanced<br/>.NET Stack"]

    style P0 fill:#f9d71c
    style PN fill:#68bc71
    style PD fill:#8b5cf6
```

### Test Statistics

| Pilot | Backend | Frontend | Load Tests | Total |
|-------|---------|----------|------------|-------|
| **Piloto-0** | 14 (Mocha) | 0 | 1 Artillery | 14 |
| **Piloto-NodeJs** | 32 (Jest) | 30 (Vitest) | 7 Artillery | 62 |
| **Piloto-Net** | 290 (xUnit) | 24 (bUnit) + 8 (Vitest) | 1 Artillery | 322 |
| **TOTAL** | **336** | **62** | **9** | **398** |

---

## Test Organization

```mermaid
graph LR
    subgraph "Test Types"
        UT[Unit Tests]
        IT[Integration Tests]
        CT[Component Tests]
        PT[Property Tests]
        MT[Mutation Tests]
        LT[Load Tests]
        BT[Benchmarks]
    end

    subgraph "Frameworks"
        Mocha["Mocha/Chai"]
        Jest["Jest"]
        Vitest["Vitest"]
        xUnit["xUnit"]
        bUnit["bUnit"]
        FsCheck["FsCheck"]
        Artillery["Artillery"]
    end

    UT --> Mocha
    UT --> Jest
    UT --> xUnit

    IT --> Jest
    IT --> xUnit

    CT --> Vitest
    CT --> bUnit

    PT --> FsCheck

    LT --> Artillery
```

---

## Test Types by Pilot

### Piloto-0 (Baseline)

**Technology**: Node.js + MongoDB + Express
**Purpose**: Document pre-modern patterns and architectural problems

#### Test Locations

```
piloto-0/
├── tests/
│   ├── unit/
│   │   ├── api.test.js          ← 14 tests (12 passing, 2 pending)
│   │   └── health.test.js       ← Health check test
│   └── artillery/
│       ├── opening-window.yml   ← Load test configuration
│       └── processors/
│           └── guaranteed.js    ← Artillery processor
```

#### Test Execution

```bash
# Navigate to pilot
cd piloto-0

# Ensure MongoDB is running
docker-compose up -d mongo

# Run all tests
npm test

# Run load tests
artillery run tests/artillery/opening-window.yml

# With Docker Artillery
docker-compose up artillery
```

#### Prerequisites

- MongoDB container running (`docker-compose up -d mongo`)
- Port 27017 available
- Node.js dependencies installed (`npm install`)

#### Test Focus

Tests demonstrate pre-modern architecture problems:

1. **Lack of Idempotence** - Duplicate allocations on retry
2. **No Capacity Verification** - Overbooking possible
3. **Non-Atomic Week Allocations** - Partial failures
4. **No Transaction Support** - Race conditions

#### When to Run

- After changes to baseline implementation
- To document problematic patterns
- Before comparing with modern implementations

---

### Piloto-NodeJs

**Technology**: Node.js 20 + TypeScript + MySQL + React + Vite
**Purpose**: Modern Node.js implementation with idempotency and transactions

#### Backend Test Locations

```
piloto-NodeJs/
├── api/
│   ├── tests/
│   │   ├── allocation.service.test.ts        ← 8 tests
│   │   ├── allocation.week.service.test.ts   ← 6 tests
│   │   ├── audit.service.test.ts             ← 4 tests
│   │   ├── integration/
│   │   │   ├── allocation.test.ts            ← 10 tests
│   │   │   └── admin.test.ts                 ← 4 tests
│   │   └── unit/
│   │       └── utils.test.ts                 ← Unit utilities
│   └── jest.config.js                        ← Jest configuration
│
└── tests/artillery/
    ├── opening-window.yml                    ← Opening day scenario
    ├── mixed-requests.yml                    ← Mixed day/week requests
    ├── high-load.yml                         ← High concurrency
    ├── stress-controlled.yml                 ← Controlled escalation
    ├── load-test-gradual.yml                 ← Gradual ramp-up
    ├── stress-test-opening.yml               ← Opening day stress
    └── sustained-load-test.yml               ← Long-duration load
```

#### Frontend Test Locations

```
piloto-NodeJs/front/
├── src/
│   ├── components/
│   │   └── *.test.tsx                        ← Component tests (minimal)
│   └── utils/
│       └── *.test.ts                         ← Utility tests (minimal)
└── vitest.config.ts                          ← Vitest configuration
```

#### Backend Test Execution

```bash
# Navigate to API directory
cd piloto-NodeJs/api

# Run all tests
npm test

# Run tests with coverage
npm run test:coverage

# Watch mode for development
npm run test:watch

# Run specific test file
npm test -- allocation.service.test.ts

# Run integration tests only
npm test -- integration/
```

#### Load Test Execution

```bash
# Start services
cd piloto-NodeJs
docker-compose up -d

# Run specific load test
docker-compose run --rm artillery run opening-window.yml
docker-compose run --rm artillery run high-load.yml

# Generate HTML report
docker-compose run --rm artillery run --output results.json opening-window.yml
artillery report results.json
```

#### Prerequisites

- **Unit Tests**: No dependencies
- **Integration Tests**: MySQL container running
- **Load Tests**: Full stack running (`docker-compose up -d`)

```bash
# For integration tests
docker-compose up -d mysql
export NODE_ENV=test
export DB_HOST=localhost
export DB_PORT=3306
```

#### Test Coverage

- **Unit Tests**: ~48% coverage (business logic)
- **Integration Tests**: All major endpoints
- **Load Tests**: 7 different scenarios

#### When to Run

- **Unit Tests**: Before every commit
- **Integration Tests**: Before PR merge
- **Load Tests**:
  - After performance optimizations
  - Before releases
  - Weekly scheduled runs

---

### Piloto-Net

**Technology**: .NET 9 + C# 13 + PostgreSQL + Redis + Blazor + React
**Purpose**: High-performance reference implementation with advanced testing

#### Backend Test Locations

```
piloto-Net/
├── tests/
│   ├── Tests.csproj                          ← Test project configuration
│   ├── IntegrationTests.cs                   ← 8 integration tests
│   ├── AdminEndpointsTests.cs                ← 12 admin tests
│   ├── VacationServiceTests.cs               ← 9 service tests
│   ├── FairTests.cs                          ← 1 fairness test
│   ├── HateoasIntegrationTests.cs            ← HATEOAS tests
│   │
│   ├── Domain/
│   │   ├── RequestValidationTests.cs         ← Validation logic
│   │   └── AllocationLogicTests.cs           ← Allocation logic
│   │
│   ├── Decorators/
│   │   ├── RetryDecoratorTests.cs            ← Retry logic
│   │   ├── RateLimitingDecoratorTests.cs     ← Rate limiting
│   │   ├── ValidationDecoratorTests.cs       ← Validation decorator
│   │   └── AuditingDecoratorTests.cs         ← Audit logging
│   │
│   ├── Contracts/
│   │   ├── IVacationServiceContractTests.cs  ← Interface compliance
│   │   └── DecoratorContractTests.cs         ← Decorator compliance
│   │
│   ├── Snapshots/
│   │   ├── ResponseSnapshotTests.cs          ← API response validation
│   │   ├── *.verified.txt                    ← Approved snapshots
│   │   └── *.received.txt                    ← New snapshots (temp)
│   │
│   ├── Hypermedia/
│   │   └── VacationLinkGeneratorTests.cs     ← HATEOAS link generation
│   │
│   └── artillery/
│       └── opening-window.yml                ← Load test
│
├── Benchmarks/
│   ├── Benchmarks.csproj                     ← Benchmark project
│   ├── AllocationLogicBenchmarks.cs          ← Pure function benchmarks
│   ├── RequestValidationBenchmarks.cs        ← Validation benchmarks
│   ├── IntegrationBenchmarks.cs              ← DB/Cache benchmarks
│   └── DecoratorOverheadBenchmarks.cs        ← Decorator overhead
│
├── blazor-front.Tests/
│   ├── blazor-front.Tests.csproj             ← Blazor test project
│   ├── HateoasHelpersTests.cs                ← 13 helper tests
│   └── HateoasActionsComponentTests.cs       ← 11 component tests
│
└── front/
    ├── vitest.config.ts                      ← Vitest configuration
    ├── src/
    │   ├── types/
    │   │   └── hateoas.test.ts               ← 18 HATEOAS utility tests
    │   ├── components/
    │   │   └── HateoasActions.test.tsx       ← 12 component tests
    │   └── test/
    │       └── setup.ts                      ← Vitest setup
```

#### Backend Test Execution

```bash
# Navigate to project root
cd piloto-Net

# Run ALL tests
dotnet test

# Run tests with coverage
dotnet test --collect:"XPlat Code Coverage"

# Run specific test project
dotnet test tests/Tests.csproj

# Run tests by category
dotnet test --filter "Category=Integration"
dotnet test --filter "Category=Property"
dotnet test --filter "Category=Contract"

# Run tests with detailed output
dotnet test --logger "console;verbosity=detailed"

# Generate coverage report
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"tests/TestResults/*/coverage.cobertura.xml" \
                -targetdir:"tests/coverage-report" \
                -reporttypes:Html
# View: tests/coverage-report/index.html
```

#### Frontend Test Execution

```bash
# Blazor Tests (bUnit)
cd piloto-Net/blazor-front.Tests
dotnet test

# React Tests (Vitest)
cd piloto-Net/front
npm test

# React tests with coverage
npm run test:coverage

# React tests with UI
npm run test:ui
```

#### Advanced Testing

##### Property-Based Testing (FsCheck)

```bash
# Run all property tests
cd piloto-Net/tests
dotnet test --filter "Category=Property"

# Run with detailed output
dotnet test --filter "Category=Property" --logger "console;verbosity=detailed"
```

**What it tests**: Invariants across thousands of random inputs
**Examples**:

- Week allocations always return 7 consecutive days
- Day validation accepts all future dates
- Capacity checks never allow > 3 slots per day

##### Mutation Testing (Stryker.NET)

```bash
# Full mutation testing run
cd piloto-Net/tests
dotnet stryker

# Quick run (baseline mode)
dotnet stryker --baseline

# Specific file
dotnet stryker --mutate "**/AllocationLogic.cs"

# With coverage analysis
dotnet stryker --with-coverage

# View report
# Open: tests/StrykerOutput/{timestamp}/reports/mutation-report.html
```

**What it tests**: Quality of tests themselves
**Goal**: 90%+ mutation score
**Duration**: 5-15 minutes

##### Snapshot Testing (Verify)

```bash
# Run snapshot tests
cd piloto-Net/tests
dotnet test --filter "ResponseSnapshotTests"

# Approve all new snapshots (PowerShell)
Get-ChildItem -Recurse -Filter "*.received.txt" | ForEach-Object {
    $verified = $_.FullName -replace "\.received\.txt$", ".verified.txt"
    Move-Item $_.FullName $verified -Force
}
```

**What it tests**: API response structure consistency
**Purpose**: Detect breaking changes in API contracts

##### Performance Benchmarks (BenchmarkDotNet)

```bash
# Run all benchmarks
cd piloto-Net/Benchmarks
dotnet run -c Release

# Export to multiple formats
dotnet run -c Release --exporters json html markdown csv

# View results
# Open: Benchmarks/BenchmarkDotNet.Artifacts/results/*.html
```

**What it tests**: Execution time and memory allocations
**Important**: Always run in `Release` mode
**Duration**: Varies by benchmark count

#### Load Test Execution

```bash
# Start full stack
cd piloto-Net
docker-compose up -d

# Wait for services to be ready
Start-Sleep -Seconds 10

# Run load test
docker-compose run --rm artillery run opening-window.yml

# Generate HTML report
docker-compose run --rm artillery run --output results.json opening-window.yml
artillery report results.json
```

#### Prerequisites

**Unit Tests** (no dependencies):

```bash
cd piloto-Net
dotnet restore
dotnet test
```

**Integration Tests** (requires databases):

```bash
# Start databases
docker-compose up -d postgres redis

# Run bootstrap to populate data
curl -sk -X POST https://localhost:5000/admin/bootstrap

# Run integration tests
dotnet test --filter "Category=Integration"
```

**Mutation Testing** (requires all unit tests passing):

```bash
cd tests
dotnet test  # Ensure all tests pass first
dotnet stryker
```

**Benchmarks** (requires Release build):

```bash
cd Benchmarks
dotnet build -c Release
dotnet run -c Release
```

#### Test Coverage

- **Unit Tests**: 84.1% coverage (core business logic)
- **Property Tests**: 36+ property-based tests
- **Integration Tests**: All endpoints covered
- **Component Tests**: Blazor (24 tests) + React (30 tests)
- **Mutation Score**: Target 90%+

#### When to Run

| Test Type | Trigger | Frequency |
|-----------|---------|-----------|
| **Unit Tests** | Before commit | Every change |
| **Integration Tests** | Before PR | Before merge |
| **Property Tests** | With unit tests | Every change |
| **Component Tests** | Frontend changes | As needed |
| **Snapshot Tests** | API contract changes | Before release |
| **Mutation Tests** | Weekly | Weekly schedule |
| **Benchmarks** | Performance work | After optimizations |
| **Load Tests** | Before release | Weekly + pre-release |

---

## Test Execution Workflows

### Pre-Commit Workflow

```mermaid
graph TD
    A[Code Changes] --> B{Which Pilot?}

    B -->|Piloto-0| C0[npm test]
    B -->|NodeJs| CN[npm test in api/]
    B -->|Net| CD[dotnet test]

    C0 --> D{All Pass?}
    CN --> D
    CD --> D

    D -->|Yes| E[Commit]
    D -->|No| F[Fix Tests]
    F --> A
```

### Pre-PR Workflow

```mermaid
graph TD
    A[Feature Complete] --> B[Run Unit Tests]
    B --> C[Run Integration Tests]
    C --> D{All Pass?}

    D -->|No| E[Fix Issues]
    E --> A

    D -->|Yes| F[Check Coverage]
    F --> G{Coverage OK?}

    G -->|No| H[Add Tests]
    H --> A

    G -->|Yes| I[Run Load Tests]
    I --> J[Create PR]
```

### Pre-Release Workflow

```mermaid
graph TD
    A[Release Candidate] --> B[Full Test Suite]

    B --> C[Unit Tests]
    B --> D[Integration Tests]
    B --> E[Component Tests]
    B --> F[Load Tests]
    B --> G[Benchmarks]

    C --> H{All Pass?}
    D --> H
    E --> H
    F --> H
    G --> H

    H -->|No| I[Fix Critical Issues]
    I --> A

    H -->|Yes| J[Mutation Tests]
    J --> K{Score > 90%?}

    K -->|No| L[Improve Tests]
    L --> A

    K -->|Yes| M[Snapshot Tests]
    M --> N{No Breaking Changes?}

    N -->|No| O[Document Changes]
    N -->|Yes| O

    O --> P[Release]
```

---

## Prerequisites and Setup

### Piloto-0 Prerequisites

```bash
# Install dependencies
cd piloto-0
npm install

# Start MongoDB
docker-compose up -d mongo

# Verify MongoDB is running
docker ps | grep mongo
```

### Piloto-NodeJs Prerequisites

```bash
# Install API dependencies
cd piloto-NodeJs/api
npm install

# Install frontend dependencies
cd ../front
npm install

# Start databases for integration tests
cd ..
docker-compose up -d mysql

# Verify database is ready
docker logs nodejs-mysql --tail 20
```

### Piloto-Net Prerequisites

```bash
# Restore .NET dependencies
cd piloto-Net
dotnet restore

# Install frontend dependencies
cd front
npm install

# Start databases for integration tests
cd ..
docker-compose up -d postgres redis

# Bootstrap test data
curl -sk -X POST https://localhost:5000/admin/bootstrap

# Verify services are ready
docker ps | grep -E "postgres|redis"
```

### Global Tools

```bash
# Install Artillery globally (for all pilots)
npm install -g artillery

# Install ReportGenerator for coverage reports (.NET)
dotnet tool install -g dotnet-reportgenerator-globaltool

# Install Stryker.NET for mutation testing
dotnet tool install -g dotnet-stryker

# Verify installations
artillery --version
reportgenerator --version
dotnet stryker --version
```

---

## Quick Reference

### Quick Commands by Pilot

#### Piloto-0

```bash
cd piloto-0
npm test                                      # Unit tests
artillery run tests/artillery/opening-window.yml  # Load test
```

#### Piloto-NodeJs

```bash
cd piloto-NodeJs/api
npm test                                      # Unit tests
npm run test:coverage                         # With coverage
npm run test:watch                            # Watch mode

cd ../
docker-compose run --rm artillery run opening-window.yml  # Load test
```

#### Piloto-Net

```bash
cd piloto-Net

# Backend tests
dotnet test                                   # All tests
dotnet test --filter "Category=Integration"   # Integration only
dotnet test --collect:"XPlat Code Coverage"   # With coverage

# Frontend tests
cd blazor-front.Tests && dotnet test          # Blazor tests
cd ../front && npm test                       # React tests

# Advanced testing
cd tests && dotnet stryker                    # Mutation testing
cd ../Benchmarks && dotnet run -c Release     # Benchmarks

# Load tests
cd ..
docker-compose run --rm artillery run opening-window.yml
```

### Test Result Locations

| Pilot | Test Type | Result Location |
|-------|-----------|-----------------|
| **Piloto-0** | Unit | Console only |
| **Piloto-0** | Load | Console + Artillery JSON |
| **NodeJs** | Unit | Console + Jest HTML |
| **NodeJs** | Coverage | `api/coverage/` |
| **NodeJs** | Load | Console + Artillery JSON |
| **Net** | Unit | `tests/TestResults/*.trx` |
| **Net** | Coverage | `tests/coverage-report/index.html` |
| **Net** | Mutation | `tests/StrykerOutput/{timestamp}/reports/` |
| **Net** | Benchmarks | `Benchmarks/BenchmarkDotNet.Artifacts/results/` |
| **Net** | Snapshots | `tests/Snapshots/*.verified.txt` |
| **Net** | Load | Console + Artillery JSON |

### Test Files to Version Control

✅ **DO Commit**:

- All `*.test.ts`, `*.test.tsx`, `*.test.js` files
- All `*Tests.cs` files
- Test configuration files (`jest.config.js`, `vitest.config.ts`, `Tests.csproj`)
- Artillery YAML files
- Snapshot `*.verified.txt` files

❌ **DO NOT Commit**:

- `TestResults/` directories
- `coverage/` directories
- `StrykerOutput/` directories
- `BenchmarkDotNet.Artifacts/` directories
- Snapshot `*.received.txt` files

### Coverage Goals

| Pilot | Target | Current | Scope |
|-------|--------|---------|-------|
| Piloto-0 | N/A | N/A | Legacy (documents problems) |
| NodeJs | 60%+ | ~48% | Business logic only |
| Net | 80%+ | 84.1% | Services and pure functions |

### Mutation Score Targets

| Module | Target | Current |
|--------|--------|---------|
| AllocationLogic | 90%+ | TBD |
| RequestValidation | 85%+ | TBD |
| Overall | 80%+ | TBD |

---

## Related Documentation

- [Complete Testing Guide](./TESTING.md) - In-depth testing procedures
- [Deployment Guide](./DEPLOYMENT.md) - Deployment procedures
- [Architecture Overview](../architecture/OVERVIEW.md) - System architecture
- [ADR-027](../adr/027-fscheck-property-based-testing.md) - Property-Based Testing decision
- [ADR-028](../adr/028-stryker-mutation-testing.md) - Mutation Testing decision
- [ADR-033](../adr/033-vitest-react-frontend-testing.md) - Vitest decision
- [ADR-034](../adr/034-bunit-blazor-component-testing.md) - bUnit decision

---

For questions or issues with tests, see:

- [Testing Guide](./TESTING.md) for detailed procedures
- [CLAUDE.md](../../CLAUDE.md) for testing policies
- Project README files in each pilot directory
