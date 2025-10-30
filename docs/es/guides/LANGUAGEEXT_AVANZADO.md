# LanguageExt - Programación Funcional Avanzada en C#

Última actualización: 2025-10-30

## ¿Qué es LanguageExt?

LanguageExt es una biblioteca que trae la programación funcional de F# y Haskell a C#:

- **Either<L, R>**: Programación orientada a vías férreas para manejo de errores
- **Option<T>**: Seguridad funcional contra valores null
- **TryAsync<T>**: Composición de operaciones asíncronas con manejo de excepciones
- **Eff<RT>**: Sistema de efectos para operaciones componibles
- **Reader<E, A>**: Inyección de dependencias funcional
- **Validation<E, A>**: Acumulación de errores de validación
- **Seq<T>**: Colecciones inmutables con operaciones LINQ funcionales

**Documentación oficial**: <https://github.com/louthy/language-ext>

## Uso Actual en piloto-Net

### Nivel Básico (Ya Implementado)

#### Either<Error, T> - Programación Orientada a Vías Férreas

```csharp
// Todos los métodos retornan Either<Error, T>
public async Task<Either<Error, AllocationResult>> AllocateDayAsync(...)
{
    var validationResult = RequestValidation.ValidateDayRequest(request);
    if (validationResult.IsLeft)
        return validationResult.Map(_ => new AllocationResult(false, "INVALID"));

    // ... lógica de negocio

    return Right<Error, AllocationResult>(result);
}
```

**Ventajas**:

- No hay try-catch para control de flujo
- Errores explícitos en el tipo de retorno
- Composición con `Bind`, `Map`, `Match`

#### Option<T> - Seguridad contra Null

```csharp
// En lugar de valores nullable
Task<Option<Slot>> FindExistingAllocationAsync(...);

// Uso con pattern matching
var decision = existingAllocation.Match(
    Some: slot => AllocationDecision.AlreadyAllocated.Create(slot.SlotId),
    None: () => slotsAvailable
        ? AllocationDecision.CanAllocate.Instance
        : AllocationDecision.NoSlotsAvailable.Instance);
```

**Ventajas**:

- No más `NullReferenceException`
- Obliga al programador a manejar el caso None
- Composición LINQ

#### Match - Pattern Matching Funcional

```csharp
return result.Match(
    Right: allocation => Ok(allocation),
    Left: error => error.Code switch
    {
        "NO_SLOTS" => StatusCode(409, error),
        "INVALID_DATE" => BadRequest(error),
        _ => StatusCode(500, error)
    });
```

## Características Avanzadas

### 1. TryAsync<T> - Composición Asíncrona con Excepciones

#### Problema que Resuelve

```csharp
// Código tradicional con try-catch anidados
public async Task<AllocationResult> AllocateAsync(DayRequest request)
{
    try
    {
        var validated = await ValidateAsync(request);
        try
        {
            var allocated = await AllocateSlotAsync(validated);
            try
            {
                await AuditAsync(allocated);
                return allocated;
            }
            catch (AuditException ex)
            {
                // Manejar error de auditoría
            }
        }
        catch (AllocationException ex)
        {
            // Manejar error de asignación
        }
    }
    catch (ValidationException ex)
    {
        // Manejar error de validación
    }
}
```

#### Solución con TryAsync

```csharp
public TryAsync<AllocationResult> AllocateAsync(DayRequest request) =>
    from validated in TryAsync(() => ValidateAsync(request))
    from allocated in TryAsync(() => AllocateSlotAsync(validated))
    from audited in TryAsync(() => AuditAsync(allocated))
    select allocated;

// Ejecutar con manejo de errores
var result = await AllocateAsync(request).Match(
    Succ: allocation => Ok(allocation),
    Fail: ex => StatusCode(500, new { error = ex.Message }));
```

**Ventajas**:

- Composición limpia de operaciones asíncronas
- Manejo automático de excepciones
- Fácil de testear (evaluación perezosa)
- Recuperación de errores con `Match`

#### Ejemplo Real en piloto-Net

```csharp
// ErrorHandlingVacationServiceDecorator.cs (línea 22)
return await TryAsync(async () =>
    await inner.AllocateDayAsync(request, idempotencyKey, traceId, requestId))
.Match(
    Succ: result => result,
    Fail: ex =>
    {
        logger.LogError(ex, "Unhandled exception in AllocateDayAsync");
        return Left<Error, AllocationResult>(VacationError.UnexpectedError(ex));
    });
```

### 2. Eff<RT> - Sistema de Efectos con Runtime

#### Problema que Resuelve

```csharp
// Código tradicional: dependencias ocultas, difícil de testear
public class VacationService
{
    private readonly IVacationRepository _repo;
    private readonly ILogger _logger;

    public async Task<AllocationResult> AllocateAsync(DayRequest request)
    {
        // Dependencias inyectadas en el constructor (dependencias ocultas)
        // Difícil de mockear para tests
        // No es obvio qué efectos secundarios ocurren
    }
}
```

#### Solución con Eff<RT>

```csharp
// Runtime define todas las dependencias explícitamente
public interface IVacationRuntime
{
    IVacationRepository Repository { get; }
    ILogger<VacationServiceEff> Logger { get; }
}

// Eff<RT> hace los efectos explícitos en el tipo
public static Eff<IVacationRuntime, Either<Error, AllocationResult>> AllocateDayEff(
    DayRequest request,
    string? idempotencyKey = null)
{
    return from runtime in runtime<IVacationRuntime>()
           from validated in ValidateRequest(request)
           from result in ExecuteAllocation(runtime, request, idempotencyKey)
           select result;
}

// Ejecutar con runtime específico
var effect = AllocateDayEff(request, idempotencyKey);
var result = await effect.Run(productionRuntime);
```

**Ventajas**:

- Dependencias explícitas en el tipo
- Evaluación perezosa (no ejecuta hasta `.Run()`)
- Fácil de testear con runtime mock
- Composición de efectos con LINQ
- Separación total entre definición y ejecución

#### Cuándo Usar Eff<RT>

✅ **Usar cuando**:

- Necesitas testear lógica compleja sin mocks
- Quieres composición de efectos
- Necesitas múltiples implementaciones de runtime
- Quieres evaluación perezosa explícita

❌ **NO usar cuando**:

- Código simple que no necesita composición
- El equipo no está familiarizado con programación funcional
- Rendimiento crítico (Eff añade overhead mínimo)

### 3. Reader<E, A> - Inyección de Dependencias Funcional

#### Problema que Resuelve

```csharp
// Anti-patrón Service Locator
public class VacationService
{
    public async Task<AllocationResult> AllocateAsync(DayRequest request)
    {
        var repo = ServiceLocator.GetService<IVacationRepository>();
        var logger = ServiceLocator.GetService<ILogger>();
        // ...
    }
}
```

#### Solución con Reader

```csharp
public interface IAllocationContext
{
    IVacationService VacationService { get; }
    ILogger Logger { get; }
    string CorrelationId { get; }
}

// Reader hace la dependencia explícita
public static Reader<IAllocationContext, Task<Either<Error, AllocationResult>>>
    AllocateDayWithReader(DayRequest request)
{
    return from context in ask<IAllocationContext>()
           select context.VacationService.AllocateDayAsync(
               request,
               idempotencyKey: null,
               traceId: context.CorrelationId,
               requestId: context.CorrelationId);
}

// Ejecutar con contexto específico
var reader = AllocateDayWithReader(request);
var task = reader.Run(productionContext);
var result = await task;
```

**Ventajas**:

- No hay service locator
- Composición de operaciones que necesitan el mismo contexto
- Fácil cambiar la implementación del contexto
- Thread-safe por inmutabilidad

### 4. Validation<E, A> - Acumulación de Errores

#### Problema que Resuelve

```csharp
// Fail-fast: solo reporta el primer error
public Either<Error, DayRequest> ValidateRequest(string periodId, string deptId, string day)
{
    if (string.IsNullOrEmpty(periodId))
        return Left(Error.New("INVALID_PERIOD", "Period is required"));

    if (string.IsNullOrEmpty(deptId))
        return Left(Error.New("INVALID_DEPT", "Department is required"));

    // El usuario solo ve el primer error, debe corregir y reintentar
}
```

#### Solución con Validation (Applicative)

```csharp
public Validation<Error, DayRequest> ValidateRequestApplicative(
    string periodId, string deptId, string employeeId, string day)
{
    var validatePeriod = string.IsNullOrEmpty(periodId)
        ? Fail<Error, string>(Error.New("INVALID_PERIOD", "Period is required"))
        : Success<Error, string>(periodId);

    var validateDept = string.IsNullOrEmpty(deptId)
        ? Fail<Error, string>(Error.New("INVALID_DEPT", "Department is required"))
        : Success<Error, string>(deptId);

    var validateEmployee = string.IsNullOrEmpty(employeeId)
        ? Fail<Error, string>(Error.New("INVALID_EMPLOYEE", "Employee is required"))
        : Success<Error, string>(employeeId);

    var validateDay = string.IsNullOrEmpty(day)
        ? Fail<Error, string>(Error.New("INVALID_DAY", "Day is required"))
        : Success<Error, string>(day);

    // Combinar todas las validaciones - retorna TODOS los errores
    return (validatePeriod, validateDept, validateEmployee, validateDay)
        .Apply((p, d, e, dy) => new DayRequest(p, d, e, dy));
}

// Uso
var validation = ValidateRequestApplicative(periodId, deptId, employeeId, day);
validation.Match(
    Succ: request => Ok(request),
    Fail: errors => BadRequest(new { errors = errors.ToSeq() })); // Lista de TODOS los errores
```

**Ventajas**:

- El usuario ve todos los errores de una vez
- Mejor UX en formularios
- Validaciones independientes se ejecutan en paralelo

### 5. Seq<T> - Colecciones Inmutables Funcionales

#### Problema que Resuelve

```csharp
// Lista mutable con efectos secundarios
public List<string> ProcessResults(List<AllocationResult> results)
{
    var slotIds = new List<string>();
    foreach (var result in results)
    {
        if (result.Success && result.SlotId != null)
        {
            slotIds.Add(result.SlotId);
        }
    }
    slotIds.Sort();
    return slotIds.Distinct().ToList(); // Mutación in-place
}
```

#### Solución con Seq

```csharp
public Seq<string> ProcessResults(Seq<AllocationResult> results) =>
    results
        .Filter(r => r.Success)
        .Map(r => r.SlotId ?? "unknown")
        .Distinct()
        .OrderBy(id => id);
```

**Ventajas**:

- Inmutable (thread-safe)
- Composición funcional clara
- Evaluación perezosa (no ejecuta hasta iterar)
- Operaciones optimizadas

### 6. Memoization - Caché Funcional

```csharp
// Sin memoization: cálculo repetido
public string ValidateDay(string day)
{
    Thread.Sleep(100); // Operación costosa
    return DateTime.TryParse(day, out _) ? "VALID" : "INVALID";
}

// Con memoization: resultado cacheado automáticamente
var validator = memo<string, string>(day =>
{
    Thread.Sleep(100); // Solo se ejecuta una vez por entrada
    return DateTime.TryParse(day, out _) ? "VALID" : "INVALID";
});

// Llamadas subsecuentes son instantáneas
var result1 = validator("2026-12-25"); // Toma 100ms
var result2 = validator("2026-12-25"); // Instantáneo (cacheado)
```

## Comparación: Imperativo vs Funcional

### Ejemplo: Pipeline de Asignación

#### Código Imperativo Tradicional

```csharp
public async Task<string> AllocateAndNotify(DayRequest request)
{
    AllocationResult allocation;
    try
    {
        allocation = await AllocateSlotAsync(request);
    }
    catch (Exception ex)
    {
        return $"Allocation failed: {ex.Message}";
    }

    try
    {
        await AuditAsync(allocation);
    }
    catch (Exception ex)
    {
        return $"Audit failed: {ex.Message}";
    }

    try
    {
        await NotifyAsync(allocation);
    }
    catch (Exception ex)
    {
        return $"Notification failed: {ex.Message}";
    }

    return $"Successfully allocated slot: {allocation.SlotId}";
}
```

#### Código Funcional con LanguageExt

```csharp
public async Task<Either<Error, string>> AllocateAndNotify(DayRequest request) =>
    await AllocateSlotAsync(request)
        .BindAsync(allocation => AuditAsync(allocation).MapAsync(_ => allocation))
        .BindAsync(allocation => NotifyAsync(allocation).MapAsync(_ => allocation))
        .MapAsync(allocation => $"Successfully allocated slot: {allocation.SlotId}");
```

**Ventajas del enfoque funcional**:

- 15 líneas → 5 líneas
- No hay try-catch anidados
- Errores manejados automáticamente por Either
- Flujo de composición claro
- Programación orientada a vías férreas: éxito a la derecha, error a la izquierda

## Migración Incremental

### Paso 1: Usar Either en Lugar de Excepciones

```csharp
// Antes
public async Task<AllocationResult> AllocateAsync(DayRequest request)
{
    if (invalid) throw new ValidationException("...");
    return result;
}

// Después
public async Task<Either<Error, AllocationResult>> AllocateAsync(DayRequest request)
{
    if (invalid) return VacationError.InvalidDate;
    return Right<Error, AllocationResult>(result);
}
```

### Paso 2: Usar Option en Lugar de null

```csharp
// Antes
public async Task<Slot?> FindSlotAsync(string id) => ...;

// Después
public async Task<Option<Slot>> FindSlotAsync(string id) => ...;
```

### Paso 3: Usar TryAsync para Operaciones con Excepciones

```csharp
// Antes
try { var result = await Operation(); }
catch (Exception ex) { /* manejar */ }

// Después
await TryAsync(() => Operation())
    .Match(Succ: result => ..., Fail: ex => ...);
```

### Paso 4: Considerar Eff<RT> para Lógica Compleja

Solo si:

- La lógica necesita múltiples mocks para testear
- Necesitas composición avanzada
- Quieres separar definición de ejecución

## Tests con LanguageExt

### Test de Either

```csharp
[Fact]
public async Task AllocateDay_InvalidRequest_ReturnsLeft()
{
    var request = new DayRequest("", "", "", "");
    var result = await service.AllocateDayAsync(request);

    Assert.True(result.IsLeft);
    result.IfLeft(error => Assert.Equal("INVALID_DATE", error.Code));
}
```

### Test de TryAsync

```csharp
[Fact]
public async Task AllocateDay_ThrowsException_CapturedInFail()
{
    var mockService = new Mock<IVacationService>();
    mockService.Setup(s => s.AllocateDayAsync(...))
        .ThrowsAsync(new InvalidOperationException("DB error"));

    var decorator = new ErrorHandlingVacationServiceDecorator(mockService.Object, logger);

    var result = await TryAsync(() => decorator.AllocateDayAsync(...))
        .Match(
            Succ: _ => false,
            Fail: ex => ex.Message.Contains("DB error"));

    Assert.True(result);
}
```

### Test de Eff<RT>

```csharp
[Fact]
public async Task AllocateDayEff_WithMockRuntime_ReturnsExpected()
{
    // Arrange: Mock runtime (no necesita Moq)
    var mockRuntime = new TestVacationRuntime
    {
        Repository = new InMemoryVacationRepository(),
        Logger = new NullLogger<VacationServiceEff>()
    };

    var request = new DayRequest("aaa", "bbb", "ccc", "2026-12-25");

    // Act: Ejecutar efecto con mock runtime
    var effect = VacationServiceEff.AllocateDayEff(request, "test-key");
    var result = await effect.Run(mockRuntime);

    // Assert
    Assert.True(result.IsSucc);
    result.IfSucc(either => Assert.True(either.IsRight));
}
```

## Recursos

- **LanguageExt GitHub**: <https://github.com/louthy/language-ext>
- **Wiki Oficial**: <https://github.com/louthy/language-ext/wiki>
- **Railway-Oriented Programming**: <https://fsharpforfunandprofit.com/rop/>
- **Functional C# with LanguageExt**: <https://blog.ploeh.dk/2016/02/10/types-properties-software-designing-with-types/>
- **Código de ejemplo en piloto-Net**:
  - `Services/FunctionalEffects/VacationServiceEff.cs`
  - `Services/FunctionalEffects/LanguageExtAdvancedExamples.cs`
  - `Services/Decorators/ErrorHandlingVacationServiceDecorator.cs`

## Changelog

- **2025-10-30**: Documentación inicial de características avanzadas (Eff, Reader, TryAsync, Validation)
