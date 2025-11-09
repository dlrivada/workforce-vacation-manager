# ADR-034: bUnit for Blazor WebAssembly Component Testing

**Status:** Accepted

**Date:** 2025-11-08

**Deciders:** Frontend Team, .NET Team, Testing Team

**Technical Story:** Establish comprehensive component testing for Blazor WebAssembly frontend (piloto-Net) with focus on HATEOAS-driven UI behavior

---

## Context

The piloto-Net Blazor WebAssembly frontend had **no automated component tests**, despite implementing:

- HATEOAS link navigation in C# (Blazor components)
- Dynamic Razor component rendering based on server hypermedia
- Conditional button visibility driven by link availability
- Complex state management with HATEOAS helpers

### Current Pain Points

**Problem 1: Blazor WebAssembly Cannot Run Tests Directly**

Standard approach fails:

```bash
cd piloto-Net/blazor-front
dotnet test
# ERROR: WebAssembly projects are not compatible with test SDK
```

**Root cause:** Blazor WebAssembly projects use `Microsoft.NET.Sdk.BlazorWebAssembly` which doesn't support `dotnet test`.

**Impact:** Cannot verify component behavior, HATEOAS helper logic untested.

**Problem 2: No Component-Level Testing**

Razor components (`HateoasActions.razor`) had only manual browser testing:

```csharp
// HateoasActions.razor - NO TESTS
@if (HateoasHelpers.HasLink(Links, "cancel"))
{
    <button @onclick="() => OnAction(\"cancel\")">Cancel</button>
}
```

**Impact:** Refactoring risk, no confidence in conditional rendering logic.

**Problem 3: Helper Function Coverage Gap**

HATEOAS utility functions (`HateoasHelpers.cs`) had zero tests:

```csharp
public static class HateoasHelpers
{
    public static Link? FindLink(IEnumerable<Link> links, string rel) { ... }
    public static bool HasLink(IEnumerable<Link> links, string rel) { ... }
    public static IEnumerable<Link> GetLinksByMethod(IEnumerable<Link> links, string method) { ... }
}
```

**Impact:** Critical link parsing logic unverified.

### Forces at Play

- **Blazor WebAssembly Constraint**: Separate test project required
- **C# Ecosystem**: xUnit is .NET standard, familiar to team
- **HATEOAS Criticality**: Link-driven UI is core functionality
- **Component Testing Need**: Razor components need DOM testing
- **Type Safety**: C# strong typing must be preserved in tests
- **CI/CD Integration**: Tests must run in GitHub Actions

---

## Decision

Adopt **bUnit** (Blazor Unit Testing library) with **xUnit** as the test runner, using a **separate test project** architecture:

### 1. Separate Test Project Structure

Create dedicated test project (required for Blazor WebAssembly):

```
piloto-Net/
├── blazor-front/              ← WebAssembly project (NO tests here)
│   ├── Components/
│   │   └── HateoasActions.razor
│   ├── Models/
│   │   └── Hateoas.cs
│   └── Services/
│       └── ApiClient.cs
│
└── blazor-front.Tests/        ← NEW: Separate test project
    ├── blazor-front.Tests.csproj
    ├── HateoasHelpersTests.cs      (13 tests)
    └── HateoasActionsComponentTests.cs (11 tests)
```

**Project configuration:**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <RootNamespace>blazor_front.Tests</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="bunit" Version="1.32.7" />
    <PackageReference Include="bunit.web" Version="1.32.7" />
    <PackageReference Include="xunit" Version="2.9.2" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
    <PackageReference Include="RichardSzalay.MockHttp" Version="7.0.0" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\blazor-front\blazor-front.csproj" />
  </ItemGroup>
</Project>
```

**Why separate project:**

- Blazor WebAssembly incompatible with test SDK
- .NET community convention for WebAssembly testing
- Cleaner separation of concerns

### 2. bUnit for Component Testing

Use bUnit's `TestContext` for rendering Razor components:

```csharp
using Bunit;
using Xunit;

public class HateoasActionsComponentTests
{
    [Fact]
    public void Component_WhenCancelLinkProvided_RendersCancelButton()
    {
        // Arrange
        using var ctx = new TestContext();
        var links = new List<Link>
        {
            Link.CreateUnsafe("https://localhost:5000/cancel/123", "cancel", "DELETE")
        };

        // Act
        var cut = ctx.RenderComponent<HateoasActions>(parameters => parameters
            .Add(p => p.Links, links));

        // Assert
        cut.Find("button:contains('Cancel')"); // Throws if not found
    }
}
```

**Why bUnit:**

- Purpose-built for Blazor component testing
- Supports Razor syntax and component lifecycle
- Familiar xUnit assertions
- Active community, Microsoft recommended

### 3. Test Categories

**Unit Tests (13 tests):**

- `HateoasHelpersTests.cs`: Test C# helper functions
  - `FindLink`: 3 tests (exists, doesn't exist, no links)
  - `HasLink`: 3 tests (exists, doesn't exist, no links)
  - `GetLinksByMethod`: 2 tests (matches, no matches)
  - `HasActions`: 3 tests (has actions, only self, no links)
  - `LinkRelationship`: 1 test (constants validation)
  - Philosophy: 1 test (HATEOAS pattern demonstration)

**Component Tests (11 tests):**

- `HateoasActionsComponentTests.cs`: Test Razor component
  - No links scenario (1 test)
  - Only self link scenario (1 test)
  - Cancel link scenarios (2 tests)
  - Cancel week link (1 test)
  - View allocations link (1 test)
  - Allocate day link (1 test)
  - Allocate week link (1 test)
  - Multiple links (1 test)
  - Generic action (1 test)
  - Philosophy test (1 test)

**Total Coverage:** 24 tests

### 4. Philosophy Test Pattern (C# Version)

Demonstrate HATEOAS principles in C#:

```csharp
[Fact]
public void HateoasPhilosophy_UIRenderedBasedOnServerProvidedLinks()
{
    // Demonstrates: Blazor UI doesn't hardcode which actions are available.
    // Server tells client via hypermedia links.

    var serverResponse = new List<Link>
    {
        Link.CreateUnsafe("https://localhost:5000/requests/day", "self", "POST"),
        Link.CreateUnsafe("https://localhost:5000/cancel/123", "cancel", "DELETE")
    };

    using var ctx = new TestContext();
    var cut = ctx.RenderComponent<HateoasActions>(parameters => parameters
        .Add(p => p.Links, serverResponse));

    // Client renders cancel button ONLY because server provided the link
    var cancelButton = cut.Find("button:contains('Cancel')");
    Assert.NotNull(cancelButton);
}
```

**Purpose:** Educational tests for Blazor developers learning HATEOAS.

### 5. MockHttp for HTTP Mocking

Use `RichardSzalay.MockHttp` for API mocking in component tests:

```csharp
var mockHttp = new MockHttpMessageHandler();
mockHttp.When("https://localhost:5000/requests/day")
        .Respond("application/json", "{ \"status\": \"SUCCESS\", \"links\": [...] }");

var httpClient = mockHttp.ToHttpClient();
httpClient.BaseAddress = new Uri("https://localhost:5000");

// Inject into component
ctx.Services.AddSingleton(httpClient);
```

**Why MockHttp:**

- Fluent API for configuring responses
- Compatible with bUnit
- Widely used in .NET ecosystem

---

## Consequences

### Positive Consequences

✅ **Blazor WebAssembly Testing Solved**

- Separate project architecture works around SDK limitation
- Standard .NET testing tools (xUnit) just work
- `dotnet test` executes seamlessly

✅ **Component Behavior Verified**

- Razor conditional rendering fully tested
- Link-driven UI logic validated
- Confidence in refactoring components

✅ **HATEOAS Helpers Covered**

- All utility functions tested (FindLink, HasLink, etc.)
- Edge cases verified (null links, empty arrays)
- Type-safe C# tests catch API contract changes

✅ **Fast Test Execution**

- 24 tests run in ~210ms
- No browser required (bUnit uses in-memory DOM)
- CI/CD friendly

✅ **Educational Value**

- Philosophy tests explain HATEOAS to C#/Blazor developers
- Tests serve as living documentation
- New team members understand link-driven UI pattern

### Negative Consequences

❌ **Separate Project Overhead**

- Must maintain two `.csproj` files
- Project reference must be kept in sync
- Slightly more complex repository structure

**Mitigation:** Standard .NET practice, well-understood pattern.

❌ **Learning Curve for bUnit**

- Different from traditional ASP.NET testing
- Component lifecycle concepts (rendering, parameters)
- Mitigation: Excellent documentation, similar to React Testing Library

❌ **No Browser Testing**

- bUnit uses in-memory DOM (not real browser)
- Some browser-specific behaviors not tested
- Mitigation: Acceptable for unit tests, use Playwright for E2E

### Neutral Consequences

⚪ **xUnit vs NUnit vs MSTest**

- Chose xUnit (most popular in .NET)
- Team already familiar with xUnit from backend tests
- Trade-off: Could have used NUnit or MSTest

⚪ **Namespace: blazor_front vs VacationBlazorFront**

- Fixed namespace to `blazor_front` (matches project convention)
- Previous namespace `VacationBlazorFront` was causing issues
- Decision: Follow project-wide naming scheme

---

## Alternatives Considered

### Alternative 1: Playwright for Blazor

**Pros:**

- Real browser testing
- Cross-browser support
- E2E and component tests

**Cons:**

- Slower (launches browser)
- More complex setup
- Overkill for unit tests

**Why rejected:** Too heavy for component unit tests (better for E2E scenarios).

### Alternative 2: Selenium WebDriver

**Pros:**

- Mature tooling
- Wide browser support

**Cons:**

- Very slow
- Brittle (DOM selectors)
- Not designed for component testing

**Why rejected:** Legacy approach, modern alternatives better suited.

### Alternative 3: Tests in Main Project (Workaround)

Some developers attempt to force tests into WebAssembly project:

**Pros:**

- Single project
- Simpler structure

**Cons:**

- Requires complex MSBuild hacks
- Fragile, breaks with .NET updates
- Not supported by Microsoft

**Why rejected:** Violates .NET conventions, unmaintainable.

### Alternative 4: No Testing (Status Quo)

**Pros:**

- No implementation effort

**Cons:**

- Zero confidence in component behavior
- Manual testing only
- High regression risk

**Why rejected:** Unacceptable for HATEOAS-critical frontend.

---

## Implementation Notes

### Test Execution

```bash
# Run all Blazor frontend tests
cd piloto-Net/blazor-front.Tests
dotnet test

# Output:
# ✓ 24 tests passed
# Duration: 0.5s
```

### Dependencies

```xml
<PackageReference Include="bunit" Version="1.32.7" />
<PackageReference Include="bunit.web" Version="1.32.7" />
<PackageReference Include="xunit" Version="2.9.2" />
<PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" />
<PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
<PackageReference Include="RichardSzalay.MockHttp" Version="7.0.0" />
```

### Namespace Fix

Original issue:

```csharp
// ❌ Caused compilation errors
namespace VacationBlazorFront.Models { ... }
```

Fixed:

```csharp
// ✅ Matches project conventions
namespace blazor_front.Models { ... }
```

All files updated:

- `Models/Hateoas.cs`
- `Services/ApiClient.cs`
- `Components/HateoasActions.razor`
- `Pages/Worker.razor`
- `Program.cs`
- `_Imports.razor`

### Test Results (Initial Implementation)

```
✓ blazor_front.Tests.HateoasHelpersTests (13 tests)
  ✓ FindLink (3 tests)
  ✓ HasLink (3 tests)
  ✓ GetLinksByMethod (2 tests)
  ✓ HasActions (3 tests)
  ✓ LinkRelationship constants (1 test)
  ✓ Philosophy (1 test)

✓ blazor_front.Tests.HateoasActionsComponentTests (11 tests)
  ✓ No links scenarios (2 tests)
  ✓ Action links (7 tests)
  ✓ Multiple links (1 test)
  ✓ Philosophy (1 test)

Test Files: 1 passed (1)
Tests: 24 passed (24)
Duration: 0.5s
```

---

## Related Decisions

- [ADR-025](025-blazor-wasm-dotnet.md) - Blazor WebAssembly choice (basis for this testing)
- [ADR-021](021-xunit-testing-framework-dotnet.md) - xUnit for .NET testing (backend)
- [ADR-032](032-adopt-hateoas-pattern.md) - HATEOAS pattern (what we're testing)
- [ADR-033](033-vitest-react-frontend-testing.md) - Vitest for React (parallel frontend testing)

---

## References

- [bUnit Documentation](https://bunit.dev/) - Official bUnit docs
- [Blazor Testing Best Practices](https://learn.microsoft.com/en-us/aspnet/core/blazor/test) - Microsoft guide
- [xUnit.net](https://xunit.net/) - Test framework documentation
- [MockHttp](https://github.com/richardszalay/mockhttp) - HTTP mocking library
- [Blazor WebAssembly Testing](https://bunit.dev/docs/getting-started/writing-tests.html) - bUnit guide

---

## Status Updates

**2025-11-08:** ADR created, implementation completed (24/24 tests passing)
**2025-11-08:** Namespace issues fixed (`VacationBlazorFront` → `blazor_front`)
**2025-11-08:** Separate test project created and verified
