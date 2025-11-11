# C# Scripts Migration for piloto-Net

## Overview

This directory contains file-based C# programs (`.cs`) that replace PowerShell scripts (`.ps1`) for piloto-Net operations. The migration leverages .NET 10 and C# 14 capabilities to create maintainable, strongly-typed, cross-platform tooling without auxiliary project files.

## Why C# Scripts?

**Advantages over PowerShell:**

- ✅ **Strong typing**: Compile-time type checking
- ✅ **Cross-platform**: Runs on Windows, Linux, macOS
- ✅ **Full .NET ecosystem**: Access to all NuGet packages
- ✅ **Better IDE support**: IntelliSense, debugging, refactoring
- ✅ **Consistency**: Same language as the application
- ✅ **Modern C# features**: Top-level statements, pattern matching, async/await
- ✅ **No project file needed**: Single-file `.cs` apps using C# file-based programs (`dotnet run --file`)

## Script Structure

### Shared Utilities

Located in `Shared/ScriptSupport/` (compiled at runtime via `#:project Shared/ScriptSupport`):

- **`ScriptGlobals.cs`**
  - `ApiPost`, `ApiGet`, `NewEmployeeHex`, and `TestApiHealth`
  - `TestRunner` and `TestResult` helpers for consistent reporting
  - `HttpClientFactory` with relaxed certificate validation for local HTTPS testing

- **`DockerHelpers.cs`**
  - `PostgreSqlQuery()` for executing PostgreSQL commands inside Docker
  - `MySqlQuery()` for executing MySQL commands inside Docker
  - Shared `ContainerStats`/`ResourceStats` models for benchmark telemetry

### Available Scripts

#### Testing

- **`test-api.cs`** - API validation tests (migrated ✅)
  - Health endpoint
  - Day/week requests
  - Idempotency validation
  - Overbooking protection
  - Input validation
  - Database consistency checks

#### Data Management

- **`reset-test-data.cs`** - Reset test data to clean state (migrated ✅)
- **`initialize-test-data.cs`** - Initialize test data for benchmarks (migrated ✅)

#### Development

- **`generate-dev-cert.cs`** - Generate self-signed SSL certificate for HTTP/3 (migrated ✅)

#### Benchmarking

- **`benchmark-simple.cs`** - Simple benchmark (migrated ✅)
  - Load testing with multiple concurrent users
  - Resource monitoring (CPU/memory)
  - Response time analysis
  - Failure point detection
- **`benchmark-optimized.cs`** - Optimized benchmark for multi-core (migrated ✅)
  - Hardware configuration detection
  - Staggered request distribution
  - Core efficiency calculation
  - Throughput analysis
- **`run-benchmarks.cs`** - Comparative benchmark (Node.js vs .NET) (migrated ✅)
  - Sequential performance testing
  - Concurrency testing
  - Cross-platform comparison

#### Extended Testing

- **`test-api-extended.cs`** - Extended concurrency and DB validation (migrated ✅)
  - Concurrent request testing per day
  - Database integrity validation
  - Bootstrap integration
  - Slot capacity verification
- **`test-api-dotnet.cs`** - Alternative API configuration tests (migrated ✅)
  - SQLite configuration testing
  - Alternative port testing (8080)
  - Comprehensive endpoint validation

#### Coverage & Reporting (Kept as PowerShell)

- `generate-coverage-report.ps1` - Generate coverage reports
- `run-coverage-local.ps1` - Run coverage locally
- `generate-all-test-reports.ps1` - Generate all test reports

**Note**: Coverage and reporting scripts remain in PowerShell as they are build-time development tools with complex .NET CLI interactions and file system operations. Migration to C# would not provide significant benefits for these infrequently-run tools.

## Usage Examples

### Running Scripts

Run from the repository root (Windows, macOS, Linux):

```bash
dotnet run --file piloto-Net/scripts/test-api.cs
```

From inside the `scripts/` folder you can omit the path:

```bash
cd piloto-Net/scripts
dotnet run --file test-api.cs
```

On Unix shells you can add execute permission and rely on the shebang:

```bash
chmod +x test-api.cs
./test-api.cs
```

### API Testing

```bash
# Ensure piloto-Net is running
cd piloto-Net
docker-compose up -d

# Run API tests
cd scripts
dotnet run --file test-api.cs
```

Expected output:

```
🔄 Preparing test data...
✅ Test data created successfully
[PASS] health endpoint
[PASS] day request success (2025-11-01 EMP)
[PASS] idempotency same key returns same result
...
============ RESUMEN ============
health endpoint                                                           OK
day request success (2025-11-01 EMP)                                      OK
...
Passed 8/8
✅ All tests passed
```

### Reset Test Data

```bash
dotnet run --file reset-test-data.cs
```

Output:

```
🔄 Reseteando datos de testing...
 Reset completo: | available_slots
-----------------+-----------------
                 |             100
✅ Datos reseteados - listos para testing
```

### Generate Development Certificate

```bash
dotnet run --file generate-dev-cert.cs
```

Output:

```
🔐 Generating self-signed certificate...
✅ Certificate generated successfully!

📋 Certificate details:
   Path: ./https/aspnetapp.pfx
   Password: YourSecurePassword123

🚀 To use this certificate with Docker:
   1. Update docker-compose.yml to mount the certificate
   2. Set environment variables:
      ASPNETCORE_Kestrel__Certificates__Default__Path=/https/aspnetapp.pfx
      ASPNETCORE_Kestrel__Certificates__Default__Password=YourSecurePassword123

✅ HTTP/3 will be enabled when certificate is available
```

## Migration Status

### ✅ Phase 1: Core Scripts (Completed)

| Script | Lines | Status | Notes |
|--------|-------|--------|-------|
| `test-api.cs` | ~240 | ✅ Migrated | Full API validation suite |
| `reset-test-data.cs` | ~40 | ✅ Migrated | PostgreSQL syntax |
| `initialize-test-data.cs` | ~60 | ✅ Migrated | PostgreSQL syntax with generate_series |
| `generate-dev-cert.cs` | ~110 | ✅ Migrated | Interactive certificate generation |

### ✅ Phase 2: Benchmarking Scripts (Completed)

| Script | Lines | Status | Notes |
|--------|-------|--------|-------|
| `benchmark-simple.cs` | ~490 | ✅ Migrated | Task-based concurrency |
| `benchmark-optimized.cs` | ~460 | ✅ Migrated | Multi-core optimizations |
| `run-benchmarks.cs` | ~280 | ✅ Migrated | Cross-platform comparison |

### ✅ Phase 3: Extended Testing (Completed)

| Script | Lines | Status | Notes |
|--------|-------|--------|-------|
| `test-api-extended.cs` | ~200 | ✅ Migrated | Concurrency + DB validation |
| `test-api-dotnet.cs` | ~180 | ✅ Migrated | Alternative config testing |

### ⚠️ Build Tools (Kept as PowerShell)

| Script | Status | Reason |
|--------|--------|--------|
| `generate-coverage-report.ps1` | Not migrated | Complex .NET CLI integration |
| `run-coverage-local.ps1` | Not migrated | Docker + reportgenerator workflow |
| `generate-all-test-reports.ps1` | Not migrated | Multi-tool orchestration |

**Summary**: 9/12 scripts migrated (75%). The 3 remaining scripts are build-time development tools that are better suited to PowerShell due to complex CLI interactions.

## Troubleshooting

### SSL Certificate Errors

**Problem**: `The SSL connection could not be established`

**Solution**: The scripts automatically bypass SSL validation for self-signed certificates. Ensure `HttpClientFactory.Create()` is used for all HTTP requests.

### Docker Container Not Found

**Problem**: `Error response from daemon: No such container`

**Solution**:

```bash
# Check container names
docker ps

# Update container name in script if different
// Change in DockerHelpers.cs or pass custom name:
await DockerHelpers.PostgreSqlQuery(query, "your-container-name");
```

## References

- [dotnet run --file (file-based apps)](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-run#run-a-specific-source-file)
- [Build file-based C# programs](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/tutorials/file-based-programs)
- [C# preprocessor directives for file-based apps](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/preprocessor-directives#file-based-apps)

## License

Same as parent project (MIT).
