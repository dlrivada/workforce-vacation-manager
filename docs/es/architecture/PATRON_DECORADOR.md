# Implementación del Patrón Decorador - Vacation Service

**Última actualización**: 2025-10-30
**Objetivo**: Separar preocupaciones transversales (logging, caché, métricas, manejo de errores, resiliencia, validación, auditoría) de la lógica de negocio

## 📊 Resumen Ejecutivo

`VacationService` ha sido exitosamente refactorizado para usar el **patrón decorador** con **Scrutor** para inyección de dependencias automática, separando la lógica de negocio de las preocupaciones transversales. Esto resulta en código más limpio, mantenible, testeable y resiliente.

### Resultado

✅ **35/35 tests pasando**
✅ **Compilación exitosa**
✅ **100% código funcional con LanguageExt + Pattern Matching**
✅ **Separación completa de preocupaciones**
✅ **9 decoradores implementados con Polly + Scrutor**

## 🎯 Preocupaciones Separadas Exitosamente

| Preocupación | Decorador | Responsabilidad | Tecnología |
|--------------|-----------|-----------------|------------|
| **Manejo de Errores** | `ErrorHandlingVacationServiceDecorator` | Try/catch centralizado, conversión a Either | LanguageExt |
| **Validación** | `ValidationVacationServiceDecorator` | Validaciones transversales (longitud, nulos, seguridad) | Custom |
| **Circuit Breaker** | `CircuitBreakerVacationServiceDecorator` | Protección contra fallos en cascada | Polly |
| **Retry** | `RetryVacationServiceDecorator` | Reintentos con backoff exponencial | Polly |
| **Caché** | `CachingVacationServiceDecorator` | Caché distribuida con Redis | Redis |
| **Métricas** | `MetricsVacationServiceDecorator` | Métricas Prometheus | prometheus-net |
| **Logging** | `LoggingVacationServiceDecorator` | Logging estructurado | ILogger |
| **Auditoría** | `AuditingVacationServiceDecorator` | Auditoría comprehensiva para cumplimiento | ILogger + Stopwatch |
| **Rate Limiting** | `RateLimitingVacationServiceDecorator` | Prevención de sobrecarga | Polly |

## 📁 Archivos Creados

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

### 3. Archivos Modificados

```
src/Api/Services/VacationService.cs
  - Eliminadas ~35 líneas de logging
  - Eliminadas ~40 líneas de manejo de errores repetido
  - Constructor simplificado (solo repositorio)
  - Ahora implementa IVacationService
  - Código limpio enfocado solo en lógica de negocio

src/Api/Configuration/ServiceConfiguration.cs
  - Usa Scrutor para registro automático de decoradores
  - Configuración declarativa de cadena de decoradores
  - Inyección de dependencias simplificada

src/Api/Endpoints/VacationEndpoints.cs
  - Usa IVacationService en lugar de VacationService
  - Manejo de errores adicional (429, 503)

tests/VacationServiceTests.cs
  - Constructor actualizado
  - Todos los tests aún pasando
```

## 🏗️ Arquitectura Resultante

### Flujo de Petición (de fuera hacia dentro)

```mermaid
graph TD
    HTTP["Petición HTTP"]
    Endpoint["VacationEndpoint"]
    RateLimit["RateLimitingDecorator<br/>🚦 100 req/s, burst 20<br/>(Polly)"]
    Auditing["AuditingDecorator<br/>📋 AUDIT_START, timing<br/>AUDIT_SUCCESS/FAILURE"]
    Logging["LoggingDecorator<br/>📝 Log de entrada + duración"]
    Metrics["MetricsDecorator<br/>📊 Contadores Prometheus<br/>+ histogramas"]
    Caching["CachingDecorator<br/>💾 Caché distribuida Redis"]
    Retry["RetryDecorator<br/>🔄 3 reintentos<br/>100ms→200ms→400ms<br/>(Polly)"]
    CircuitBreaker["CircuitBreakerDecorator<br/>⚡ 5 fallos → abierto 30s<br/>(Polly)"]
    Validation["ValidationDecorator<br/>✅ Longitud, nulos, seguridad"]
    ErrorHandling["ErrorHandlingDecorator<br/>🔧 Try/Catch + Either"]
    Core["VacationService (CORE)<br/>🎯 Solo lógica de negocio"]
    Repo["VacationRepository<br/>(Dapper)"]
    DB["PostgreSQL"]

    HTTP --> Endpoint
    Endpoint --> RateLimit
    RateLimit --> Auditing
    Auditing --> Logging
    Logging --> Metrics
    Metrics --> Caching
    Caching --> Retry
    Retry --> CircuitBreaker
    CircuitBreaker --> Validation
    Validation --> ErrorHandling
    ErrorHandling --> Core
    Core --> Repo
    Repo --> DB

    style HTTP fill:#e8eaf6,stroke:#3f51b5,stroke-width:2px
    style Endpoint fill:#e8eaf6,stroke:#3f51b5,stroke-width:2px
    style RateLimit fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style Auditing fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style Logging fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style Metrics fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style Caching fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style Retry fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style CircuitBreaker fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style Validation fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style ErrorHandling fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style Core fill:#f3e5f5,stroke:#6a1b9a,stroke-width:3px
    style Repo fill:#ffebee,stroke:#c62828,stroke-width:2px
    style DB fill:#e8f5e9,stroke:#2e7d32,stroke-width:2px
```

### Configuración en ServiceConfiguration.cs (con Scrutor)

```csharp
// Registrar servicio core con Scrutor - esto se convierte en la implementación
services.AddScoped<IVacationService, VacationService>();

// Decorar con preocupaciones transversales usando Scrutor
// Orden de decoradores (de dentro hacia fuera): Core → ErrorHandling → Validation → CircuitBreaker → Retry → Caching → Metrics → Logging → Auditing → RateLimiting
// Validation está posicionado temprano para fallar rápido en entradas inválidas (después de manejo de errores)
// Auditing está posicionado tarde para capturar ciclo de vida completo de operación incluyendo todos los efectos de decoradores
// RateLimiting está más externo para rechazar peticiones excesivas lo antes posible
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
- ✅ Orden claro y declarativo
- ✅ No se requieren métodos factory manuales
- ✅ Fácil añadir/eliminar decoradores sin cambiar código

## 🛡️ Resiliencia con Polly

### 1. Circuit Breaker

**Configuración**:

- Abre circuito después de **5 fallos consecutivos de infraestructura**
- Permanece abierto **30 segundos** antes de intentar recuperación
- Solo abre en errores de infraestructura (BD, Redis, red/IO)
- **NO** abre en errores de validación o lógica de negocio

**Estados**:

- **CERRADO**: Operación normal, peticiones pasan a través
- **ABIERTO**: Demasiados fallos, falla rápido sin llamar servicio interno
- **MEDIO-ABIERTO**: Probando recuperación, permite peticiones limitadas

**Errores que abren el circuito**:

- `TimeoutException` (incluye RedisTimeoutException)
- `NpgsqlException` (PostgreSQL)
- `RedisConnectionException`
- `SocketException`, `IOException`

**Estado HTTP**: 503 Service Unavailable cuando el circuito está abierto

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

- **100 peticiones por segundo** con burst allowance de 20
- Falla rápido (rechaza inmediatamente, sin encolar)
- Protege PostgreSQL y Redis de sobrecarga

**Estado HTTP**: 429 Too Many Requests cuando se excede el límite

## 🔒 Validación Transversal

### ValidationDecorator

Validaciones de seguridad e infraestructura (separadas de la validación de dominio):

**Límites de longitud** (prevención de SQL injection y DoS):

- **IDs**: máx 64 caracteres (MongoDB hex = 32, permitiendo margen)
- **Fechas**: máx 32 caracteres (YYYY-MM-DD = 10, permite ISO)
- **Claves de idempotencia**: máx 128 caracteres
- **IDs de Trace/Request**: máx 128 caracteres

**Validaciones**:

- Campos requeridos no null/vacío/whitespace
- Parámetros opcionales válidos si se proporcionan
- Logging de fallos de validación

**Separación de responsabilidades**:

- `RequestValidation` (dominio): Reglas de negocio (formato hex, rango de fechas)
- `ValidationDecorator` (infraestructura): Seguridad (longitudes, nulos)

## 📊 Auditoría para Cumplimiento

### AuditingDecorator

Proporciona pista de auditoría completa para cumplimiento regulatorio (SOX, GDPR, HIPAA, etc.):

**Información capturada**:

- Tipo de operación (AllocateDay, AllocateWeek, CleanupExpired)
- Parámetros de petición (period, department, employee, date)
- IDs de correlación (operation, trace, request, idempotency)
- Tiempo de ejecución en milisegundos (Stopwatch)
- Resultado (status, código/mensaje de error, IDs de slot)
- Timestamp UTC (automático vía ILogger)

**Prefijos de log**:

- `AUDIT_START`: Inicio de operación
- `AUDIT_SUCCESS`: Operación exitosa
- `AUDIT_FAILURE`: Operación fallida (error de negocio)
- `AUDIT_EXCEPTION`: Excepción inesperada

**Características**:

- Registra **TODAS** las operaciones (éxitos y fallos)
- No bloqueante (fallos de auditoría no fallan la operación)
- Posicionado tarde en la cadena para capturar estado final después de reintentos, circuit breaker, etc.

**Diferencia con auditoría de VacationService**:

- VacationService: Auditoría de negocio en BD (transaccional)
- AuditingDecorator: Auditoría de cumplimiento en logs (observabilidad)
- **Ambos necesarios**: BD para negocio, logs para cumplimiento/seguridad

## 📈 Métricas Implementadas (Prometheus)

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

**Consultas útiles**:

```promql
# Latencia P95 por operación
histogram_quantile(0.95, rate(vacation_allocation_duration_seconds_bucket[5m]))

# Latencia P99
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

Número de slots limpiados en última operación de limpieza.

## 🔍 Logging Estructurado

### Formato de Log

**Entrada**:

```
[INF] AllocateDayAsync called: Employee=abc...123, Day=2026-01-15, Dept=def...456
      TraceId=xyz789, RequestId=req123, IdempotencyKey=idem-abc
```

**Salida exitosa**:

```
[INF] AllocateDayAsync completed: Status=SUCCESS, SlotId=42, Duration=123ms
```

**Salida de error**:

```
[ERR] AllocateDayAsync failed: Error=FULL: No slots available, Duration=45ms
```

**Auditoría**:

```
[INF] AUDIT_START: AllocateDay | OperationId=xyz | TraceId=abc | ...
[INF] AUDIT_SUCCESS: AllocateDay | OperationId=xyz | Status=SUCCESS | SlotId=42 | DurationMs=123
```

## 💾 Caché Distribuida

### Configuración

- **Backend**: Redis
- **TTL**: 5 minutos
- **Estrategia**: Cache-aside
- **Clave**: `alloc-day:{idempotencyKey}`

### Comportamiento

1. **Con clave de idempotencia**:
   - Primera llamada: Cache MISS → BD → Guardar en caché
   - Segunda llamada: Cache HIT → Retornar de caché (0 consultas a BD)

2. **Sin clave de idempotencia**:
   - No cacheado (cache-through directamente a BD)

### Ventajas

- ✅ Reduce carga en PostgreSQL
- ✅ Mejora latencia P50/P95/P99
- ✅ Protege contra thundering herd
- ✅ Manejo elegante de errores de Redis (no rompe si Redis está caído)

## 🎯 Códigos de Estado HTTP

| Código de Estado | Error | Causa |
|-----------------|-------|-------|
| **200 OK** | - | Operación exitosa |
| **400 Bad Request** | `INVALID_DATE`, `INVALID_ID` | Errores de validación |
| **409 Conflict** | `FULL` | No hay slots disponibles (lógica de negocio) |
| **429 Too Many Requests** | `RATE_LIMIT_EXCEEDED` | Límite de tasa excedido |
| **500 Internal Server Error** | Otros errores | Errores inesperados |
| **503 Service Unavailable** | `SERVICE_UNAVAILABLE` | Circuit breaker está abierto |

## 🧪 Testing

### Tests del Core

Los tests unitarios testean el servicio core **sin decoradores**:

```csharp
// Test directo del core
var service = new VacationService(repository);
var result = await service.AllocateDayAsync(request);
```

### Tests de Integración

Los tests de integración usan el servicio **con decoradores**:

```csharp
// Test full stack vía WebApplicationFactory
var result = await _client.PostAsJsonAsync("/requests/day", request);
```

### Resultado

```
✅ 35/35 tests pasando
   - 9 tests VacationService (core)
   - 8 tests de integración (endpoints)
   - 12 tests de admin endpoints
   - 1 test de fairness
   - 5 tests adicionales (health, metrics, validaciones)
```

## 📊 Antes vs Después

### Antes (implementación inicial)

**VacationService.cs**:

- Logging mezclado en múltiples lugares
- Try/catch repetido 3 veces
- Caché declarada pero no usada
- Métricas no implementadas
- Sin resiliencia
- Difícil testear en aislamiento

### Después (con decoradores)

**VacationService.cs** (~280 líneas):

- Solo lógica de negocio pura
- Constructor simple (solo repositorio)
- Código limpio y enfocado

**+ 9 Decoradores** (~1,421 líneas totales):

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

- ✅ Lógica de negocio pura en core
- ✅ Preocupaciones transversales completamente separadas
- ✅ Fácil de testear (mockeo de interfaz)
- ✅ Composable (añadir/eliminar decoradores sin tocar core)
- ✅ Reutilizable (decoradores funcionan con cualquier IVacationService)
- ✅ Observable (métricas Prometheus + auditoría)
- ✅ Performante (caché Redis)
- ✅ Resiliente (circuit breaker + retry con Polly)
- ✅ Seguro (validación transversal + rate limiting)
- ✅ Conforme (auditoría comprehensiva)

## 🚀 Uso en Producción

### Dashboard Grafana Recomendado

**Métricas clave**:

1. **Throughput**: `rate(vacation_allocations_total[5m])`
2. **Latencia P95**: `histogram_quantile(0.95, rate(vacation_allocation_duration_seconds_bucket[5m]))`
3. **Tasa de errores**: `rate(vacation_allocations_total{status="error"}[5m])`
4. **Tasa de slots llenos**: `rate(vacation_allocations_total{result="full"}[5m])`
5. **Hits de rate limit**: Consultas de log para `RATE_LIMIT_EXCEEDED`
6. **Aperturas de circuit breaker**: Consultas de log para `Circuit breaker OPENED`

### Alertas Recomendadas

```yaml
# Alta latencia
- alert: VacationServiceHighLatency
  expr: histogram_quantile(0.95, rate(vacation_allocation_duration_seconds_bucket[5m])) > 0.5
  for: 5m
  annotations:
    summary: "Latencia P95 por encima de 500ms"

# Alta tasa de errores
- alert: VacationServiceHighErrorRate
  expr: rate(vacation_allocations_total{status="error"}[5m]) > 0.01
  for: 5m
  annotations:
    summary: "Tasa de errores por encima del 1%"

# Circuit breaker abierto
- alert: VacationServiceCircuitOpen
  expr: count_over_time({log_level="ERROR"} |= "Circuit breaker OPENED"[5m]) > 0
  for: 2m
  annotations:
    summary: "Circuit breaker está abierto - servicio degradado"

# Rate limiting activo
- alert: VacationServiceRateLimited
  expr: count_over_time({log_level="WARNING"} |= "Rate limit exceeded"[5m]) > 100
  for: 5m
  annotations:
    summary: "Alto número de peticiones con rate limit"
```

## 📚 Referencias

- [Decorator Pattern - Gang of Four](https://refactoring.guru/design-patterns/decorator)
- [Clean Architecture - Uncle Bob](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Polly Documentation](https://github.com/App-vNext/Polly)
- [Scrutor Documentation](https://github.com/khellang/Scrutor)
- [LanguageExt Documentation](https://github.com/louthy/language-ext)
- [Prometheus Best Practices](https://prometheus.io/docs/practices/naming/)

## 🎉 Conclusión

La implementación del patrón decorador ha sido **exitosa y está lista para producción**. Esto no es solo una opinión del autor, sino una práctica bien establecida en la industria que ofrece beneficios tangibles:

### Beneficios Logrados

1. **Código más limpio** y fácil de leer
2. **Separación completa de preocupaciones**
3. **Testeable** en aislamiento
4. **Composable y extensible**
5. **Observable** con métricas Prometheus + auditoría
6. **Performante** con caché Redis
7. **Resiliente** con Polly (circuit breaker + retry)
8. **Seguro** con validación transversal + rate limiting
9. **Conforme** con auditoría comprehensiva

### Stack Tecnológico

- **LanguageExt**: Railway-oriented programming con `Either<Error, T>`
- **Polly**: Resiliencia (circuit breaker, retry, rate limiting)
- **Scrutor**: Inyección de dependencias con decoradores
- **prometheus-net**: Métricas de observabilidad
- **Redis**: Caché distribuida
- **PostgreSQL + Dapper**: Persistencia con micro-ORM

### Estado Actual

✅ **Todos los tests pasando (35/35)**
✅ **Código listo para producción**
✅ **9 decoradores implementados**
✅ **Documentación completa**
✅ **Resiliencia a nivel empresarial**
