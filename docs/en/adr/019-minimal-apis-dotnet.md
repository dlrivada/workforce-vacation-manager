# ADR-019: Minimal APIs for ASP.NET Core

**Status:** Accepted

**Date:** 2025-01-08

**Deciders:** Architecture team

**Technical Story:** API architecture selection for .NET implementation

---

## Context

piloto-Net needs to expose REST API endpoints for:

- Worker requests (day/week allocation)
- HR queries (day allocations)
- Admin operations (stats, duplicates, audit trail, bootstrap)
- Observability (health checks, Prometheus metrics)

Requirements:

- Low latency and high throughput (HTTP/3 with QUIC)
- Simple routing without heavy abstraction
- Easy integration with CQRS pattern (handlers as dependencies)
- Clear, readable endpoint definitions
- Minimal ceremony and boilerplate

ASP.NET Core offers two approaches:

1. **Minimal APIs**: Lightweight, inline route handlers in `Program.cs`
2. **Controller-based APIs**: Traditional MVC pattern with controller classes

Project constraints:

- Small API surface (~10 endpoints)
- CQRS pattern already provides structure (commands/queries/handlers)
- No need for controller-level features (filters, action results, model binding)
- Performance-critical (benchmarking against Node.js pilots)

---

## Decision

Use **ASP.NET Core Minimal APIs** for endpoint definition in piloto-Net:

- **Endpoint Definition:** Inline route handlers in `Program.cs` using `MapPost`, `MapGet`
- **Dependency Injection:** Constructor injection into route handler lambdas
- **Validation:** Manual validation in handlers (no `[ApiController]` automatic validation)
- **Response Types:** Direct object returns (automatic JSON serialization)
- **CQRS Integration:** Handlers injected and invoked directly

```csharp
// Example: Minimal API endpoint with CQRS handler injection
var builder = WebApplication.CreateBuilder(args);

// Register services
builder.Services.AddScoped<IRequestHandler<AllocateDayCommand, Result<AllocationResult>>,
                            AllocateDayCommandHandler>();
builder.Services.AddScoped<IVacationService, VacationService>();

var app = builder.Build();

// Worker endpoints
app.MapPost("/requests/day", async (
    AllocateDayRequest request,
    IRequestHandler<AllocateDayCommand, Result<AllocationResult>> handler,
    ILogger<Program> logger) =>
{
    logger.LogInformation("Processing day request for dept {Dept}, day {Day}",
                          request.DeptIdHex, request.Day);

    var command = new AllocateDayCommand(
        request.DeptIdHex,
        DateOnly.Parse(request.Day),
        request.EmpIdHex
    );

    var result = await handler.Handle(command);

    return result.IsSuccess
        ? Results.Ok(result.Value)
        : Results.BadRequest(result.Error);
})
.WithName("AllocateDay")
.WithOpenApi();

app.MapPost("/requests/week", async (
    AllocateWeekRequest request,
    IRequestHandler<AllocateWeekCommand, Result<WeekAllocationResult>> handler) =>
{
    var command = new AllocateWeekCommand(
        request.DeptIdHex,
        DateOnly.Parse(request.WeekStartDay),
        request.EmpIdHex
    );

    var result = await handler.Handle(command);
    return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
})
.WithOpenApi();

// Admin endpoints
app.MapGet("/admin/stats", async (IVacationService service) =>
{
    var stats = await service.GetStatsAsync();
    return Results.Ok(stats);
});

// Observability
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/metrics", async (HttpContext context) =>
{
    var metrics = await Metrics.DefaultRegistry.CollectAsync();
    await context.Response.WriteAsync(metrics);
});

app.Run();
```

---

## Consequences

### Positive Consequences

- **Low Ceremony**: No controller classes, no `[ApiController]` attribute, no `ControllerBase` inheritance
- **Fast Startup**: 20-30% faster startup time vs controllers (fewer reflection scans)
- **Better Performance**: Lower per-request overhead (~5-10% faster than controllers)
- **Clear Flow**: Endpoint logic visible in one place (`Program.cs` or grouped files)
- **Simple DI**: Direct dependency injection into lambda parameters (no constructor setup)
- **Easy Testing**: Test via `WebApplicationFactory<Program>` (same as controllers)

### Negative Consequences

- **Less Structure**: No automatic organization into controller classes (must group manually)
- **Limited Features**: No built-in filters, action results, model binding attributes
- **Scaling Challenges**: `Program.cs` can become large (must use extension methods to organize)
- **No Attribute Routing**: Route defined inline (no `[HttpGet]` attribute patterns)
- **Manual Validation**: No automatic `[Required]`, `[Range]` validation (must validate manually)

### Neutral Consequences

- **OpenAPI Generation**: Supported via `.WithOpenApi()` (same as controllers)
- **Testing**: Integration tests identical to controller-based APIs
- **Migration Path**: Can migrate to controllers later if complexity grows

---

## Alternatives Considered

### Alternative 1: Controller-based APIs

**Pros:**

- Familiar pattern (MVC)
- Automatic organization (one controller per resource)
- Rich feature set (filters, model binding, validation attributes)
- Better for large APIs (50+ endpoints)

**Cons:**

- More boilerplate (controller classes, `ControllerBase` inheritance)
- Slower startup (reflection scans for controllers)
- Higher per-request overhead (action invocation pipeline)
- Unnecessary abstraction for simple CQRS pattern

**Why rejected:** piloto-Net has only ~10 endpoints. Controller overhead (classes, attributes, action results) provides no benefit. CQRS handlers already provide structure. Minimal APIs' performance advantage aligns with project goal of high-performance API.

**Code comparison:**

```csharp
// Controller approach (MORE boilerplate)
[ApiController]
[Route("requests")]
public class VacationController : ControllerBase
{
    private readonly IRequestHandler<AllocateDayCommand, Result<AllocationResult>> _handler;

    public VacationController(IRequestHandler<AllocateDayCommand, ...> handler)
    {
        _handler = handler;
    }

    [HttpPost("day")]
    public async Task<IActionResult> AllocateDay([FromBody] AllocateDayRequest request)
    {
        var command = new AllocateDayCommand(...);
        var result = await _handler.Handle(command);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }
}
```

### Alternative 2: Hybrid Approach (Minimal APIs + FastEndpoints)

**Pros:**

- FastEndpoints library adds structure to Minimal APIs
- REPR pattern (Request-Endpoint-Response)
- Automatic validation, filters, versioning
- Performance similar to Minimal APIs

**Cons:**

- Third-party dependency
- Learning curve for FastEndpoints conventions
- Less mature than ASP.NET Core built-in approaches
- May conflict with explicit CQRS pattern

**Why rejected:** Adds dependency and learning curve for marginal benefits. piloto-Net's explicit CQRS pattern already provides structure. FastEndpoints' features (validation, filters) not critical for pilot project.

### Alternative 3: Carter (Minimal APIs DSL)

**Pros:**

- Modules organize endpoints by feature
- Fluent syntax for route definitions
- Reduces `Program.cs` size

**Cons:**

- Another third-party library
- Less idiomatic than native Minimal APIs
- Smaller community than FastEndpoints

**Why rejected:** Adds abstraction layer over Minimal APIs without clear benefit. Native Minimal APIs with extension methods achieve same organization without dependency.

---

## Implementation Notes

### Organizing Minimal APIs (Avoiding Large Program.cs)

**Option 1: Extension Methods** (Recommended)

```csharp
// Program.cs
var app = builder.Build();
app.MapVacationEndpoints();
app.MapAdminEndpoints();
app.Run();

// Endpoints/VacationEndpoints.cs
public static class VacationEndpoints
{
    public static void MapVacationEndpoints(this WebApplication app)
    {
        app.MapPost("/requests/day", async (...) => { ... });
        app.MapPost("/requests/week", async (...) => { ... });
    }
}
```

**Option 2: IEndpointRouteBuilder** (More explicit)

```csharp
public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/admin/stats", async (...) => { ... });
        endpoints.MapGet("/admin/duplicates", async (...) => { ... });
        return endpoints;
    }
}
```

### OpenAPI Documentation

```csharp
// Automatic OpenAPI generation
app.MapPost("/requests/day", async (...) => { ... })
   .WithName("AllocateDay")
   .WithTags("Vacation Requests")
   .WithOpenApi(op =>
   {
       op.Summary = "Allocate a single vacation day";
       op.Description = "Attempts to allocate one day for an employee...";
       return op;
   })
   .Produces<AllocationResult>(200)
   .Produces<ErrorResponse>(400);
```

### Testing Minimal APIs

```csharp
// Integration test (same as controller-based)
public class MinimalApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public MinimalApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task AllocateDay_ReturnsOk()
    {
        var response = await _client.PostAsJsonAsync("/requests/day", new { ... });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
```

---

## Related Decisions

- [ADR-022](022-dotnet10-csharp13-platform.md) - .NET 10 platform enables latest Minimal API features
- [ADR-021](021-express-framework-nodejs.md) - Contrasts with Express.js in Node.js pilots
- [ADR-015](015-adopt-cqrs-pattern.md) - CQRS pattern provides structure that controllers would duplicate
- [ADR-013](013-http3-support-dotnet.md) - HTTP/3 benefits from Minimal APIs' lower overhead

---

## References

- [Minimal APIs Overview](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/overview)
- [Minimal APIs vs Controllers Performance](https://devblogs.microsoft.com/dotnet/asp-net-core-updates-in-dotnet-7/#route-handler-performance)
- [Organizing Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/min-api-filters)
- [FastEndpoints Library](https://fast-endpoints.com/)
- [Carter Library](https://github.com/CarterCommunity/Carter)
