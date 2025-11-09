# ADR-019: Minimal APIs para ASP.NET Core

**Estado:** Aceptado

**Fecha:** 2025-01-08

**Decisores:** Equipo de arquitectura

**Historia Técnica:** Selección de arquitectura API para implementación .NET

---

## Contexto

piloto-Net necesita exponer endpoints de API REST para:

- Peticiones de trabajadores (asignación día/semana)
- Consultas RRHH (asignaciones de día)
- Operaciones admin (estadísticas, duplicados, audit trail, bootstrap)
- Observabilidad (health checks, métricas Prometheus)

Requisitos:

- Baja latencia y alto throughput (HTTP/3 con QUIC)
- Enrutamiento simple sin abstracción pesada
- Fácil integración con patrón CQRS (handlers como dependencias)
- Definiciones de endpoint claras y legibles
- Ceremonia y boilerplate mínimos

ASP.NET Core ofrece dos enfoques:

1. **Minimal APIs**: Handlers de ruta inline ligeros en `Program.cs`
2. **APIs basadas en Controller**: Patrón MVC tradicional con clases controller

Restricciones del proyecto:

- Superficie de API pequeña (~10 endpoints)
- El patrón CQRS ya proporciona estructura (comandos/consultas/handlers)
- No hay necesidad de características a nivel de controller (filtros, action results, model binding)
- Crítico en rendimiento (benchmarking contra pilotos Node.js)

---

## Decisión

Usar **ASP.NET Core Minimal APIs** para definición de endpoints en piloto-Net:

- **Definición de Endpoint:** Handlers de ruta inline en `Program.cs` usando `MapPost`, `MapGet`
- **Inyección de Dependencias:** Inyección de constructor en lambdas de handler de ruta
- **Validación:** Validación manual en handlers (sin validación automática `[ApiController]`)
- **Tipos de Respuesta:** Returns de objeto directo (serialización JSON automática)
- **Integración CQRS:** Handlers inyectados e invocados directamente

```csharp
// Ejemplo: Endpoint Minimal API con inyección de handler CQRS
var builder = WebApplication.CreateBuilder(args);

// Registrar servicios
builder.Services.AddScoped<IRequestHandler<AllocateDayCommand, Result<AllocationResult>>,
                            AllocateDayCommandHandler>();
builder.Services.AddScoped<IVacationService, VacationService>();

var app = builder.Build();

// Endpoints de trabajadores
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

// Endpoints admin
app.MapGet("/admin/stats", async (IVacationService service) =>
{
    var stats = await service.GetStatsAsync();
    return Results.Ok(stats);
});

// Observabilidad
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/metrics", async (HttpContext context) =>
{
    var metrics = await Metrics.DefaultRegistry.CollectAsync();
    await context.Response.WriteAsync(metrics);
});

app.Run();
```

---

## Consecuencias

### Consecuencias Positivas

- **Baja Ceremonia**: Sin clases controller, sin atributo `[ApiController]`, sin herencia `ControllerBase`
- **Inicio Rápido**: 20-30% tiempo de inicio más rápido vs controllers (menos escaneos de reflexión)
- **Mejor Rendimiento**: Menor sobrecarga por petición (~5-10% más rápido que controllers)
- **Flujo Claro**: Lógica de endpoint visible en un lugar (`Program.cs` o archivos agrupados)
- **DI Simple**: Inyección de dependencias directa en parámetros lambda (sin configuración de constructor)
- **Testing Fácil**: Test via `WebApplicationFactory<Program>` (igual que controllers)

### Consecuencias Negativas

- **Menos Estructura**: Sin organización automática en clases controller (debe agruparse manualmente)
- **Características Limitadas**: Sin filtros incorporados, action results, atributos de model binding
- **Desafíos de Escalado**: `Program.cs` puede volverse grande (debe usar métodos de extensión para organizar)
- **Sin Enrutamiento de Atributos**: Ruta definida inline (sin patrones de atributo `[HttpGet]`)
- **Validación Manual**: Sin validación automática `[Required]`, `[Range]` (debe validar manualmente)

### Consecuencias Neutrales

- **Generación OpenAPI**: Soportado via `.WithOpenApi()` (igual que controllers)
- **Testing**: Tests de integración idénticos a APIs basadas en controller
- **Ruta de Migración**: Puede migrar a controllers después si la complejidad crece

---

## Alternativas Consideradas

### Alternativa 1: APIs basadas en Controller

**Ventajas:**

- Patrón familiar (MVC)
- Organización automática (un controller por recurso)
- Conjunto rico de características (filtros, model binding, atributos de validación)
- Mejor para APIs grandes (50+ endpoints)

**Desventajas:**

- Más boilerplate (clases controller, herencia `ControllerBase`)
- Inicio más lento (escaneos de reflexión para controllers)
- Mayor sobrecarga por petición (pipeline de invocación de action)
- Abstracción innecesaria para patrón CQRS simple

**Por qué se rechazó:** piloto-Net tiene solo ~10 endpoints. La sobrecarga de controllers (clases, atributos, action results) no proporciona beneficio. Los handlers CQRS ya proporcionan estructura. La ventaja de rendimiento de Minimal APIs se alinea con objetivo del proyecto de API de alto rendimiento.

**Comparación de código:**

```csharp
// Enfoque Controller (MÁS boilerplate)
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

### Alternativa 2: Enfoque Híbrido (Minimal APIs + FastEndpoints)

**Ventajas:**

- Biblioteca FastEndpoints añade estructura a Minimal APIs
- Patrón REPR (Request-Endpoint-Response)
- Validación automática, filtros, versionado
- Rendimiento similar a Minimal APIs

**Desventajas:**

- Dependencia de terceros
- Curva de aprendizaje para convenciones FastEndpoints
- Menos maduro que enfoques incorporados de ASP.NET Core
- Puede entrar en conflicto con patrón CQRS explícito

**Por qué se rechazó:** Añade dependencia y curva de aprendizaje por beneficios marginales. El patrón CQRS explícito de piloto-Net ya proporciona estructura. Las características de FastEndpoints (validación, filtros) no son críticas para proyecto piloto.

### Alternativa 3: Carter (DSL Minimal APIs)

**Ventajas:**

- Módulos organizan endpoints por característica
- Sintaxis fluida para definiciones de ruta
- Reduce tamaño de `Program.cs`

**Desventajas:**

- Otra biblioteca de terceros
- Menos idiomático que Minimal APIs nativas
- Comunidad más pequeña que FastEndpoints

**Por qué se rechazó:** Añade capa de abstracción sobre Minimal APIs sin beneficio claro. Minimal APIs nativas con métodos de extensión logran misma organización sin dependencia.

---

## Notas de Implementación

### Organizar Minimal APIs (Evitar Program.cs Grande)

**Opción 1: Métodos de Extensión** (Recomendado)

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

**Opción 2: IEndpointRouteBuilder** (Más explícito)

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

### Documentación OpenAPI

```csharp
// Generación automática OpenAPI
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
// Test de integración (igual que basado en controller)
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

## Decisiones Relacionadas

- [ADR-022](022-dotnet10-csharp13-platform.md) - La plataforma .NET 10 habilita últimas características Minimal API
- [ADR-021](021-express-framework-nodejs.md) - Contrasta con Express.js en pilotos Node.js
- [ADR-015](015-adopt-cqrs-pattern.md) - El patrón CQRS proporciona estructura que controllers duplicarían
- [ADR-013](013-http3-support-dotnet.md) - HTTP/3 se beneficia de la menor sobrecarga de Minimal APIs

---

## Referencias

- [Minimal APIs Overview](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/overview)
- [Minimal APIs vs Controllers Performance](https://devblogs.microsoft.com/dotnet/asp-net-core-updates-in-dotnet-7/#route-handler-performance)
- [Organizing Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/min-api-filters)
- [FastEndpoints Library](https://fast-endpoints.com/)
- [Carter Library](https://github.com/CarterCommunity/Carter)
