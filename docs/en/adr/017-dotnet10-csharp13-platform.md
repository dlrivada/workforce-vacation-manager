# ADR-017: .NET 10 Preview + C# 13 Platform

**Status:** Accepted

**Date:** 2025-01-05

**Deciders:** Architecture team

**Technical Story:** Platform selection for high-performance .NET implementation

---

## Context

For piloto-Net, we need a platform that demonstrates:

- High performance and low latency for REST APIs
- Modern language features and developer productivity
- Strong type safety and compile-time guarantees
- Excellent observability integration (Prometheus, OpenTelemetry)
- Advanced concurrency patterns

Key considerations:

- Project timeline aligns with .NET 10 preview availability (Q4 2024)
- C# 13 introduces "script capabilities" - ability to run C# without project files
- Opportunity to explore cutting-edge features before production release
- Need automation scripts in type-safe language (vs PowerShell/Python)

Risks:

- Preview stability concerns
- Breaking changes before final release (November 2025)
- Limited third-party library compatibility initially
- Migration effort when .NET 10 RTM releases

---

## Decision

Use **.NET 10 Preview** with **C# 13** for piloto-Net:

- **Runtime:** .NET 10 Preview (SDK 10.0.100-preview)
- **Language:** C# 13 (language version 13.0)
- **Web Framework:** ASP.NET Core 10 Minimal APIs
- **Key Features Used:**
  - C# 13 file-based program capabilities for automation (`dotnet run --file script.cs`)
  - Primary constructors in non-record classes
  - Collection expressions
  - Params collections (ReadOnlySpan<T>)
  - Improved pattern matching

```csharp
// Example: C# 13 single-file program for database initialization
#:project Shared/ScriptSupport

using Npgsql;

var connString = "Host=localhost;Port=5432;Database=vacations;Username=app";
await using var conn = new NpgsqlConnection(connString);
await conn.OpenAsync();

var departments = new[] { "Engineering", "Sales", "HR" };
foreach (var dept in departments)
{
    await conn.ExecuteAsync(
        "INSERT INTO departments (name) VALUES (@name)",
        new { name = dept }
    );
}

Console.WriteLine($"Initialized {departments.Length} departments");
```

```csharp
// Example: Primary constructor in API handler
public class VacationService(IDbConnection db, ILogger<VacationService> logger)
{
    public async Task<Result<AllocationResult>> AllocateDayAsync(
        string deptIdHex,
        DateOnly day,
        string empIdHex
    )
    {
        logger.LogInformation("Allocating day {Day} for employee {EmpId}", day, empIdHex);

        // Use db and logger directly (no field assignment needed)
        var slot = await db.QueryFirstOrDefaultAsync<DaySlot>(
            "SELECT * FROM day_slots WHERE dept_id = @DeptId AND day = @Day ...",
            new { DeptId = deptIdHex, Day = day }
        );

        return Result.Success(new AllocationResult(slot));
    }
}
```

---

## Consequences

### Positive Consequences

- **Cutting-Edge Features**: Access to latest C# 13 features before competitors
- **Script Support**: Write automation in C# instead of PowerShell/Python (type safety, better IDE support)
- **Performance**: .NET 10 preview shows 10-15% performance improvements over .NET 9
- **Developer Productivity**: Primary constructors, collection expressions reduce boilerplate
- **Future-Proof**: Codebase ready for .NET 10 RTM (November 2025)
- **Learning Opportunity**: Team gains experience with next-gen .NET before GA

### Negative Consequences

- **Preview Stability Risks**: Potential runtime bugs, breaking API changes
- **Limited Library Support**: Third-party libraries may not target .NET 10 until RTM
- **Documentation Gaps**: Preview features less documented than stable releases
- **Migration Required**: Need to upgrade to RTM SDK when .NET 10 releases
- **Deployment Complexity**: Some hosting providers may not support preview runtimes

### Neutral Consequences

- **Upgrade Path**: Clear migration to .NET 10 RTM in November 2025
- **Rollback Option**: Can downgrade to .NET 9 if critical issues arise (some C# 13 features would need removal)
- **Observability**: Prometheus, OpenTelemetry libraries compatible with .NET 10 preview

---

## Alternatives Considered

### Alternative 1: .NET 9 (LTS)

**Pros:**

- Stable, production-ready (released November 2024)
- Full library support
- Long-term support (3 years)
- Battle-tested, no preview bugs

**Cons:**

- No C# 13 script capabilities (limited to C# 12)
- Misses performance improvements in .NET 10
- Less developer productivity features
- No early adopter advantage

**Why rejected:** Project timeline and educational goals favor exploring cutting-edge features. Pilot-Net is not production-critical, making preview acceptable. Benefits of C# 13 scripts for automation outweigh stability risks.

### Alternative 2: .NET 8 (LTS)

**Pros:**

- Most stable .NET version (LTS until November 2026)
- Maximum library compatibility
- Proven in production at scale
- Best documentation and community support

**Cons:**

- C# 12 only (no script capabilities)
- Older performance profile
- Misses 2 years of language/runtime evolution
- No competitive advantage

**Why rejected:** Too conservative for a pilot project. Team wants to explore modern .NET features. .NET 8's stability advantage is wasted on non-production pilot.

### Alternative 3: .NET Native AOT (Ahead-of-Time Compilation)

**Pros:**

- Fastest startup time (~10ms vs ~500ms for JIT)
- Smallest deployment size (30MB vs 100MB+)
- No JIT compilation overhead
- Ideal for serverless/containers

**Cons:**

- Limited library compatibility (no reflection-heavy libraries)
- No runtime code generation (affects ORMs like EF Core)
- Larger build times
- Dapper (micro-ORM) works, but observability libraries may have issues

**Why rejected:** Native AOT's limitations (no reflection) complicate observability integration. Startup time is not critical for long-running API services. Can be explored in future if container size becomes concern.

---

## Implementation Notes

### Dockerfile Multi-Stage Build

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src
COPY *.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "VacationApi.dll"]
```

### C# 13 Automation Scripts

**Location:** `piloto-Net/scripts/`

```bash
# Run database initialization script
dotnet run --file initialize-db.cs

# Run performance benchmark script
dotnet run --file benchmark-api.cs
```

**Benefits:**

- Type safety (compile-time errors)
- IDE support (IntelliSense, refactoring)
- Shared models with main API
- No PowerShell/Python context switching

### Timeline and Upgrade Plan

- **2025-01-05**: .NET 10 Preview 1 adopted
- **2025-01 to 2025-10**: Development on preview releases
- **2025-11**: .NET 10 RTM releases
- **2025-11 to 2025-12**: Migration to RTM SDK
  - Update Dockerfiles (`sdk:10.0` instead of `sdk:10.0-preview`)
  - Update `global.json` to target RTM SDK
  - Regression testing
  - Monitor breaking changes (unlikely at RTM)

---

## Related Decisions

- [ADR-023](023-xunit-testing-framework-dotnet.md) - xUnit testing with .NET 10
- [ADR-024](024-minimal-apis-dotnet.md) - ASP.NET Core Minimal APIs in .NET 10
- [ADR-013](013-http3-support-dotnet.md) - HTTP/3 support in ASP.NET Core 10
- [ADR-010](010-orm-vs-micro-orm.md) - Dapper micro-ORM compatible with .NET 10 and Native AOT

---

## References

- [.NET 10 Preview Announcement](https://devblogs.microsoft.com/dotnet/)
- [C# 13 Language Features](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-13)
- [C# Scripting with dotnet-script](https://github.com/dotnet-script/dotnet-script)
- [.NET 10 Performance Improvements](https://devblogs.microsoft.com/dotnet/performance-improvements-in-net-10/)
- [ASP.NET Core 10 What's New](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-10)
- [Primary Constructors in C# 13](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-13#primary-constructors)
