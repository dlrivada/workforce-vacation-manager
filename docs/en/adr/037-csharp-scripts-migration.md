# ADR-037: Migrate PowerShell Scripts to C# Scripts

**Status:** Accepted
**Date:** 2025-01-09
**Deciders:** Development Team
**Technical Story:** Replace PowerShell scripts with C# scripts using dotnet-script to leverage .NET 10 and C# 13 capabilities

## Context and Problem Statement

The piloto-Net project has accumulated 12 PowerShell scripts for testing, benchmarking, data management, and development tasks. While PowerShell works well on Windows, it presents several limitations:

1. **Cross-platform inconsistency**: PowerShell Core behavior differs between Windows/Linux/macOS
2. **Weak typing**: Runtime type checking leads to errors discovered late
3. **Limited IDE support**: Poor IntelliSense and debugging compared to C#
4. **Language fragmentation**: Developers must context-switch between C# (app code) and PowerShell (scripts)
5. **Dependency management**: NuGet packages are harder to use in PowerShell
6. **Maintenance burden**: Script logic duplicates patterns already in C# codebase

Given that piloto-Net uses .NET 10 and C# 13, we can leverage modern C# scripting capabilities via `dotnet-script` to create strongly-typed, maintainable scripts in the same language as our application.

## Decision Drivers

- **Type safety**: Compile-time checking for script logic
- **Developer experience**: Single language for app and scripts
- **Cross-platform consistency**: Identical behavior on all platforms
- **Tooling**: IntelliSense, debugging, refactoring support
- **Maintainability**: Easier to evolve alongside app code
- **Modern features**: async/await, pattern matching, top-level statements
- **Ecosystem access**: Full NuGet package ecosystem
- **No project files**: Self-contained `.csx` files like PowerShell `.ps1`

## Considered Options

### Option 1: Keep PowerShell Scripts

**Pros:**

- No migration effort
- Team familiarity with PowerShell
- Works well on Windows

**Cons:**

- ❌ Weak typing (runtime errors)
- ❌ Cross-platform inconsistencies
- ❌ Poor IDE support
- ❌ Language fragmentation
- ❌ Limited NuGet integration
- ❌ Hard to share code with app

### Option 2: Bash Scripts

**Pros:**

- Universal on Linux/macOS
- Simple syntax for system tasks

**Cons:**

- ❌ Even weaker typing than PowerShell
- ❌ Poor Windows support
- ❌ No access to .NET ecosystem
- ❌ Limited structured data handling
- ❌ Completely different language from C#

### Option 3: C# Console Applications (with .csproj)

**Pros:**

- Full C# language features
- Strong typing
- Excellent tooling

**Cons:**

- ❌ Requires `.csproj` files
- ❌ Compilation step needed
- ❌ More boilerplate than scripts
- ❌ Slower iteration (edit-compile-run)
- ❌ Overkill for simple tasks

### Option 4: C# Scripts with dotnet-script (.csx files) ✅

```csharp
#!/usr/bin/env dotnet-script
#load "Shared/TestHelpers.csx"

var response = await ApiPost("https://localhost:5000/requests/day", new {
    periodIdHex = "aaaaa...",
    deptIdHex = "bbbbb...",
    employeeIdHex = NewEmployeeHex(),
    day = "2025-11-01"
});

Console.WriteLine($"Status: {response.StatusCode}");
Environment.Exit(response.StatusCode == 200 ? 0 : 1);
```

**Pros:**

- ✅ Strong typing with compile-time checking
- ✅ Same language as application
- ✅ Cross-platform consistency
- ✅ Excellent IDE support
- ✅ Full NuGet ecosystem access
- ✅ Modern C# features (C# 13)
- ✅ No `.csproj` needed
- ✅ Top-level statements (minimal boilerplate)
- ✅ Can `#load` shared utilities
- ✅ Shebang support (`#!/usr/bin/env dotnet-script`)
- ✅ Fast iteration (no compilation step)

**Cons:**

- ⚠️ Requires `dotnet-script` global tool
- ⚠️ Migration effort

## Decision Outcome

**Chosen option: Option 4 - C# Scripts with dotnet-script**

We migrate all PowerShell scripts to C# scripts (`.csx`) using the `dotnet-script` global tool.

### Implementation Strategy

**Phase 1: Infrastructure & Core Scripts** (Completed)

1. Install `dotnet-script` globally: `dotnet tool install -g dotnet-script`
2. Create shared utilities:
   - `scripts/Shared/TestHelpers.csx` - API testing utilities
   - `scripts/Shared/DockerHelpers.csx` - Docker/database operations
3. Migrate core scripts:
   - `test-api.csx` - API validation tests
   - `reset-test-data.csx` - Reset test data
   - `initialize-test-data.csx` - Initialize benchmark data
   - `generate-dev-cert.csx` - SSL certificate generation

**Phase 2: Benchmarking & Reporting** (Pending)
4. Migrate benchmark scripts:

- `benchmark-simple.csx`
- `benchmark-optimized.csx`
- `run-benchmarks.csx`

5. Migrate coverage/reporting scripts:
   - `generate-coverage-report.csx`
   - `run-coverage-local.csx`
   - `generate-all-test-reports.csx`
6. Migrate extended testing scripts:
   - `test-api-extended.csx`
   - `test-api-dotnet.csx`

**Phase 3: Cleanup & Documentation**
7. Move PowerShell scripts to `.backup/scripts-ps1-{date}/`
8. Update `piloto-Net/README.md`
9. Update `CLAUDE.md` conventions
10. Update guides referencing PowerShell scripts

### Implementation Guidelines

1. **File naming**: Use `.csx` extension (C# Script)

   ```bash
   test-api.ps1  →  test-api.csx
   ```

2. **Shebang for Linux/macOS**:

   ```csharp
   #!/usr/bin/env dotnet-script
   ```

3. **Loading shared utilities**:

   ```csharp
   #load "Shared/TestHelpers.csx"
   #load "Shared/DockerHelpers.csx"
   ```

4. **NuGet packages** (if needed):

   ```csharp
   #r "nuget: Newtonsoft.Json, 13.0.3"
   ```

5. **Async/await** for all I/O:

   ```csharp
   var response = await ApiPost(url, body);
   ```

6. **Strong typing** instead of hashtables:

   ```csharp
   // PowerShell:
   $body = @{ periodIdHex = "aaa"; day = "2025-01-01" }

   // C#:
   var body = new { periodIdHex = "aaa", day = "2025-01-01" };
   ```

7. **Exit codes**:

   ```csharp
   Environment.Exit(success ? 0 : 1);
   ```

### Shared Utilities Structure

**`Shared/TestHelpers.csx`**:

- `TestRunner` class for organizing test results
- `ApiPost(url, body, headers)` - HTTP POST with SSL bypass
- `ApiGet(url, headers)` - HTTP GET with SSL bypass
- `NewEmployeeHex()` - Generate test employee IDs
- `TestApiHealth(baseUrl)` - Health check helper
- `ApiResponse` class for structured responses

**`Shared/DockerHelpers.csx`**:

- `PostgreSqlQuery(query, container)` - Execute PostgreSQL commands
- `MySqlQuery(query, container)` - Execute MySQL commands
- `GetContainerStats(container)` - Get CPU/memory stats
- `ResourceStats` class for tracking metrics

### Positive Consequences

✅ **Strong typing**: Errors caught at compile-time, not runtime
✅ **Better IDE support**: IntelliSense, Go To Definition, refactoring
✅ **Single language**: No context-switching between C# and PowerShell
✅ **Cross-platform**: Identical behavior on Windows, Linux, macOS
✅ **Modern C# features**: async/await, pattern matching, records
✅ **Full .NET ecosystem**: Any NuGet package can be used
✅ **Code sharing**: Utilities easily shared between scripts
✅ **Debugging**: Standard .NET debugging tools work
✅ **Consistency**: Same coding standards as application
✅ **Maintainability**: Easier to evolve alongside app code

### Negative Consequences

⚠️ **Requires dotnet-script**: Developers must install global tool
⚠️ **Migration effort**: Scripts need to be rewritten
⚠️ **Learning curve**: Team must learn dotnet-script conventions

**Mitigation**:

- `dotnet-script` installation is one command: `dotnet tool install -g dotnet-script`
- Migration is incremental (Phase 1 complete, others pending)
- Documentation provides clear examples and patterns
- Scripts are simpler in C# than PowerShell for most cases

## Examples

### API Testing Script

**Before (PowerShell)**:

```powershell
$emp1 = New-EmployeeHex
$response = Invoke-ApiPost `
    -Url "$($config.BaseUrl)/requests/day" `
    -Body @{
        periodIdHex = $config.PeriodId
        deptIdHex = $config.DeptId
        employeeIdHex = $emp1
        day = $config.Day1
    }

$runner.AddResult(
    "day request success",
    ($response.StatusCode -eq 200 -and $response.Body.Status -eq "SUCCESS"),
    "HTTP $($response.StatusCode)"
)
```

**After (C#)**:

```csharp
var emp1 = NewEmployeeHex();
var response = await ApiPost(
    $"{config.BaseUrl}/requests/day",
    new {
        periodIdHex = config.PeriodId,
        deptIdHex = config.DeptId,
        employeeIdHex = emp1,
        day = config.Day1
    }
);

runner.AddResult(
    "day request success",
    response.StatusCode == 200 && response.Body?.Status == "SUCCESS",
    $"HTTP {response.StatusCode}"
);
```

### Database Query Script

**Before (PowerShell)**:

```powershell
$query = @"
SELECT COUNT(*) FROM day_slots
WHERE status='ALLOCATED' AND day='$day';
"@

$result = docker compose exec -T postgres sh -lc "psql -U app -d vacations -t -c `"$query`""
```

**After (C#)**:

```csharp
var query = @"
SELECT COUNT(*) FROM day_slots
WHERE status='ALLOCATED' AND day='{day}';
";

var result = await DockerHelpers.PostgreSqlQuery(query);
```

## Usage

### Install dotnet-script

```bash
dotnet tool install -g dotnet-script
```

### Run scripts

```bash
# With shebang (Linux/macOS)
./test-api.csx

# With dotnet-script
dotnet script test-api.csx

# From any directory
cd piloto-Net/scripts
dotnet script test-api.csx
```

### Expected output

```
🔄 Preparing test data...
✅ Test data created successfully
[PASS] health endpoint
[PASS] day request success (2025-11-01 EMP)
[PASS] idempotency same key returns same result
...
============ RESUMEN ============
Passed 8/8
✅ All tests passed
```

## Compliance

### Related ADRs

- [ADR-017: .NET 10 + C# 13 Platform](./017-dotnet10-csharp13-platform.md) - Enables C# scripting
- [ADR-019: Minimal APIs](./019-minimal-apis-dotnet.md) - Scripts test Minimal APIs
- [ADR-021: xUnit Testing Framework](./021-xunit-testing-framework-dotnet.md) - Scripts complement unit tests

### Related Documentation

- [piloto-Net Scripts README](../../piloto-Net/scripts/README-CSHARP-SCRIPTS.md) - Usage guide
- [CLAUDE.md](../../CLAUDE.md) - Project conventions

## References

- [dotnet-script GitHub](https://github.com/dotnet-script/dotnet-script)
- [C# Scripting](https://learn.microsoft.com/en-us/archive/msdn-magazine/2016/january/essential-net-csharp-scripting)
- [Top-Level Statements in C#](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/program-structure/top-level-statements)
- [C# 13 What's New](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-13)

## Notes

- All C# scripts are in `piloto-Net/scripts/` directory
- PowerShell scripts will be moved to `.backup/scripts-ps1-{date}/` after full migration
- Scripts use modern C# features: top-level statements, pattern matching, async/await
- SSL certificate validation automatically bypassed for self-signed certs
- Scripts are cross-platform (Windows, Linux, macOS)
- No `.csproj` files needed - scripts are self-contained
- Migration is incremental: Phase 1 complete, others in progress
