# Implementación del Patrón Decorador - Vacation Service

**Fecha**: 2025-10-29
**Objetivo**: Separar concerns transversales (logging, caché, métricas, manejo de errores) de la lógica de negocio

## 📊 Resumen Ejecutivo

Se ha refactorizado exitosamente `VacationService` para usar el **patrón decorador**, separando la lógica de negocio de los concerns transversales. Esto resulta en código más limpio, mantenible y testeable.

### Resultado

✅ **35/35 tests pasando**
✅ **Compilación exitosa**
✅ **Código 100% funcional con LanguageExt + Pattern Matching**
✅ **Separación completa de concerns**

## 🎯 Concerns separados exitosamente

| Concern | Antes | Después |
|---------|-------|---------|
| **Logging** | Mezclado en 4 lugares del servicio | `LoggingVacationServiceDecorator` |
| **Manejo de errores** | Try/catch repetido 3 veces | `ErrorHandlingVacationServiceDecorator` |
| **Métricas** | ❌ No implementado | `MetricsVacationServiceDecorator` |
| **Caché** | Declarada pero no usada | `CachingVacationServiceDecorator` |

## 📁 Archivos creados

### 1. Interfaz

```
src/Api/Services/IVacationService.cs
```

Define el contrato público del servicio.

### 2. Decoradores

```
src/Api/Services/Decorators/
├── ErrorHandlingVacationServiceDecorator.cs  (82 líneas)
├── CachingVacationServiceDecorator.cs        (128 líneas)
├── MetricsVacationServiceDecorator.cs        (110 líneas)
├── LoggingVacationServiceDecorator.cs        (130 líneas)
└── README.md                                  (Documentación completa)
```

### 3. Archivos modificados

```
src/Api/Services/VacationService.cs
  - Eliminadas ~35 líneas de logging
  - Eliminadas ~40 líneas de error handling repetido
  - Constructor simplificado (3 parámetros → 1 parámetro)
  - Ahora implementa IVacationService
  - Código más limpio enfocado solo en lógica de negocio

src/Api/Configuration/ServiceConfiguration.cs
  - Configuración de decoradores en orden correcto
  - Inyección de dependencias con patrón decorador

src/Api/Endpoints/VacationEndpoints.cs
  - Usa IVacationService en lugar de VacationService
  - Logging ahora delegado al decorador

tests/VacationServiceTests.cs
  - Constructor actualizado (tests del core sin decoradores)
  - Todos los tests siguen pasando
```

## 🏗️ Arquitectura resultante

### Flujo de una request (de fuera hacia dentro)

```
HTTP Request
    ↓
VacationEndpoint
    ↓
LoggingDecorator          [Log entrada + duración]
    ↓
MetricsDecorator          [Prometheus counters + histograms]
    ↓
CachingDecorator          [Caché distribuida Redis]
    ↓
ErrorHandlingDecorator    [Try/Catch + conversión a Either]
    ↓
VacationService (CORE)    [Solo lógica de negocio]
    ↓
PostgreSQL
```

### Configuración en ServiceConfiguration.cs

```csharp
// 1. Core service (innermost)
services.AddScoped<VacationService>(provider =>
    new VacationService(connectionString));

// 2. Decorated service (outermost exposed as IVacationService)
services.AddScoped<IVacationService>(provider =>
{
    var core = provider.GetRequiredService<VacationService>();

    var withErrors = new ErrorHandlingVacationServiceDecorator(core, logger);
    var withCache = new CachingVacationServiceDecorator(withErrors, cache, logger);
    var withMetrics = new MetricsVacationServiceDecorator(withCache);
    var withLogging = new LoggingVacationServiceDecorator(withMetrics, logger);

    return withLogging;
});
```

## 📈 Métricas implementadas (Prometheus)

### Contadores

```promql
vacation_allocations_total{operation, status, result}
```

**Labels**:

- `operation`: `alloc_day`, `alloc_week`, `cleanup`
- `status`: `success`, `error`
- `result`: `success`, `full`, `failed`

**Ejemplo**:

```
vacation_allocations_total{operation="alloc_day",status="success",result="success"} 1250
vacation_allocations_total{operation="alloc_day",status="success",result="full"} 45
vacation_allocations_total{operation="alloc_day",status="error",result="failed"} 3
```

### Histogramas

```promql
vacation_allocation_duration_seconds{operation, status}
```

**Buckets**: 1ms, 2ms, 4ms, 8ms, 16ms, 32ms, 64ms, 128ms, 256ms, 512ms

**Labels**:

- `operation`: `alloc_day`, `alloc_week`, `cleanup`
- `status`: `processing`

**Queries útiles**:

```promql
# P95 de latencia por operación
histogram_quantile(0.95, rate(vacation_allocation_duration_seconds_bucket[5m]))

# P99 de latencia
histogram_quantile(0.99, rate(vacation_allocation_duration_seconds_bucket[5m]))

# Tasa de errores
rate(vacation_allocations_total{status="error"}[5m])

# Tasa de slots llenos
rate(vacation_allocations_total{result="full"}[5m])
```

### Gauges

```promql
vacation_slots_cleaned_last
```

Número de slots limpiados en la última operación de cleanup.

## 🔍 Logging estructurado

### Formato de logs

**Entrada**:

```
[INF] AllocateDayAsync called: Employee=abc...123, Day=2026-01-15, Dept=def...456
      TraceId=xyz789, RequestId=req123, IdempotencyKey=idem-abc
```

**Salida exitosa**:

```
[INF] AllocateDayAsync completed: Status=SUCCESS, SlotId=42, Duration=123ms
```

**Salida con error**:

```
[ERR] AllocateDayAsync failed: Error=FULL: No slots available, Duration=45ms
```

### Scopes automáticos

Cada request incluye automáticamente en el scope:

- `TraceId`: Para rastreo distribuido
- `RequestId`: Identificador único de request
- `IdempotencyKey`: Si se proporciona

## 💾 Caché distribuida

### Configuración

- **Backend**: Redis
- **TTL**: 5 minutos
- **Estrategia**: Cache-aside
- **Clave**: `alloc-day:{idempotencyKey}`

### Comportamiento

1. **Con idempotency key**:
   - Primera llamada: Cache MISS → DB → Guarda en caché
   - Segunda llamada: Cache HIT → Retorna desde caché (0 queries a DB)

2. **Sin idempotency key**:
   - No se cachea (cache-through directo a DB)

### Ventajas

- ✅ Reduce carga en PostgreSQL
- ✅ Mejora latencia P50/P95/P99
- ✅ Protege contra thundering herd
- ✅ Manejo graceful de errores de Redis (no rompe si Redis está caído)

## 🧪 Testing

### Tests del core

Los tests unitarios prueban el servicio core **sin decoradores**:

```csharp
// Test directo del core
var service = new VacationService(connectionString);
var result = await service.AllocateDayAsync(request);
```

### Tests de integración

Los tests de integración usan el servicio **con decoradores**:

```csharp
// Test del stack completo via WebApplicationFactory
var result = await _client.PostAsJsonAsync("/requests/day", request);
```

### Resultado

```
✅ 35/35 tests pasando
   - 12 tests de VacationService (core)
   - 16 tests de integración (endpoints)
   - 7 tests de admin endpoints
```

## 📊 Antes vs Después

### Antes

**VacationService.cs** (886 líneas):

```csharp
public class VacationService
{
    private readonly ILogger _logger;
    private readonly IDistributedCache _cache;

    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(...)
    {
        // ❌ Logging mezclado
        _logger.LogInformation("Starting...");

        // ❌ Try/catch repetido
        try {
            // ❌ Caché no usada pero declarada

            // ✅ Lógica de negocio
            var result = await AllocateSlotAsync(...);

            // ❌ Más logging
            _logger.LogInformation("Completed");

            return result;
        }
        catch (Exception ex) {
            // ❌ Error handling repetido
            _logger.LogError(ex, "Failed");
            return Error(...);
        }
    }
}
```

**Problemas**:

- Lógica de negocio mezclada con infraestructura
- Logging repetido en múltiples lugares
- Try/catch duplicado 3 veces
- Caché declarada pero no usada
- Métricas no implementadas
- Difícil de testear en aislamiento

### Después

**VacationService.cs** (~850 líneas):

```csharp
public class VacationService : IVacationService
{
    private readonly string _connectionString;

    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(...) =>
        await ValidateDayRequestFunc(request)
            .BindAsync(_ => AllocateDayInternalAsync(...));
}
```

**+ 4 Decoradores** (~450 líneas total):

- `LoggingVacationServiceDecorator` (130 líneas)
- `MetricsVacationServiceDecorator` (110 líneas)
- `CachingVacationServiceDecorator` (128 líneas)
- `ErrorHandlingVacationServiceDecorator` (82 líneas)

**Beneficios**:

- ✅ Lógica de negocio pura en el core
- ✅ Concerns transversales separados
- ✅ Fácil de testear (mock de interfaces)
- ✅ Composable (añadir/quitar decoradores sin tocar el core)
- ✅ Reutilizable (decoradores funcionan con cualquier IVacationService)
- ✅ Observable (métricas Prometheus)
- ✅ Performante (caché Redis)
- ✅ Resiliente (error handling robusto)

## 🚀 Uso en producción

### Dashboard de Grafana recomendado

**Métricas clave**:

1. **Throughput**: `rate(vacation_allocations_total[5m])`
2. **Latencia P95**: `histogram_quantile(0.95, rate(vacation_allocation_duration_seconds_bucket[5m]))`
3. **Tasa de errores**: `rate(vacation_allocations_total{status="error"}[5m])`
4. **Tasa de slots llenos**: `rate(vacation_allocations_total{result="full"}[5m])`
5. **Cache hit rate**: (si implementamos counter adicional)

### Alertas recomendadas

```yaml
# Latencia alta
- alert: VacationServiceHighLatency
  expr: histogram_quantile(0.95, rate(vacation_allocation_duration_seconds_bucket[5m])) > 0.5
  for: 5m
  annotations:
    summary: "P95 latency above 500ms"

# Tasa de errores alta
- alert: VacationServiceHighErrorRate
  expr: rate(vacation_allocations_total{status="error"}[5m]) > 0.01
  for: 5m
  annotations:
    summary: "Error rate above 1%"
```

## 🔄 Evolución futura

### Decoradores potenciales

1. **AuthorizationDecorator**: Verificar permisos antes de ejecutar
2. **RateLimitingDecorator**: Limitar requests por usuario/IP
3. **CircuitBreakerDecorator**: Prevenir cascading failures
4. **RetryDecorator**: Reintentos automáticos con backoff exponencial
5. **ValidationDecorator**: Validaciones cross-cutting adicionales
6. **AuditingDecorator**: Auditoría detallada para compliance

### Ejemplo: Circuit Breaker

```csharp
public class CircuitBreakerVacationServiceDecorator : IVacationService
{
    private readonly IVacationService _inner;
    private readonly CircuitBreakerPolicy _policy;

    public CircuitBreakerVacationServiceDecorator(IVacationService inner)
    {
        _inner = inner;
        _policy = Policy
            .HandleResult<Either<Error, AllocationResult>>(r => r.IsLeft)
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromSeconds(30));
    }

    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(...) =>
        await _policy.ExecuteAsync(() => _inner.AllocateDayAsync(...));
}
```

## 📚 Referencias

- [Decorator Pattern - Gang of Four](https://refactoring.guru/design-patterns/decorator)
- [Clean Architecture - Uncle Bob](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Functional Decorators in C#](https://enterprisecraftsmanship.com/posts/decorator-pattern-in-functional-programming/)
- [LanguageExt Documentation](https://github.com/louthy/language-ext)
- [Prometheus Best Practices](https://prometheus.io/docs/practices/naming/)

## 🎉 Conclusión

La implementación del patrón decorador ha sido **exitosa y altamente recomendable**. No es solo una opinión de un autor, sino una práctica bien establecida en la industria que ofrece beneficios tangibles:

1. **Código más limpio** y fácil de leer
2. **Mejor separación de concerns**
3. **Más fácil de testear** en aislamiento
4. **Composable y extensible**
5. **Observable** con métricas Prometheus
6. **Performante** con caché Redis
7. **Resiliente** con error handling robusto

**Todos los tests pasan (35/35)** y el código está listo para producción.
