# ADR-037: Migrate PowerShell Scripts to Single-File C# Apps

**Status:** Accepted
**Date:** 2025-01-09
**Deciders:** Development Team
**Technical Story:** Replace PowerShell scripts with single-file C# applications leveraging .NET 10 and C# 14

## Context and Problem Statement

The piloto-Net project has accumulated 12 PowerShell scripts for testing, benchmarking, data management, and development tasks. While PowerShell works well on Windows, it presents several limitations:

1. **Cross-platform inconsistency**: PowerShell Core behavior differs between Windows/Linux/macOS
2. **Weak typing**: Runtime type checking leads to errors discovered late
3. **Limited IDE support**: Poor IntelliSense and debugging compared to C#
4. **Language fragmentation**: Developers must context-switch between C# (app code) and PowerShell (scripts)
5. **Dependency management**: NuGet packages are harder to use in PowerShell
6. **Maintenance burden**: Script logic duplicates patterns already in C# codebase

Given that piloto-Net uses .NET 10 and C# 14, we can leverage the new **file-based program** model to create strongly-typed, maintainable automation in the same language as our application without depending on external tools like `dotnet-script`.

## Decision Drivers

- **Type safety**: Compile-time checking for script logic
- **Developer experience**: Single language for app and scripts
- **Cross-platform consistency**: Identical behavior on all platforms
- **Tooling**: IntelliSense, debugging, refactoring support
- **Maintainability**: Easier to evolve alongside app code
- **Modern features**: async/await, pattern matching, top-level statements
- **Ecosystem access**: Full NuGet package ecosystem
- **No dedicated projects**: Self-contained `.cs` files executed with `dotnet run --file`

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

### Option 4: C# Scripts with dotnet-script (.csx files)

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

### Option 5: Single-file C# applications with `dotnet run --file` ✅

```csharp
#pragma warning disable IDE0005
#:project Shared/ScriptSupport

using ScriptSupport;

var globals = await ScriptGlobals.CreateAsync();
await globals.Audit("health-check");

return 0;
```

**Pros:**

- ✅ Compiler-enforced type safety
- ✅ Uses C# 14 and official .NET SDK tooling
- ✅ Cross-platform with no extra dependencies
- ✅ Reuses shared class library through `#:project` directives
- ✅ Consistent diagnostics and analyzers with the main app
- ✅ Runs with `dotnet run --file` (no bespoke launchers)
- ✅ Centralized helpers via `Shared/ScriptSupport`

**Cons:**

- ⚠️ Requires .NET 10 SDK (preview early 2025)
- ⚠️ Shared helpers must be promoted to a Class Library

## Decision Outcome

**Chosen option: Option 5 - Single-file C# apps with `dotnet run --file`**

We migrate all PowerShell scripts to single-file C# programs (`.cs`) executed via the official `dotnet run --file` command, removing the `dotnet-script` dependency and centralizing shared helpers in the `Shared/ScriptSupport` class library.

### Implementation Strategy

**Phase 1: Shared infrastructure & core scripts** (Completed)

1. Create shared library `piloto-Net/scripts/Shared/ScriptSupport/ScriptSupport.csproj` exposing `ScriptGlobals`, `DockerHelpers`, `AuditLogger`, and `TestRunner`.
2. Migrate core scripts to file-based programs:
   - `test-api.cs`
   - `reset-test-data.cs`
   - `initialize-test-data.cs`
   - `generate-dev-cert.cs`

**Phase 2: Benchmarking & extended testing** (Completed)
3. Convert benchmark and stress scripts:

- `benchmark-simple.cs`
- `benchmark-optimized.cs`
- `run-benchmarks.cs`
- `test-api-extended.cs`
- `test-api-dotnet.cs`

4. Wire ScriptSupport helpers for Artillery orchestration and hybrid benchmarks.

**Phase 3: Cleanup & documentation** (Completed)
5. Archive legacy PowerShell scripts.
6. Update `piloto-Net/scripts/README-CSHARP-SCRIPTS.md`.
7. Refresh `CLAUDE.md` and internal guides to describe `dotnet run --file` workflow.

### Implementation Guidelines

1. **File naming**: Use `.cs` extension (file-based program)

   ```bash
   test-api.ps1  →  test-api.cs
   ```

2. **Project directives** to share code:

   ```csharp
   #:project Shared/ScriptSupport
   ```

3. **Global helpers**: Instantiate `ScriptGlobals` once per script to configure HTTP, Docker access, and auditing.

4. **Async/await** everywhere:

   ```csharp
   var response = await globals.Api.PostAsync(url, body);
   ```

5. **Records and strong typing** for structured data:

   ```csharp
   var body = new DayRequest(config.PeriodId, config.DeptId, globals.NewEmployee(), config.Day1);
   ```

6. **Explicit exit codes**:

   ```csharp
   return results.AllPassed ? 0 : 1;
   ```

### Shared Utilities Structure

**`Shared/ScriptSupport` class library**:

- `ScriptGlobals` - Bootstraps configuration, HTTP clients, logging
- `DockerHelpers` - Executes PostgreSQL/MySQL commands through Docker Compose
- `TestRunner` - Aggregates test outcomes and renders reports
- `AuditLogger` - Persists events to the `audit_events` table
- `HttpJsonClient` - Wraps `HttpClient` with System.Text.Json helpers
- `ResultPrinter` - Produces rich CLI output for tests and benchmarks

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

⚠️ **Requires .NET 10 SDK**: Developers need the latest SDK installed
⚠️ **Migration effort**: Scripts need to be rewritten
⚠️ **New convention**: Team must adopt `dotnet run --file`

**Mitigation**:

- Ship devcontainers with SDK 10 pre-installed.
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
var globals = await ScriptGlobals.CreateAsync();
var emp1 = globals.NewEmployee();
var response = await globals.Api.PostAsync(
   $"{config.BaseUrl}/requests/day",
   new DayRequest(config.PeriodId, config.DeptId, emp1, config.Day1)
);

runner.AddResult(
   "day request success",
   response.StatusCode == HttpStatusCode.OK && response.Body?.Status == "SUCCESS",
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
var query = $$""
SELECT COUNT(*)
FROM day_slots
WHERE status = 'ALLOCATED' AND day = '{targetDay}';
"";

var result = await globals.Docker.PostgreSqlQueryAsync(query);
```

## Usage

### Run scripts

```bash
# From the repository root
dotnet run --file piloto-Net/scripts/test-api.cs -- --base-url https://localhost:5299

# From the scripts directory
cd piloto-Net/scripts
dotnet run --file test-api.cs -- --base-url https://localhost:5299

# Pass arguments after --
dotnet run --file run-benchmarks.cs -- --duration 60s --pilots dotnet,node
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

- [ADR-017: .NET 10 + C# 13 Platform](./017-dotnet10-csharp13-platform.md) - Enables modern C# automation
- [ADR-019: Minimal APIs](./019-minimal-apis-dotnet.md) - Scripts test Minimal APIs
- [ADR-021: xUnit Testing Framework](./021-xunit-testing-framework-dotnet.md) - Scripts complement unit tests

### Related Documentation

- [piloto-Net Scripts README](../../piloto-Net/scripts/README-CSHARP-SCRIPTS.md) - Usage guide
- [CLAUDE.md](../../CLAUDE.md) - Project conventions

## References

- [File-based programs in .NET 10](https://learn.microsoft.com/dotnet/core/project-sdk/overview#file-based-programs)
- [`dotnet run --file`](https://learn.microsoft.com/dotnet/core/tools/dotnet-run#run-a-file)
- [Top-Level Statements in C#](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/program-structure/top-level-statements)
- [C# 14 What's New](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14)

## Notes

- Top-level automation lives in `scripts/` (e.g., `benchmark-*.cs`, `run-benchmarks-comparison.cs`, `start-benchmarks.cs`) with shared helpers under `scripts/Shared/ScriptSupport/`
- PowerShell scripts were archived in `.backup/scripts-ps1-{date}/`
- Scripts use modern C# features: top-level statements, pattern matching, async/await
- SSL certificate validation automatically bypassed for self-signed certs
- Scripts are cross-platform (Windows, Linux, macOS)
- No dedicated `.csproj` files needed – `dotnet run --file` compiles and runs in one step
- `Shared/ScriptSupport` centralizes shared logic and is referenced via `#:project`
