# Vacation Service Decorators

## 📚 Patrón Decorador para Cross-Cutting Concerns

Este directorio contiene decoradores que implementan **concerns transversales** (cross-cutting concerns) para el `VacationService`, siguiendo el principio de **Single Responsibility** y **Separation of Concerns**.

## 🎯 Beneficios del patrón

### ✅ Ventajas

1. **Código más limpio**: El servicio core solo se ocupa de la lógica de negocio
2. **Composable**: Puedes añadir/quitar decoradores sin cambiar el servicio
3. **Testeable**: Cada decorador se testea independientemente
4. **Mantenible**: Cambios en logging/caché no afectan la lógica de negocio
5. **Reutilizable**: Los decoradores pueden aplicarse a otros servicios

### ❌ Sin decoradores (antes)

```csharp
public class VacationService
{
    private readonly ILogger _logger;
    private readonly IDistributedCache _cache;

    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(...)
    {
        // ❌ Logging mezclado con lógica
        _logger.LogInformation("Starting allocation...");

        // ❌ Métricas mezcladas
        var sw = Stopwatch.StartNew();

        // ❌ Manejo de errores repetido
        try
        {
            // ❌ Caché mezclada
            var cached = await _cache.GetAsync(...);
            if (cached != null) return cached;

            // ✅ Lógica de negocio (lo único que debería estar aquí)
            var result = await AllocateSlotAsync(...);

            // ❌ Más caché
            await _cache.SetAsync(..., result);

            // ❌ Más métricas
            sw.Stop();
            _metrics.RecordDuration(sw.Elapsed);

            // ❌ Más logging
            _logger.LogInformation("Completed: {Result}", result);

            return result;
        }
        catch (Exception ex)
        {
            // ❌ Manejo de errores
            _logger.LogError(ex, "Failed");
            return Error(...);
        }
    }
}
```

### ✅ Con decoradores (después)

```csharp
// ✅ Servicio limpio - SOLO lógica de negocio
public class VacationService : IVacationService
{
    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(...)
    {
        // ✅ Solo validación y lógica de negocio
        return await ValidateDayRequestFunc(request)
            .BindAsync(_ => AllocateDayInternalAsync(...));
    }
}

// ✅ Decoradores manejan concerns transversales
var service = new VacationService(connectionString);
var withErrors = new ErrorHandlingVacationServiceDecorator(service, logger);
var withCache = new CachingVacationServiceDecorator(withErrors, cache, logger);
var withMetrics = new MetricsVacationServiceDecorator(withCache);
var withLogging = new LoggingVacationServiceDecorator(withMetrics, logger);
```

## 🎨 Decoradores disponibles

### 1. ErrorHandlingVacationServiceDecorator

**Propósito**: Manejo robusto de excepciones no controladas

**Características**:

- Captura excepciones inesperadas
- Las convierte en `Either<Error, T>`
- Registra errores con contexto
- Previene crashes de la aplicación

**Cuándo aplicar**: Siempre debe ser el **más interno** (más cercano al servicio core)

**Ejemplo**:

```csharp
var result = await service.AllocateDayAsync(...);
// Si hay excepción SQL no manejada:
// - Se captura
// - Se logea con contexto
// - Se retorna Left(VacationError.UnexpectedError(ex))
```

### 2. CachingVacationServiceDecorator

**Propósito**: Caché distribuida para operaciones idempotentes

**Características**:

- Solo cachea si hay `idempotencyKey`
- TTL configurable (default: 5 minutos)
- Cache-aside pattern
- Maneja errores de caché gracefully

**Cuándo aplicar**: Después de ErrorHandling, antes de Metrics

**Ejemplo**:

```csharp
// Primera llamada con idempotencyKey
await service.AllocateDayAsync(request, idempotencyKey: "abc123");
// → Cache MISS → Llama DB → Guarda en caché

// Segunda llamada (misma key)
await service.AllocateDayAsync(request, idempotencyKey: "abc123");
// → Cache HIT → Retorna desde caché (sin DB)
```

### 3. MetricsVacationServiceDecorator

**Propósito**: Métricas Prometheus para observabilidad

**Características**:

- Counters: `vacation_allocations_total{operation,status,result}`
- Histograms: `vacation_allocation_duration_seconds{operation,status}`
- Gauge: `vacation_slots_cleaned_last`

**Cuándo aplicar**: Después de Cache, antes de Logging

**Ejemplo**:

```csharp
// Después de cada operación:
vacation_allocations_total{operation="alloc_day",status="success",result="success"} 1
vacation_allocation_duration_seconds{operation="alloc_day",status="processing"} 0.123
```

**Queries Prometheus útiles**:

```promql
# Rate de allocations por segundo
rate(vacation_allocations_total[5m])

# P95 de duración
histogram_quantile(0.95, vacation_allocation_duration_seconds)

# Tasa de errores
rate(vacation_allocations_total{status="error"}[5m])
```

### 4. LoggingVacationServiceDecorator

**Propósito**: Logging estructurado con contexto

**Características**:

- Logging de entrada/salida
- Scopes con TraceId/RequestId
- Duración de operaciones
- Logging condicional por nivel

**Cuándo aplicar**: Siempre debe ser el **más externo** (primera línea de defensa)

**Ejemplo**:

```csharp
// Log de entrada:
[INF] AllocateDayAsync called: Employee=abc..., Day=2026-01-15, Dept=def...
      TraceId=xyz123, RequestId=req456

// Log de salida (éxito):
[INF] AllocateDayAsync completed: Status=SUCCESS, SlotId=42, Duration=123ms

// Log de salida (error):
[ERR] AllocateDayAsync failed: Error=FULL: No slots available, Duration=45ms
```

## 🔧 Configuración en Program.cs

### Orden de decoradores (de dentro hacia fuera)

```csharp
// 1. Core service (más interno)
builder.Services.AddScoped<VacationService>(sp =>
    new VacationService(connectionString));

// 2. Error handling (captura excepciones del core)
builder.Services.AddScoped<IVacationService>(sp =>
{
    var core = sp.GetRequiredService<VacationService>();
    var logger = sp.GetRequiredService<ILogger<ErrorHandlingVacationServiceDecorator>>();

    var withErrors = new ErrorHandlingVacationServiceDecorator(core, logger);

    // 3. Caching (cachea después de manejar errores)
    var cache = sp.GetRequiredService<IDistributedCache>();
    var cacheLogger = sp.GetRequiredService<ILogger<CachingVacationServiceDecorator>>();
    var withCache = new CachingVacationServiceDecorator(withErrors, cache, cacheLogger);

    // 4. Metrics (mide después de caché)
    var withMetrics = new MetricsVacationServiceDecorator(withCache);

    // 5. Logging (más externo - primera línea)
    var loggingLogger = sp.GetRequiredService<ILogger<LoggingVacationServiceDecorator>>();
    return new LoggingVacationServiceDecorator(withMetrics, loggingLogger);
});
```

### Configuración alternativa (solo algunos decoradores)

```csharp
// Solo logging + metrics (sin caché ni error handling extra)
builder.Services.AddScoped<IVacationService>(sp =>
{
    var core = sp.GetRequiredService<VacationService>();
    var withMetrics = new MetricsVacationServiceDecorator(core);
    var logger = sp.GetRequiredService<ILogger<LoggingVacationServiceDecorator>>();
    return new LoggingVacationServiceDecorator(withMetrics, logger);
});
```

## 📊 Orden recomendado y razones

### Orden de Decoradores

```mermaid
graph LR
    Request[🌐 Request] --> Logging[📝 Logging<br/>más externo]
    Logging --> Metrics[📊 Metrics<br/>mide TODO]
    Metrics --> Cache[💾 Cache<br/>optimiza]
    Cache --> ErrorHandling[⚠️ Error Handling<br/>convierte excepciones]
    ErrorHandling --> Core[⚙️ Core Service<br/>lógica de negocio]

    style Request fill:#e1f5ff,stroke:#0078d4,stroke-width:2px
    style Logging fill:#fff3cd,stroke:#ffc107,stroke-width:3px
    style Metrics fill:#f8d7da,stroke:#dc3545,stroke-width:2px
    style Cache fill:#d1ecf1,stroke:#17a2b8,stroke-width:2px
    style ErrorHandling fill:#f5c6cb,stroke:#dc3545,stroke-width:2px
    style Core fill:#d4edda,stroke:#28a745,stroke-width:3px
```

**Razones**:

1. **Logging primero** (más externo):
   - Captura TODO lo que entra/sale (incluso errores de otros decoradores)
   - Proporciona visibilidad completa del flujo

2. **Metrics segundo**:
   - Mide TODO incluyendo hits de caché
   - Captura duración real vista por el cliente

3. **Cache tercero**:
   - Evita llamadas innecesarias a capas más internas
   - Reduce carga en DB y mejora latencia

4. **ErrorHandling cuarto**:
   - Captura errores del core antes de que escalen
   - Convierte excepciones en Either funcionales

5. **Core al final** (más interno):
   - Solo se ocupa de lógica de negocio pura
   - Más simple, testeable, mantenible

## 🧪 Testing de decoradores

### Test de Logging

```csharp
[Fact]
public async Task LoggingDecorator_LogsEntryAndExit()
{
    // Arrange
    var mockInner = new Mock<IVacationService>();
    var mockLogger = new Mock<ILogger<LoggingVacationServiceDecorator>>();
    var decorator = new LoggingVacationServiceDecorator(mockInner.Object, mockLogger.Object);

    // Act
    await decorator.AllocateDayAsync(request);

    // Assert
    mockLogger.Verify(
        x => x.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("AllocateDayAsync called")),
            null,
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
        Times.Once);
}
```

### Test de Metrics

```csharp
[Fact]
public async Task MetricsDecorator_IncrementsCounters()
{
    // Arrange
    var mockInner = new Mock<IVacationService>();
    mockInner.Setup(x => x.AllocateDayAsync(It.IsAny<DayRequest>(), null, null, null))
        .ReturnsAsync(Right<Error, AllocationResult>(new AllocationResult(true, "SUCCESS", 1)));

    var decorator = new MetricsVacationServiceDecorator(mockInner.Object);

    // Act
    await decorator.AllocateDayAsync(request);

    // Assert
    var counter = Metrics.GetMetrics()
        .OfType<Counter>()
        .First(m => m.Name == "vacation_allocations_total");

    Assert.Equal(1, counter.Value);
}
```

## 📝 Notas adicionales

### Cuándo NO usar decoradores

- **Lógica de negocio**: Si es parte del dominio, va en el servicio core
- **Validaciones de negocio**: Van en el servicio, NO en decoradores
- **Transformaciones de datos**: Si cambian el modelo de negocio, van en el core

### Cuándo SÍ usar decoradores

- **Logging**: Siempre
- **Métricas**: Siempre en servicios críticos
- **Caché**: Para operaciones costosas e idempotentes
- **Manejo de errores**: Para convertir excepciones en tipos funcionales
- **Autorización**: Para verificar permisos (no implementado aún)
- **Rate limiting**: Para limitar requests (no implementado aún)
- **Circuit breaker**: Para fallos en cascada (no implementado aún)

## 🔄 Evolución futura

Decoradores potenciales para añadir:

1. **AuthorizationDecorator**: Verifica permisos antes de ejecutar
2. **RateLimitingDecorator**: Limita requests por usuario/IP
3. **CircuitBreakerDecorator**: Previene cascading failures
4. **RetryDecorator**: Reintentos automáticos con backoff
5. **ValidationDecorator**: Validaciones cross-cutting (no de negocio)
6. **AuditingDecorator**: Auditoría detallada de operaciones sensibles

## 📚 Referencias

- [Decorator Pattern (Gang of Four)](https://refactoring.guru/design-patterns/decorator)
- [Cross-Cutting Concerns in Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Decorator Pattern in C# with Functional Programming](https://enterprisecraftsmanship.com/posts/decorator-pattern-in-functional-programming/)
