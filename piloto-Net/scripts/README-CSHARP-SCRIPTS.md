# C# Scripts Migration for piloto-Net

## Overview

This directory contains C# scripts (`.csx`) that replace PowerShell scripts (`.ps1`) for piloto-Net operations. The migration leverages .NET 10 and C# 13 capabilities to create maintainable, strongly-typed, cross-platform scripts.

## Why C# Scripts?

**Advantages over PowerShell:**
- ✅ **Strong typing**: Compile-time type checking
- ✅ **Cross-platform**: Runs on Windows, Linux, macOS
- ✅ **Full .NET ecosystem**: Access to all NuGet packages
- ✅ **Better IDE support**: IntelliSense, debugging, refactoring
- ✅ **Consistency**: Same language as the application
- ✅ **Modern C# features**: Top-level statements, pattern matching, async/await
- ✅ **No project file needed**: Self-contained `.csx` files

## Prerequisites

Install `dotnet-script` globally:

```bash
dotnet tool install -g dotnet-script
```

Verify installation:

```bash
dotnet script --version
```

## Script Structure

### Shared Utilities

Located in `Shared/` directory:

- **`TestHelpers.csx`**: API testing utilities
  - `TestRunner` class for organizing test results
  - `ApiPost()`, `ApiGet()` for HTTP requests
  - `NewEmployeeHex()` for generating test IDs
  - `TestApiHealth()` for health checks
  - Automatic SSL certificate validation bypass for self-signed certs

- **`DockerHelpers.csx`**: Docker and database utilities
  - `PostgreSqlQuery()` for executing PostgreSQL commands
  - `MySqlQuery()` for executing MySQL commands
  - `GetContainerStats()` for resource monitoring
  - `ResourceStats` class for tracking CPU/memory usage

### Available Scripts

#### Testing

- **`test-api.csx`** - API validation tests (migrated ✅)
  - Health endpoint
  - Day/week requests
  - Idempotency validation
  - Overbooking protection
  - Input validation
  - Database consistency checks

#### Data Management

- **`reset-test-data.csx`** - Reset test data to clean state (migrated ✅)
- **`initialize-test-data.csx`** - Initialize test data for benchmarks (migrated ✅)

#### Development

- **`generate-dev-cert.csx`** - Generate self-signed SSL certificate for HTTP/3 (migrated ✅)

#### Benchmarking (TODO)

- `benchmark-simple.csx` - Simple benchmark (pending migration)
- `benchmark-optimized.csx` - Optimized benchmark (pending migration)
- `run-benchmarks.csx` - Benchmark runner (pending migration)

#### Coverage & Reporting (TODO)

- `generate-coverage-report.csx` - Generate coverage reports (pending migration)
- `run-coverage-local.csx` - Run coverage locally (pending migration)
- `generate-all-test-reports.csx` - Generate all test reports (pending migration)

## Usage Examples

### Running Scripts

Execute with shebang (Linux/macOS):
```bash
./test-api.csx
```

Execute with dotnet-script:
```bash
dotnet script test-api.csx
```

Execute from anywhere:
```bash
cd piloto-Net/scripts
dotnet script test-api.csx
```

### API Testing

```bash
# Ensure piloto-Net is running
cd piloto-Net
docker-compose up -d

# Run API tests
cd scripts
dotnet script test-api.csx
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
dotnet script reset-test-data.csx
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
dotnet script generate-dev-cert.csx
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

| Script | Status | Notes |
|--------|--------|-------|
| `test-api.csx` | ✅ Migrated | Fully functional |
| `reset-test-data.csx` | ✅ Migrated | Adapted for PostgreSQL |
| `initialize-test-data.csx` | ✅ Migrated | Fixed for PostgreSQL |
| `generate-dev-cert.csx` | ✅ Migrated | Interactive prompts work |
| `benchmark-simple.csx` | ⏳ Pending | Complex async logic |
| `benchmark-optimized.csx` | ⏳ Pending | |
| `run-benchmarks.csx` | ⏳ Pending | |
| `test-api-extended.csx` | ⏳ Pending | |
| `test-api-dotnet.csx` | ⏳ Pending | |
| `generate-coverage-report.csx` | ⏳ Pending | |
| `run-coverage-local.csx` | ⏳ Pending | |
| `generate-all-test-reports.csx` | ⏳ Pending | |

## Common Patterns

### Loading Shared Utilities

```csharp
#!/usr/bin/env dotnet-script
#load "Shared/TestHelpers.csx"
#load "Shared/DockerHelpers.csx"
```

### Making API Calls

```csharp
var response = await ApiPost("https://localhost:5000/requests/day", new {
    periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    employeeIdHex = NewEmployeeHex(),
    day = "2025-11-01"
});

if (response.StatusCode == 200)
{
    Console.WriteLine($"Success! Status: {response.Body.Status}");
}
```

### Database Queries

```csharp
var query = @"
    SELECT COUNT(*) FROM day_slots
    WHERE status = 'ALLOCATED'
    AND day = '2025-11-01';
";

var result = await DockerHelpers.PostgreSqlQuery(query);
Console.WriteLine($"Allocated slots: {result.Trim()}");
```

### Test Organization

```csharp
var runner = new TestRunner();

// Add test results
runner.AddResult(
    "test name",
    conditionPassed,
    "optional detail"
);

// Print summary and exit
runner.PrintSummary();
Environment.Exit(runner.GetExitCode());
```

## Troubleshooting

### Script Won't Execute

**Problem**: Permission denied or shebang not recognized

**Solution**:
```bash
# Make executable (Linux/macOS)
chmod +x script.csx

# Or use dotnet-script explicitly
dotnet script script.csx
```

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
// Change in DockerHelpers.csx or pass custom name:
await DockerHelpers.PostgreSqlQuery(query, "your-container-name");
```

### dotnet-script Not Found

**Problem**: `command not found: dotnet-script`

**Solution**:
```bash
# Install globally
dotnet tool install -g dotnet-script

# Add to PATH (if needed)
export PATH="$PATH:$HOME/.dotnet/tools"  # Linux/macOS
$env:PATH += ";$HOME/.dotnet/tools"     # Windows PowerShell
```

## Contributing

When migrating new PowerShell scripts to C#:

1. Create `.csx` file with same base name
2. Add shebang: `#!/usr/bin/env dotnet-script`
3. Load shared utilities: `#load "Shared/TestHelpers.csx"`
4. Use `async/await` for all I/O operations
5. Use strongly-typed objects instead of hashtables
6. Add error handling with try/catch
7. Use `Environment.Exit(code)` for exit codes
8. Test thoroughly before committing
9. Update this README with migration status

## References

- [dotnet-script Documentation](https://github.com/dotnet-script/dotnet-script)
- [C# Scripting](https://learn.microsoft.com/en-us/archive/msdn-magazine/2016/january/essential-net-csharp-scripting)
- [Top-Level Statements](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/program-structure/top-level-statements)
- [C# 13 What's New](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-13)

## License

Same as parent project (MIT).
