# ADR-021: xUnit Testing Framework for piloto-Net

**Status:** Accepted

**Date:** 2025-01-15

**Deciders:** Architecture team

**Technical Story:** Testing framework selection for .NET implementation

---

## Context

piloto-Net requires a testing framework for:

- **Unit tests**: Service logic, validation, business rules
- **Integration tests**: Database queries, endpoint handlers, CQRS handlers
- **Property-based tests**: Using FsCheck for invariant verification
- **Performance tests**: Benchmarking with BenchmarkDotNet integration

Requirements:

- Modern, actively maintained framework
- Good async/await support (all database operations are async)
- Parallel test execution (faster CI builds)
- Extensible for custom assertions and test patterns
- Strong IDE support (Visual Studio, Rider, VS Code)
- Integrates with dotnet test CLI and CI pipelines

Current test coverage:

- 30 tests total: 8 integration, 12 admin, 9 service, 1 fairness
- Target: 100% passing tests with good coverage of business logic

---

## Decision

Use **xUnit.net 2.6+** as the testing framework for piloto-Net:

- **Core Package:** `xunit` (2.6.0+)
- **Runner:** `xunit.runner.visualstudio` for IDE integration
- **Assertions:** Built-in `Assert` class (no FluentAssertions dependency initially)
- **Test Organization:**
  - `[Fact]` for single-case tests
  - `[Theory]` with `[InlineData]` for parameterized tests
  - `IAsyncLifetime` for setup/teardown with async
- **Parallel Execution:** Enabled by default (configurable via `xunit.runner.json`)
- **Code Coverage:** Coverlet + ReportGenerator

```csharp
// Example: Integration test for day allocation
public class RequestDayTests : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public RequestDayTests()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task AllocateDay_WhenSlotAvailable_ReturnsSuccess()
    {
        // Arrange
        var request = new
        {
            deptIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            day = "2026-12-25",
            empIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/requests/day", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AllocationResult>();
        Assert.NotNull(result);
        Assert.Equal(1, result.Slot);
    }

    [Theory]
    [InlineData("2026-01-01")]
    [InlineData("2026-12-25")]
    [InlineData("2026-07-04")]
    public async Task AllocateDay_WithDifferentDates_ReturnsSuccess(string day)
    {
        var request = new { deptIdHex = "aaa...", day, empIdHex = "bbb..." };
        var response = await _client.PostAsJsonAsync("/requests/day", request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _factory.DisposeAsync();
}
```

---

## Consequences

### Positive Consequences

- **Modern Design**: Built for async/await, no sync-over-async issues
- **Parallel Execution**: Tests run in parallel by default (20-30% faster CI builds)
- **Extensible**: Custom assertions, test collections, fixtures easy to add
- **Theory Pattern**: `[Theory]` with `[InlineData]` reduces test duplication
- **No Test Pollution**: Fresh class instance per test method (no shared state bugs)
- **Strong Tooling**: Excellent support in Visual Studio, Rider, VS Code, dotnet CLI

### Negative Consequences

- **Learning Curve**: Developers from NUnit/MSTest need to learn xUnit idioms
- **No SetUp/TearDown Attributes**: Must use constructor/IDisposable pattern (more verbose for simple cases)
- **Assertion Library Basic**: Built-in `Assert` less fluent than FluentAssertions (but sufficient)
- **Test Collection Complexity**: Parallel execution requires understanding test collections for shared fixtures

### Neutral Consequences

- **FluentAssertions Optional**: Can be added later if team prefers fluent syntax
- **BenchmarkDotNet Separate**: Performance benchmarks use separate harness (not xUnit)
- **FsCheck Integration**: Property-based testing via `FsCheck.Xunit` package

---

## Alternatives Considered

### Alternative 1: NUnit

**Pros:**

- Familiar to developers from older .NET projects
- Rich assertion library built-in
- `[SetUp]`/`[TearDown]` attributes simpler than xUnit's constructor pattern
- More feature-rich (parameterized test cases, test case sources)

**Cons:**

- Heavier than xUnit (more features = more complexity)
- Parallel execution not enabled by default
- Class instances shared across tests (can cause test pollution)
- Less modern design (predates async/await)

**Why rejected:** xUnit's modern design and default parallel execution align better with async-first .NET code. Fresh instance per test reduces flaky tests from shared state. NUnit's extra features are not needed for this project.

### Alternative 2: MSTest

**Pros:**

- Built into Visual Studio (no extra package needed)
- Microsoft official support
- Good documentation
- Familiar to .NET developers

**Cons:**

- Slowest of the three frameworks
- Less extensible than xUnit/NUnit
- No built-in parallel execution
- Dated API design (attributes like `[TestMethod]` verbose)
- Smaller ecosystem than xUnit

**Why rejected:** MSTest is the most conservative choice but offers no advantages over xUnit. xUnit's performance, extensibility, and modern design make it superior for new projects.

### Alternative 3: SpecFlow (BDD)

**Pros:**

- Behavior-driven development (Gherkin syntax)
- Business-readable test scenarios
- Bridges communication gap with non-technical stakeholders

**Cons:**

- Overkill for technical testing (no business stakeholders reviewing tests)
- Adds abstraction layer (Given/When/Then maps to code)
- Slower test execution
- More complex setup and maintenance

**Why rejected:** BDD frameworks are valuable when tests serve as living documentation for business stakeholders. This project is technical comparison of architectures, not stakeholder-facing. xUnit's simplicity is more appropriate.

---

## Implementation Notes

### Project Structure

```
piloto-Net/
├── src/
│   └── Api/
│       └── VacationApi.csproj
└── tests/
    ├── Integration/
    │   ├── RequestDayTests.cs
    │   ├── RequestWeekTests.cs
    │   └── HealthCheckTests.cs
    ├── Admin/
    │   ├── DayAllocationsTests.cs
    │   ├── DuplicatesTests.cs
    │   └── AuditTrailTests.cs
    ├── Services/
    │   ├── VacationServiceTests.cs
    │   └── IdempotencyTests.cs
    └── VacationApi.Tests.csproj
```

### Test Project Configuration

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="xunit" Version="2.6.0" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.5" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.0" />
    <PackageReference Include="coverlet.collector" Version="6.0.0" />
    <PackageReference Include="FsCheck.Xunit" Version="2.16.6" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\src\Api\VacationApi.csproj" />
  </ItemGroup>
</Project>
```

### Running Tests

```bash
# Run all tests
dotnet test

# Run with code coverage
dotnet test --collect:"XPlat Code Coverage"

# Run specific test class
dotnet test --filter "FullyQualifiedName~RequestDayTests"

# Run tests in parallel (default)
dotnet test --parallel

# Generate coverage report
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coverage-report"
```

### CI Integration (GitHub Actions)

```yaml
- name: Run tests
  run: dotnet test --configuration Release --logger "trx" --results-directory ./test-results

- name: Publish test results
  uses: dorny/test-reporter@v1
  if: always()
  with:
    name: .NET Tests
    path: ./test-results/*.trx
    reporter: dotnet-trx
```

---

## Related Decisions

- [ADR-022](022-dotnet10-csharp13-platform.md) - .NET 10 platform choice
- [ADR-012](012-jest-testing-framework.md) - Contrasts with Jest for Node.js pilots
- [ADR-017](017-fscheck-property-based-testing.md) - FsCheck integration with xUnit
- [ADR-018](018-stryker-mutation-testing.md) - Mutation testing with Stryker.NET

---

## References

- [xUnit.net Documentation](https://xunit.net/)
- [xUnit vs NUnit vs MSTest Comparison](https://xunit.net/docs/comparisons)
- [Async Testing with xUnit](https://xunit.net/docs/async-testing)
- [Microsoft.AspNetCore.Mvc.Testing](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests)
- [Coverlet Code Coverage](https://github.com/coverlet-coverage/coverlet)
- [FsCheck.Xunit](https://fscheck.github.io/FsCheck/QuickStart.html)
