# ADR-024: Patrón Decorator para Concerns Transversales

**Estado:** Aceptado

**Fecha:** 2025-01-25

**Decisores:** Equipo de arquitectura

**Historia Técnica:** Eliminación de duplicación de código en handlers CQRS para validación, retry, auditoría, rate limiting

---

## Contexto

piloto-Net usa el patrón CQRS con handlers de comando/consulta explícitos:

- `AllocateDayCommandHandler` - Asignar día individual
- `AllocateWeekCommandHandler` - Asignar semana de 5 días
- Handlers adicionales para consultas admin (estadísticas, duplicados, audit trail)

Cada handler necesita múltiples concerns transversales:

1. **Validación**: Verificar parámetros de entrada (rangos de fecha, IDs no nulos)
2. **Lógica de Retry**: Reintentar fallos transitorios de base de datos (deadlocks)
3. **Auditoría**: Registrar todas las operaciones con IDs de correlación
4. **Rate Limiting**: Prevenir abuso (futuro)
5. **Métricas**: Registrar timing, conteos de éxito/fallo

**Problema:** Repetir esta lógica en cada handler causa:

- Duplicación de código (4-5 handlers × 5 concerns = 20-25 copias)
- Inconsistencia (olvidó retry en un handler)
- Difícil de testear (lógica mezclada con lógica de negocio)
- Difícil de cambiar (actualizar política de retry → modificar todos los handlers)

**Objetivo:** Aplicar concerns uniformemente SIN duplicación de código, de forma testeable y componible.

---

## Decisión

Usar el **Patrón Decorator** para envolver handlers con concerns transversales:

- **Interfaz Base:** `IRequestHandler<TCommand, TResult>`
- **Decorators:** Wrappers transparentes implementando misma interfaz
- **Composición:** Apilar decorators alrededor del handler core
- **Registro:** Automático via Scrutor (ver [ADR-016](016-scrutor-decorator-pattern.md))

```csharp
// Handler core (lógica de negocio pura)
public class AllocateDayCommandHandler : IRequestHandler<AllocateDayCommand, Result<AllocationResult>>
{
    private readonly IVacationService _service;

    public AllocateDayCommandHandler(IVacationService service)
    {
        _service = service;
    }

    public async Task<Result<AllocationResult>> Handle(AllocateDayCommand command)
    {
        // Lógica de negocio pura, sin validación/retry/auditoría
        return await _service.AllocateDayAsync(
            command.DeptIdHex,
            command.Day,
            command.EmpIdHex
        );
    }
}

// Decorator de validación (aplicado a todos los handlers)
public class ValidationDecorator<TCommand, TResult> : IRequestHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    private readonly IRequestHandler<TCommand, TResult> _inner;
    private readonly IValidator<TCommand> _validator;

    public ValidationDecorator(
        IRequestHandler<TCommand, TResult> inner,
        IValidator<TCommand> validator)
    {
        _inner = inner;
        _validator = validator;
    }

    public async Task<TResult> Handle(TCommand command)
    {
        // Validar antes de delegar
        var validationResult = await _validator.ValidateAsync(command);
        if (!validationResult.IsValid)
        {
            return Result.Failure<TResult>(validationResult.Errors.First().ErrorMessage);
        }

        return await _inner.Handle(command);
    }
}

// Decorator de retry (aplicado a todos los handlers)
public class RetryDecorator<TCommand, TResult> : IRequestHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    private readonly IRequestHandler<TCommand, TResult> _inner;
    private readonly ILogger<RetryDecorator<TCommand, TResult>> _logger;

    public RetryDecorator(
        IRequestHandler<TCommand, TResult> inner,
        ILogger<RetryDecorator<TCommand, TResult>> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public async Task<TResult> Handle(TCommand command)
    {
        const int maxRetries = 3;
        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                return await _inner.Handle(command);
            }
            catch (DbException ex) when (attempt < maxRetries && IsTransient(ex))
            {
                _logger.LogWarning("Transient error on attempt {Attempt}, retrying...", attempt);
                await Task.Delay(TimeSpan.FromMilliseconds(100 * attempt)); // Exponential backoff
            }
        }

        throw new InvalidOperationException("Max retries exceeded");
    }

    private static bool IsTransient(DbException ex) =>
        ex.Message.Contains("deadlock") || ex.Message.Contains("timeout");
}

// Decorator de auditoría (aplicado a todos los handlers)
public class AuditDecorator<TCommand, TResult> : IRequestHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    private readonly IRequestHandler<TCommand, TResult> _inner;
    private readonly IAuditService _auditService;

    public AuditDecorator(
        IRequestHandler<TCommand, TResult> inner,
        IAuditService auditService)
    {
        _inner = inner;
        _auditService = auditService;
    }

    public async Task<TResult> Handle(TCommand command)
    {
        var correlationId = Guid.NewGuid();

        await _auditService.LogAsync("CommandStarted", command, correlationId);

        try
        {
            var result = await _inner.Handle(command);
            await _auditService.LogAsync("CommandCompleted", result, correlationId);
            return result;
        }
        catch (Exception ex)
        {
            await _auditService.LogAsync("CommandFailed", ex, correlationId);
            throw;
        }
    }
}
```

### Composición de Decorators (El Orden Importa)

```
Request
  ↓
ValidationDecorator (validar inputs)
  ↓
AuditDecorator (registrar inicio/fin)
  ↓
RetryDecorator (reintentar fallos transitorios)
  ↓
Core Handler (lógica de negocio)
  ↓
Response
```

---

## Consecuencias

### Consecuencias Positivas

- **Cero Duplicación de Código**: Validación/retry/auditoría escritos una vez, aplicados a todos los handlers
- **Componible**: Apilar decorators en cualquier orden (validación → auditoría → retry)
- **Testeable en Aislamiento**: Testear cada decorator independientemente con handler inner mock
- **Fácil Añadir Concerns**: Nuevo decorator (rate limiting, caché) afecta todos los handlers automáticamente
- **Separación de Concerns**: Los handlers core contienen solo lógica de negocio
- **Type-Safe**: Decorators genéricos funcionan con cualquier `IRequestHandler<TCommand, TResult>`

### Consecuencias Negativas

- **Indirección**: Call stack más profundo (4-5 capas en lugar de 1)
- **Complejidad de Depuración**: Recorrer decorators en debugger menos intuitivo
- **Complejidad de Registro**: Requiere Scrutor para registro automático de decorator (ver [ADR-016](016-scrutor-decorator-pattern.md))
- **Curva de Aprendizaje**: Desarrolladores no familiarizados con patrón decorator necesitan entrenamiento

### Consecuencias Neutrales

- **Sobrecarga de Rendimiento**: Mínima (pocas asignaciones extra por request, <1ms)
- **Dependencia de Orden**: El orden de decorator importa (validación debe ser la más externa)
- **Framework Agnóstico**: El patrón funciona sin frameworks MediatR/CQRS

---

## Alternativas Consideradas

### Alternativa 1: Programación Orientada a Aspectos (AOP) con Atributos

**Ventajas:**

- Sintaxis declarativa (atributos `[Validate]`, `[Retry]`, `[Audit]`)
- Sin clases decorator explícitas
- Menos boilerplate en registro

**Desventajas:**

- Requiere generación de código en runtime (Castle.DynamicProxy)
- Comportamiento mágico/implícito (difícil de rastrear)
- Los atributos no pueden componerse dinámicamente
- Sobrecarga de rendimiento (generación de proxy)
- Testing más complejo (mockear framework proxy)

**Ejemplo:**

```csharp
[Validate]
[Retry(MaxAttempts = 3)]
[Audit]
public class AllocateDayCommandHandler : IRequestHandler<...> { }
```

**Por qué se rechazó:** Los atributos ocultan la cadena de decorators, dificultando entender el flujo de control. Los decorators explícitos son más testeables y depurables. La generación de proxy en runtime añade complejidad.

### Alternativa 2: Pipeline Behavior (estilo MediatR)

**Ventajas:**

- Sintaxis limpia (behaviors registrados una vez, aplican a todos los requests)
- Orden controlado por orden de registro
- Patrón bien documentado (biblioteca MediatR)

**Desventajas:**

- Requiere dependencia framework MediatR
- Menos explícito (behaviors configurados en Startup, no visibles a nivel handler)
- Más difícil de testear (debe configurar pipeline completo)
- Framework lock-in (interfaz IPipelineBehavior específica de MediatR)

**Ejemplo:**

```csharp
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        // Validar
        return await next();
    }
}
```

**Por qué se rechazó:** piloto-Net evita MediatR para mantener patrón CQRS explícito (ver [ADR-015](015-adopt-cqrs-pattern.md)). El patrón Decorator logra el mismo objetivo sin dependencia de framework.

### Alternativa 3: Middleware en Pipeline HTTP

**Ventajas:**

- Incorporado en ASP.NET Core
- Aplica a todos los requests automáticamente
- Patrón bien entendido

**Desventajas:**

- Nivel de abstracción incorrecto (capa HTTP, no capa de lógica de negocio)
- No puede acceder a tipos comando/consulta (solo contexto HTTP)
- Más difícil de testear (requiere WebApplicationFactory)
- No puede aplicarse selectivamente por handler

**Ejemplo:**

```csharp
app.Use(async (context, next) =>
{
    // Validar request HTTP
    await next(context);
});
```

**Por qué se rechazó:** El middleware HTTP funciona a nivel incorrecto (requests HTTP, no comandos/consultas). No puede forzar reglas de validación en objetos comando. El patrón Decorator opera a nivel de abstracción correcto (lógica de negocio).

---

## Notas de Implementación

### Registro de Decorator con Scrutor

```csharp
// Program.cs (ver ADR-016 para configuración completa de Scrutor)
builder.Services.Scan(scan => scan
    .FromAssembliesOf(typeof(AllocateDayCommandHandler))
    .AddClasses(classes => classes.AssignableTo(typeof(IRequestHandler<,>)))
    .AsImplementedInterfaces()
    .WithScopedLifetime());

// Decorar todos los handlers con validación/auditoría/retry
builder.Services.Decorate(typeof(IRequestHandler<,>), typeof(ValidationDecorator<,>));
builder.Services.Decorate(typeof(IRequestHandler<,>), typeof(AuditDecorator<,>));
builder.Services.Decorate(typeof(IRequestHandler<,>), typeof(RetryDecorator<,>));
```

**Orden:** Último decorator registrado = capa más externa (aplicar validación primero).

### Testing de Decorators en Aislamiento

```csharp
public class RetryDecoratorTests
{
    [Fact]
    public async Task Handle_RetriesOnTransientFailure()
    {
        // Arrange
        var innerHandler = new Mock<IRequestHandler<AllocateDayCommand, Result<AllocationResult>>>();
        innerHandler.SetupSequence(h => h.Handle(It.IsAny<AllocateDayCommand>()))
            .ThrowsAsync(new DbException("Deadlock detected"))  // Intento 1: falla
            .ThrowsAsync(new DbException("Deadlock detected"))  // Intento 2: falla
            .ReturnsAsync(Result.Success(new AllocationResult(1))); // Intento 3: éxito

        var decorator = new RetryDecorator<AllocateDayCommand, Result<AllocationResult>>(
            innerHandler.Object,
            Mock.Of<ILogger<RetryDecorator<AllocateDayCommand, Result<AllocationResult>>>>()
        );

        // Act
        var result = await decorator.Handle(new AllocateDayCommand("aaa...", DateOnly.Parse("2026-12-25"), "bbb..."));

        // Assert
        Assert.True(result.IsSuccess);
        innerHandler.Verify(h => h.Handle(It.IsAny<AllocateDayCommand>()), Times.Exactly(3));
    }
}
```

### Consideraciones de Rendimiento

- **Profundidad de Stack**: 4-5 llamadas de método por request (sobrecarga despreciable, <1ms)
- **Asignaciones**: Una instancia de decorator por scope (compartida a través de tiempo de vida de request)
- **Resultados de Benchmark**: Sobrecarga de decorator ~0.5ms (vs 50-100ms tiempo de consulta de base de datos)

---

## Decisiones Relacionadas

- [ADR-016](016-scrutor-decorator-pattern.md) - La biblioteca Scrutor automatiza el registro de decorators
- [ADR-015](015-adopt-cqrs-pattern.md) - El patrón CQRS proporciona interfaz de handler para decorar
- [ADR-014](014-adopt-languageext-functional-programming.md) - El monad Result funciona perfectamente con decorators
- [ADR-023](023-xunit-testing-framework-dotnet.md) - Los tests xUnit verifican comportamiento de decorator

---

## Referencias

- [Decorator Pattern (Gang of Four)](https://refactoring.guru/design-patterns/decorator)
- [Scrutor Decoration](https://github.com/khellang/Scrutor#decoration)
- [Mark Seemann on Decorator Pattern](https://blog.ploeh.dk/2010/04/07/DependencyInjectionisLooseCoupling/)
- [Decorator vs Proxy vs Adapter](https://refactoring.guru/design-patterns/decorator/csharp/example)
- [Cross-Cutting Concerns in .NET](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/implement-resilient-applications/implement-resilient-entity-framework-core-sql-connections)
