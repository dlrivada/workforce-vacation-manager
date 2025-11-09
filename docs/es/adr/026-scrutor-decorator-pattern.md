# ADR-016: Usar Scrutor para Registro Automático de Decoradores

**Estado:** Aceptado

**Fecha:** 2025-02-05

**Decisores:** Tech Lead, Desarrollador Senior .NET

**Historia Técnica:** Necesidad de aplicar cross-cutting concerns (validación, logging, retry, rate limiting) sin duplicación de código

---

## Contexto

La implementación CQRS de piloto-Net requiere aplicación consistente de cross-cutting concerns a través de todos los handlers de commands y queries:

- **Validación**: Validación de entrada antes de ejecutar lógica de negocio
- **Auditoría**: Logging de todos los cambios de estado para cumplimiento
- **Lógica de Retry**: Manejo de fallos transitorios para operaciones de base de datos
- **Rate Limiting**: Prevenir abuso de endpoints de API
- **Correlation IDs**: Tracking de requests a través de operaciones distribuidas
- **Idempotencia**: Prevenir operaciones duplicadas de reintentos
- **Métricas**: Monitoreo de rendimiento y observabilidad
- **Caching**: Caché de resultados de queries para rendimiento

Añadir manualmente estos concerns a cada handler resultaría en:

- Duplicación masiva de código (11 handlers × 8 concerns = 88 repeticiones)
- Handlers más difíciles de testear (concerns mezclados)
- Carga de mantenimiento (cambiar un concern = cambiar 11 archivos)
- Violación del Principio de Responsabilidad Única

Fuerzas en juego:

- **Requisitos de negocio**: Audit trail, idempotencia, rate limiting son obligatorios
- **Restricciones técnicas**: Necesidad de cero duplicación de código
- **Mantenibilidad**: Fácil añadir/remover/reordenar cross-cutting concerns
- **Capacidades del equipo**: Equipo familiarizado con patrón decorator
- **Testabilidad**: Debe poder testear handlers de forma aislada

---

## Decisión

Usar librería **Scrutor** para registro automático de decoradores vía escaneo de ensamblados con el siguiente enfoque:

**Implementación del Patrón Decorator:**

- Cada cross-cutting concern implementado como clase decoradora separada
- Los decoradores envuelven handlers de forma transparente
- Los decoradores pueden añadirse, removerse o reordenarse vía configuración DI
- Los handlers originales permanecen puros y enfocados en lógica de negocio

**Configuración de Scrutor:**

```csharp
services.Decorate<ICommandHandler<AllocateDayCommand>>((inner, provider) =>
    new ValidationDecorator<AllocateDayCommand>(
        new RetryDecorator<AllocateDayCommand>(
            new AuditDecorator<AllocateDayCommand>(
                new IdempotencyDecorator<AllocateDayCommand>(
                    new RateLimitDecorator<AllocateDayCommand>(
                        inner, provider.GetRequiredService<IRateLimiter>()
                    ), provider.GetRequiredService<IIdempotencyService>()
                ), provider.GetRequiredService<IAuditService>()
            ), provider.GetRequiredService<IRetryPolicy>()
        ), provider.GetRequiredService<IValidator>()
    )
);
```

**11 Decoradores Implementados:**

1. **ValidationDecorator** - Valida entrada de command/query
2. **RetryDecorator** - Maneja fallos transitorios
3. **AuditDecorator** - Registra todos los cambios de estado
4. **IdempotencyDecorator** - Previene operaciones duplicadas
5. **RateLimitDecorator** - Previene abuso de API
6. **CorrelationIdDecorator** - Rastrea requests a través de servicios
7. **MetricsDecorator** - Registra métricas de rendimiento
8. **CachingDecorator** - Cachea resultados de queries
9. **CircuitBreakerDecorator** - Previene fallos en cascada
10. **TimeoutDecorator** - Fuerza límites de tiempo de operación
11. **LoggingDecorator** - Structured logging

**Ordenamiento:** Los decoradores se aplican en orden específico para comportamiento correcto

- Validation → Idempotency → Rate Limiting → Retry → Circuit Breaker → Timeout → Audit → Metrics → Caching → Logging → Handler

---

## Consecuencias

### Consecuencias Positivas

- **Cero Duplicación de Código**: Cross-cutting concerns definidos una vez, aplicados en todos lados
- **Fácil Añadir/Remover**: Cambiar configuración DI, no código de handlers
- **Testabilidad**: Los handlers pueden testearse de forma aislada sin decoradores
- **Mantenibilidad**: Cambiar un decorador, todos los handlers se benefician
- **Composición**: Los decoradores pueden combinarse en cualquier orden
- **Type Safety**: El compilador fuerza uso correcto de decoradores
- **Separación Clara**: Lógica de negocio separada de concerns de infraestructura
- **55 Tests de Decoradores**: Cada decorador tiene cobertura comprehensiva de tests

### Consecuencias Negativas

- **Dependencia de Scrutor**: Dependencia de librería externa (mitigado por librería pequeña y estable)
- **Complejidad DI**: Configuración DI más compleja (mitigado por documentación clara)
- **Debugging**: Stack traces ligeramente más profundos (mitigado por nombres claros de decoradores)
- **Curva de Aprendizaje**: El equipo necesita entender patrón decorator (mitigado por documentación)

### Consecuencias Neutrales

- **Overhead de Rendimiento**: Mínimo (cada decorador es wrapper delgado, ~5-10µs por decorador)
- **Overhead de Memoria**: Mínimo (los decoradores son ligeros)

---

## Alternativas Consideradas

### Alternativa 1: Programación Orientada a Aspectos (PostSharp, Fody)

**Pros:**

- Sintaxis más limpia con atributos `[Audit]`, `[Retry]`
- Menos código de configuración DI
- Weaving en compile-time para mejor rendimiento

**Cons:**

- Herramienta externa modifica ensamblados compilados (magia)
- Más difícil de debugear (modificación de IL)
- Licencia comercial requerida para PostSharp
- Fody añade complejidad de build
- No compatible con enfoque funcional de LanguageExt

**Por qué se rechazó:** Demasiada magia, más difícil de entender y debugear

### Alternativa 2: Implementación Manual de Decoradores

**Pros:**

- Sin dependencias externas
- Control completo sobre implementación
- Explícito y claro

**Cons:**

- Duplicación masiva de código (11 handlers × 8 concerns)
- Alta carga de mantenimiento
- Fácil olvidar aplicar un concern
- Viola principio DRY

**Por qué se rechazó:** La duplicación de código es inaceptable para mantenibilidad

### Alternativa 3: MediatR Pipeline Behaviors

**Pros:**

- Patrón estándar de industria en .NET
- Soporte incorporado para pipeline behaviors
- Ecosistema rico

**Cons:**

- Requiere librería MediatR
- No compatible con nuestro enfoque LanguageExt
- Menos flexible que patrón decorator puro
- Fuerza abstracciones específicas

**Por qué se rechazó:** Queremos decoradores ligeros compatibles con LanguageExt

### Alternativa 4: Patrón Middleware

**Pros:**

- Similar a middleware de ASP.NET Core (familiar)
- Fácil de entender para desarrolladores .NET

**Cons:**

- Menos type-safe que decoradores
- Más difícil de testear de forma aislada
- Mayor overhead en runtime
- Dependencias menos explícitas

**Por qué se rechazó:** Los decoradores proporcionan mejor type safety y testabilidad

---

## Notas de Implementación

- Creado directorio `Decorators/` con un archivo por decorador
- Cada decorador implementa misma interfaz que handler (`ICommandHandler<T>` o `IQueryHandler<T>`)
- Decoradores inyectados vía constructor con handler interno y servicios requeridos
- Scrutor configurado en `Program.cs` con `services.Decorate<>()`
- El orden de decoradores importa - cuidadosamente elegido para comportamiento correcto:
  1. Validation primero (fail fast si entrada inválida)
  2. Idempotency temprano (detectar duplicados antes de operaciones costosas)
  3. Rate limiting (prevenir abuso)
  4. Retry + Circuit Breaker (manejar fallos)
  5. Timeout (prevenir operaciones colgadas)
  6. Audit (registrar después de que reintentos se establezcan)
  7. Metrics (medir ejecución final)
  8. Caching (optimización de queries)
  9. Logging al final (contexto completo)

**Estrategia de Testing:**

- 55 tests de decoradores verifican cada decorador de forma aislada
- Tests de integración verifican composición de decoradores
- Contract tests aseguran que decoradores no rompen contratos de handlers

**Timeline:**

- Día 1: Investigar Scrutor y patrón decorator
- Día 2-3: Implementar decoradores core (Validation, Audit, Retry)
- Día 4-5: Implementar decoradores restantes
- Día 6: Configurar Scrutor y testear composición
- Día 7: Escribir tests comprehensivos

**Dependencias:**

- [ADR-015](015-adopt-cqrs-pattern.md) - El patrón CQRS proporciona handlers para decorar
- [ADR-014](014-adopt-languageext-functional-programming.md) - LanguageExt para composición funcional

---

## Decisiones Relacionadas

- [ADR-015](015-adopt-cqrs-pattern.md) - Los handlers CQRS son decorados
- [ADR-014](014-adopt-languageext-functional-programming.md) - Programación funcional complementa decoradores
- [ADR-008](008-complete-audit-trail.md) - Decorator de audit implementa audit trail

---

## Referencias

- [Documentación del Patrón Decorator](../architecture/PATRON_DECORADOR.md)
- [Scrutor GitHub](https://github.com/khellang/Scrutor)
- [Guía de Inyección de Dependencias con Scrutor](../guides/INYECCION_DEPENDENCIAS_SCRUTOR.md)
- [Gang of Four - Patrón Decorator](https://en.wikipedia.org/wiki/Decorator_pattern)
- [Clean Architecture - Cross-Cutting Concerns](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
