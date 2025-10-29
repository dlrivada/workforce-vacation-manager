# Implementación del Patrón Decorador - Vacation Service

**Fecha**: 2025-10-29
**Última actualización**: 2025-10-29
**Objetivo**: Separar concerns transversales (logging, caché, métricas, manejo de errores, resiliencia, validación, auditoría) de la lógica de negocio

## 📊 Resumen Ejecutivo

Se ha refactorizado exitosamente `VacationService` para usar el **patrón decorador** con **Scrutor** para inyección de dependencias automática, separando la lógica de negocio de los concerns transversales. Esto resulta en código más limpio, mantenible, testeable y resiliente.

### Resultado

✅ **35/35 tests pasando**
✅ **Compilación exitosa**
✅ **Código 100% funcional con LanguageExt + Pattern Matching**
✅ **Separación completa de concerns**
✅ **9 decoradores implementados con Polly + Scrutor**

## 🎯 Concerns separados exitosamente

| Concern | Decorador | Responsabilidad | Tecnología |
|---------|-----------|-----------------|------------|
| **Error Handling** | `ErrorHandlingVacationServiceDecorator` | Try/catch centralizado, conversión a Either | LanguageExt |
| **Validation** | `ValidationVacationServiceDecorator` | Validaciones cross-cutting (longitud, nulls, seguridad) | Custom |
| **Circuit Breaker** | `CircuitBreakerVacationServiceDecorator` | Protección contra fallos en cascada | Polly |
| **Retry** | `RetryVacationServiceDecorator` | Reintentos con backoff exponencial | Polly |
| **Caching** | `CachingVacationServiceDecorator` | Caché distribuida con Redis | Redis |
| **Metrics** | `MetricsVacationServiceDecorator` | Métricas Prometheus | prometheus-net |
| **Logging** | `LoggingVacationServiceDecorator` | Logging estructurado | ILogger |
| **Auditing** | `AuditingVacationServiceDecorator` | Auditoría comprehensiva para compliance | ILogger + Stopwatch |
| **Rate Limiting** | `RateLimitingVacationServiceDecorator` | Prevención de sobrecarga | Polly |

## 📁 Archivos creados

### 1. Interfaz

```
src/Api/Services/IVacationService.cs
```

Define el contrato público del servicio.

### 2. Decoradores

```
src/Api/Services/Decorators/
├── ErrorHandlingVacationServiceDecorator.cs   (82 líneas)
├── ValidationVacationServiceDecorator.cs      (253 líneas)
├── CircuitBreakerVacationServiceDecorator.cs  (178 líneas)
├── RetryVacationServiceDecorator.cs           (121 líneas)
├── CachingVacationServiceDecorator.cs         (128 líneas)
├── MetricsVacationServiceDecorator.cs         (110 líneas)
├── LoggingVacationServiceDecorator.cs         (130 líneas)
├── AuditingVacationServiceDecorator.cs        (270 líneas)
├── RateLimitingVacationServiceDecorator.cs    (149 líneas)
└── README.md                                   (Documentación completa)
```

### 3. Archivos modificados

```
src/Api/Services/VacationService.cs
  - Eliminadas ~35 líneas de logging
  - Eliminadas ~40 líneas de error handling repetido
  - Constructor simplificado (solo repository)
  - Ahora implementa IVacationService
  - Código limpio enfocado solo en lógica de negocio

src/Api/Configuration/ServiceConfiguration.cs
  - Usa Scrutor para registro automático de decoradores
  - Configuración declarativa del chain de decoradores
  - Inyección de dependencias simplificada

src/Api/Endpoints/VacationEndpoints.cs
  - Usa IVacationService en lugar de VacationService
  - Manejo de errores adicionales (429, 503)

tests/VacationServiceTests.cs
  - Constructor actualizado
  - Todos los tests siguen pasando
```

## 🏗️ Arquitectura resultante

### Flujo de una request (de fuera hacia dentro)

```
HTTP Request
    ↓
VacationEndpoint
    ↓
RateLimitingDecorator         [100 req/s, burst 20] (Polly)
    ↓
AuditingDecorator             [AUDIT_START, timing, AUDIT_SUCCESS/FAILURE]
    ↓
LoggingDecorator              [Log entrada + duración]
    ↓
MetricsDecorator              [Prometheus counters + histograms]
    ↓
CachingDecorator              [Caché distribuida Redis]
    ↓
RetryDecorator                [3 reintentos con backoff 100ms→200ms→400ms] (Polly)
    ↓
CircuitBreakerDecorator       [5 fallos → abierto 30s] (Polly)
    ↓
ValidationDecorator           [Longitud, nulls, seguridad]
    ↓
ErrorHandlingDecorator        [Try/Catch + conversión a Either]
    ↓
VacationService (CORE)        [Solo lógica de negocio pura]
    ↓
VacationRepository (Dapper)
    ↓
PostgreSQL
```

### Configuración en ServiceConfiguration.cs (con Scrutor)

```csharp
// Register core service with Scrutor - this becomes the implementation
services.AddScoped<IVacationService, VacationService>();

// Decorate with cross-cutting concerns using Scrutor
// Decorator order (inside-out): Core → ErrorHandling → Validation → CircuitBreaker → Retry → Caching → Metrics → Logging → Auditing → RateLimiting
// Validation is positioned early to fail fast on invalid inputs (after error handling)
// Auditing is positioned late to capture complete operation lifecycle including all decorator effects
// RateLimiting is outermost to reject excessive requests as early as possible
services.Decorate<IVacationService, ErrorHandlingVacationServiceDecorator>();
services.Decorate<IVacationService, ValidationVacationServiceDecorator>();
services.Decorate<IVacationService, CircuitBreakerVacationServiceDecorator>();
services.Decorate<IVacationService, RetryVacationServiceDecorator>();
services.Decorate<IVacationService, CachingVacationServiceDecorator>();
services.Decorate<IVacationService, MetricsVacationServiceDecorator>();
services.Decorate<IVacationService, LoggingVacationServiceDecorator>();
services.Decorate<IVacationService, AuditingVacationServiceDecorator>();
services.Decorate<IVacationService, RateLimitingVacationServiceDecorator>();
```

**Ventajas de Scrutor**:

- ✅ Registro automático de decoradores
- ✅ Orden declarativo y claro
- ✅ No requiere factory methods manuales
- ✅ Fácil añadir/remover decoradores sin cambiar código

## 🛡️ Resiliencia con Polly

### 1. Circuit Breaker

**Configuración**:

- Abre el circuito después de **5 fallos consecutivos** de infraestructura
- Permanece abierto **30 segundos** antes de probar recuperación
- Solo abre en errores de infraestructura (DB, Redis, red/IO)
- **NO** abre en errores de validación o lógica de negocio

**Estados**:

- **CLOSED**: Operación normal, requests pasan
- **OPEN**: Demasiados fallos, fail-fast sin llamar al servicio interno
- **HALF-OPEN**: Probando recuperación, permite requests limitados

**Errores que abren el circuito**:

- `TimeoutException` (incluye RedisTimeoutException)
- `NpgsqlException` (PostgreSQL)
- `RedisConnectionException`
- `SocketException`, `IOException`

**HTTP Status**: 503 Service Unavailable cuando circuito abierto

### 2. Retry

**Configuración**:

- **3 intentos** con backoff exponencial: 100ms → 200ms → 400ms
- Solo reintenta errores transitorios (timeouts, conexiones)
- **NO** reintenta errores de validación o lógica de negocio

**Errores que se reintentan**:

- `TimeoutException`
- `NpgsqlException` (solo si `IsTransient == true`)
- `RedisConnectionException`
- `HttpRequestException`, `SocketException`, `IOException`

**Logging**: Cada reintento se registra con delay y número de intento

### 3. Rate Limiting

**Configuración**:

- **100 requests por segundo** con burst allowance de 20
- Fail-fast (rechaza inmediatamente, sin hacer cola)
- Protege PostgreSQL y Redis de sobrecarga

**HTTP Status**: 429 Too Many Requests cuando límite excedido

## 🔒 Validación Cross-Cutting

### ValidationDecorator

Validaciones de seguridad e infraestructura (separadas de validación de dominio):

**Límites de longitud** (prevención de SQL injection y DoS):

- **IDs**: max 64 caracteres (MongoDB hex = 32, permitiendo margen)
- **Fechas**: max 32 caracteres (YYYY-MM-DD = 10, permite ISO)
- **Idempotency keys**: max 128 caracteres
- **Trace/Request IDs**: max 128 caracteres

**Validaciones**:

- Campos requeridos no null/empty/whitespace
- Parámetros opcionales válidos si provistos
- Logging de fallas de validación

**Separación de responsabilidades**:

- `RequestValidation` (dominio): Reglas de negocio (hex format, rango fechas)
- `ValidationDecorator` (infraestructura): Seguridad (longitudes, nulls)

## 📊 Auditoría para Compliance

### AuditingDecorator

Proporciona audit trail completo para compliance regulatorio (SOX, GDPR, HIPAA, etc.):

**Información capturada**:

- Tipo de operación (AllocateDay, AllocateWeek, CleanupExpired)
- Parámetros de request (period, department, employee, date)
- IDs de correlación (operation, trace, request, idempotency)
- Tiempo de ejecución en milisegundos (Stopwatch)
- Resultado (status, error code/message, slot IDs)
- Timestamp UTC (automático vía ILogger)

**Prefijos de logs**:

- `AUDIT_START`: Inicio de operación
- `AUDIT_SUCCESS`: Operación exitosa
- `AUDIT_FAILURE`: Operación fallida (error de negocio)
- `AUDIT_EXCEPTION`: Excepción inesperada

**Características**:

- Registra **TODAS** las operaciones (éxitos y fallos)
- No-bloqueante (fallos de auditoría no fallan la operación)
- Posicionado tarde en el chain para capturar estado final después de reintentos, circuit breaker, etc.

**Diferencia con VacationService audit**:

- VacationService: Audit de negocio en DB (transaccional)
- AuditingDecorator: Audit de compliance en logs (observabilidad)
- **Ambos necesarios**: DB para negocio, logs para compliance/seguridad

## 📈 Métricas implementadas (Prometheus)

### Contadores

```promql
vacation_allocations_total{operation, status, result}
```

**Labels**:

- `operation`: `alloc_day`, `alloc_week`, `cleanup`
- `status`: `success`, `error`
- `result`: `success`, `full`, `failed`

### Histogramas

```promql
vacation_allocation_duration_seconds{operation, status}
```

**Buckets**: 1ms, 2ms, 4ms, 8ms, 16ms, 32ms, 64ms, 128ms, 256ms, 512ms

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

**Auditoría**:

```
[INF] AUDIT_START: AllocateDay | OperationId=xyz | TraceId=abc | ...
[INF] AUDIT_SUCCESS: AllocateDay | OperationId=xyz | Status=SUCCESS | SlotId=42 | DurationMs=123
```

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

## 🎯 HTTP Status Codes

| Status Code | Error | Causa |
|-------------|-------|-------|
| **200 OK** | - | Operación exitosa |
| **400 Bad Request** | `INVALID_DATE`, `INVALID_ID` | Errores de validación |
| **409 Conflict** | `FULL` | Sin slots disponibles (lógica de negocio) |
| **429 Too Many Requests** | `RATE_LIMIT_EXCEEDED` | Rate limit excedido |
| **500 Internal Server Error** | Otros errores | Errores inesperados |
| **503 Service Unavailable** | `SERVICE_UNAVAILABLE` | Circuit breaker abierto |

## 🧪 Testing

### Tests del core

Los tests unitarios prueban el servicio core **sin decoradores**:

```csharp
// Test directo del core
var service = new VacationService(repository);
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
   - 9 tests de VacationService (core)
   - 8 tests de integración (endpoints)
   - 12 tests de admin endpoints
   - 1 test de fairness
   - 5 tests adicionales (health, metrics, validations)
```

## 📊 Antes vs Después

### Antes (implementación inicial)

**VacationService.cs**:

- Logging mezclado en múltiples lugares
- Try/catch repetido 3 veces
- Caché declarada pero no usada
- Métricas no implementadas
- Sin resiliencia
- Difícil de testear en aislamiento

### Después (con decoradores)

**VacationService.cs** (~280 líneas):

- Solo lógica de negocio pura
- Constructor simple (solo repository)
- Código limpio y enfocado

**+ 9 Decoradores** (~1,421 líneas total):

- ErrorHandling (82)
- Validation (253)
- CircuitBreaker (178)
- Retry (121)
- Caching (128)
- Metrics (110)
- Logging (130)
- Auditing (270)
- RateLimiting (149)

**Beneficios**:

- ✅ Lógica de negocio pura en el core
- ✅ Concerns transversales completamente separados
- ✅ Fácil de testear (mock de interfaces)
- ✅ Composable (añadir/quitar decoradores sin tocar el core)
- ✅ Reutilizable (decoradores funcionan con cualquier IVacationService)
- ✅ Observable (métricas Prometheus + auditoría)
- ✅ Performante (caché Redis)
- ✅ Resiliente (circuit breaker + retry con Polly)
- ✅ Seguro (validación cross-cutting + rate limiting)
- ✅ Compliance (auditoría comprehensiva)

## 🚀 Uso en producción

### Dashboard de Grafana recomendado

**Métricas clave**:

1. **Throughput**: `rate(vacation_allocations_total[5m])`
2. **Latencia P95**: `histogram_quantile(0.95, rate(vacation_allocation_duration_seconds_bucket[5m]))`
3. **Tasa de errores**: `rate(vacation_allocations_total{status="error"}[5m])`
4. **Tasa de slots llenos**: `rate(vacation_allocations_total{result="full"}[5m])`
5. **Rate limit hits**: Queries en logs para `RATE_LIMIT_EXCEEDED`
6. **Circuit breaker opens**: Queries en logs para `Circuit breaker OPENED`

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

# Circuit breaker abierto
- alert: VacationServiceCircuitOpen
  expr: count_over_time({log_level="ERROR"} |= "Circuit breaker OPENED"[5m]) > 0
  for: 2m
  annotations:
    summary: "Circuit breaker is open - service degraded"

# Rate limiting activo
- alert: VacationServiceRateLimited
  expr: count_over_time({log_level="WARNING"} |= "Rate limit exceeded"[5m]) > 100
  for: 5m
  annotations:
    summary: "High number of rate-limited requests"
```

## 📚 Referencias

- [Decorator Pattern - Gang of Four](https://refactoring.guru/design-patterns/decorator)
- [Clean Architecture - Uncle Bob](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Polly Documentation](https://github.com/App-vNext/Polly)
- [Scrutor Documentation](https://github.com/khellang/Scrutor)
- [LanguageExt Documentation](https://github.com/louthy/language-ext)
- [Prometheus Best Practices](https://prometheus.io/docs/practices/naming/)

## 🎉 Conclusión

La implementación del patrón decorador ha sido **exitosa y production-ready**. Esta no es solo una opinión de un autor, sino una práctica bien establecida en la industria que ofrece beneficios tangibles:

### Beneficios logrados

1. **Código más limpio** y fácil de leer
2. **Separación completa de concerns**
3. **Testeable** en aislamiento
4. **Composable y extensible**
5. **Observable** con métricas Prometheus + auditoría
6. **Performante** con caché Redis
7. **Resiliente** con Polly (circuit breaker + retry)
8. **Seguro** con validación cross-cutting + rate limiting
9. **Compliant** con auditoría comprehensiva

### Stack de tecnologías

- **LanguageExt**: Railway-oriented programming con `Either<Error, T>`
- **Polly**: Resiliencia (circuit breaker, retry, rate limiting)
- **Scrutor**: Inyección de dependencias con decoradores
- **prometheus-net**: Métricas observabilidad
- **Redis**: Caché distribuida
- **PostgreSQL + Dapper**: Persistencia con micro-ORM

### Estado actual

✅ **Todos los tests pasan (35/35)**
✅ **Código listo para producción**
✅ **9 decoradores implementados**
✅ **Documentación completa**
✅ **Resiliencia de nivel enterprise**
