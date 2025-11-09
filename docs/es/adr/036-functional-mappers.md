# ADR-036: Mappers Funcionales para Conversiones de Tipos

**Estado:** Aceptado
**Fecha:** 2025-01-09
**Decisores:** Equipo de Desarrollo
**Historia Técnica:** Implementar mappers funcionales puros alineados con patrones de programación funcional

## Contexto y Planteamiento del Problema

Nuestro piloto .NET usa programación funcional extensivamente (LanguageExt, Railway-oriented programming, funciones puras). Necesitamos convertir entre:

1. **DTOs de API** ↔ **Comandos de Dominio** (ej: `DayRequest` → `AllocateDayCommand`)
2. **Resultados de Dominio** ↔ **Responses de API** (ej: `AllocationResult` → `DayResponse`)
3. **Errores** ↔ **Responses de Error HTTP** (ej: `Error` → `ErrorResponse`)
4. **Resultados de Query** ↔ **Responses de API** (ej: `DayAllocationsResult` → `DayAllocationsResponse`)

Los enfoques tradicionales de mapeo orientados a objetos (AutoMapper, constructores manuales) no se alinean bien con nuestra arquitectura funcional. ¿Cómo deberíamos implementar conversiones de tipos de manera funcional y composable?

## Factores de Decisión

- **Pureza funcional**: Mappers deben ser funciones puras sin efectos secundarios
- **Composabilidad**: Mappers deben componerse naturalmente con `Either`, `Option` y LINQ
- **Conversiones explícitas**: Sin magia - todas las transformaciones deben ser visibles
- **Seguridad de tipos**: Garantías en tiempo de compilación para todas las conversiones
- **Consistencia**: Patrón uniforme en todos los escenarios de mapeo
- **Testabilidad**: Fácil de testear unitariamente en aislamiento
- **Sin dependencias**: Evitar frameworks pesados de mapeo

## Opciones Consideradas

### Opción 1: AutoMapper

**Pros:**

- Mapeo basado en convenciones
- Reduce boilerplate

**Contras:**

- ❌ Configuración en runtime (no seguro en tiempo de compilación)
- ❌ Comportamiento mágico - no claro qué ocurre
- ❌ Dependencia pesada
- ❌ No funcional (configuración mutable)
- ❌ Difícil de debugear
- ❌ Pobre composabilidad con `Either`, `Option`

### Opción 2: Constructores Manuales en Lógica de Negocio

**Pros:**

- Sin dependencias externas
- Explícito

**Contras:**

- ❌ Viola Principio de Responsabilidad Única
- ❌ Lógica de negocio mezclada con lógica de transformación
- ❌ Difícil de testear transformaciones independientemente
- ❌ Duplicación entre endpoints similares

### Opción 3: Métodos de Extensión Funcionales (Mappers Estáticos Puros)

```csharp
// Definir funciones puras de mapeo como métodos de extensión
public static class VacationRequestMappers
{
    public static DayRequest ToDayRequest(this AllocateDayCommand command) =>
        new(command.PeriodIdHex, command.DeptIdHex, command.EmployeeIdHex, command.Day);

    public static AllocateDayCommand ToAllocateDayCommand(this DayRequest request, AllocationHeaders headers) =>
        new(request.PeriodIdHex, request.DeptIdHex, request.EmployeeIdHex, request.Day,
            headers.IdempotencyKey, headers.TraceId, headers.RequestId);
}

public static class VacationResponseMappers
{
    public static DayResponse ToDayResponse(this AllocationResult result, DayRequest request) =>
        new(result.Status, request.Day, result.SlotId);
}

// Uso en endpoint
var result = await command
    .ToAllocateDayCommand(headers)
    .Pipe(service.AllocateDayAsync)
    .Map(r => r.ToDayResponse(request));
```

**Pros:**

- ✅ Funciones puras (sin efectos secundarios)
- ✅ Conversiones explícitas
- ✅ Seguro en tiempo de compilación
- ✅ Sin dependencias externas
- ✅ Se compone naturalmente con LanguageExt (`Map`, `Bind`, `Match`)
- ✅ Fácil de testear
- ✅ Sigue principios funcionales
- ✅ Sintaxis de métodos de extensión habilita encadenamiento fluido

**Contras:**

- ⚠️ Más código que AutoMapper
- ⚠️ Necesidad de definir cada mapper manualmente

## Resultado de la Decisión

**Opción elegida: Opción 3 - Métodos de Extensión Funcionales (Mappers Estáticos Puros)**

Implementamos todas las conversiones de tipos como **métodos de extensión puros y estáticos** organizados en clases mapper dedicadas.

### Guías de Implementación

1. **Clases estáticas con métodos de extensión**:

   ```csharp
   public static class VacationRequestMappers { ... }
   public static class VacationResponseMappers { ... }
   public static class VacationErrorMappers { ... }
   public static class AdminQueryMappers { ... }
   ```

2. **Solo funciones puras** (sin efectos secundarios, sin estado):

   ```csharp
   // Bien: Función pura
   public static DayResponse ToDayResponse(this AllocationResult result, DayRequest request) =>
       new(result.Status, request.Day, result.SlotId);

   // Mal: Efectos secundarios
   public static DayResponse ToDayResponse(this AllocationResult result, DayRequest request)
   {
       _logger.LogInformation("Mapping..."); // ❌ Efecto secundario
       return new(result.Status, request.Day, result.SlotId);
   }
   ```

3. **Expression-bodied members** para claridad:

   ```csharp
   public static DayRequest ToDayRequest(this AllocateDayCommand command) =>
       new(command.PeriodIdHex, command.DeptIdHex, command.EmployeeIdHex, command.Day);
   ```

4. **Nombres descriptivos con prefijo `To`**:

   ```csharp
   ToDayRequest()
   ToDayResponse()
   ToAllocateDayCommand()
   ToDayErrorMapping()
   ```

5. **Aceptar contexto adicional vía parámetros**:

   ```csharp
   // Aceptar request original para devolver campos
   public static DayResponse ToDayResponse(this AllocationResult result, DayRequest request) =>
       new(result.Status, request.Day, result.SlotId);

   // Aceptar headers para enriquecimiento
   public static AllocateDayCommand ToAllocateDayCommand(this DayRequest request, AllocationHeaders headers) =>
       new(request.PeriodIdHex, request.DeptIdHex, request.EmployeeIdHex, request.Day,
           headers.IdempotencyKey, headers.TraceId, headers.RequestId);
   ```

6. **Pattern matching para mapeo de errores**:

   ```csharp
   public static ErrorMapping ToDayErrorMapping(this Error error)
   {
       var message = error.Message ?? "Unexpected error";
       return message switch
       {
           _ when startsWith("INVALID_DATE")
               => new ErrorMapping(400, new ErrorResponse("INVALID_DATE", "The provided date is invalid.")),
           _ when startsWith("INVALID_ID")
               => new ErrorMapping(400, new ErrorResponse("INVALID_ID", "One or more identifiers are invalid.")),
           _
               => new ErrorMapping(500, new ErrorResponse("DAY_ALLOCATION_FAILED", message))
       };

       bool startsWith(string prefix) => message.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
   }
   ```

7. **Componer con operadores de LanguageExt**:

   ```csharp
   // Map sobre Either
   var response = await result.Map(r => r.ToDayResponse(request));

   // Match sobre Either<Error, AllocationResult>
   return result.Match(
       Right: r => Results.Ok(r.ToDayResponse(request)),
       Left: e => e.ToDayErrorMapping().ToHttpResult()
   );
   ```

### Consecuencias Positivas

✅ **Pureza funcional**: Todos los mappers son funciones puras
✅ **Seguridad de tipos**: Garantías en tiempo de compilación
✅ **Composabilidad**: Funciona perfectamente con `Either`, `Option`, `Map`, `Bind`
✅ **Testabilidad**: Fácil de testear transformaciones unitariamente en aislamiento
✅ **Sin magia**: Todas las transformaciones son explícitas y visibles
✅ **Sin dependencias**: Cero frameworks externos de mapeo
✅ **Responsabilidad Única**: Mappers solo mapean, lógica de negocio permanece separada
✅ **Consistencia**: Patrón uniforme en toda la base de código
✅ **Sintaxis fluida**: Métodos de extensión habilitan encadenamiento legible
✅ **Performance**: Sin reflexión, sin configuración en runtime

### Consecuencias Negativas

⚠️ **Más código**: Necesidad de escribir cada mapper manualmente
⚠️ **Duplicación**: Mapeos similares para tipos similares

**Mitigación**:

- La explicitud es una característica, no un bug - hace las transformaciones obvias
- Snippets de código y plantillas reducen el esfuerzo manual
- La duplicación es mínima y aceptable por los beneficios ganados

## Ejemplos

### Request Mappers

```csharp
public static class VacationRequestMappers
{
    // DTO → Command
    public static AllocateDayCommand ToAllocateDayCommand(this DayRequest request, AllocationHeaders headers) =>
        new(request.PeriodIdHex, request.DeptIdHex, request.EmployeeIdHex, request.Day,
            headers.IdempotencyKey, headers.TraceId, headers.RequestId);

    public static AllocateWeekCommand ToAllocateWeekCommand(this WeekRequest request, AllocationHeaders headers) =>
        new(request.PeriodIdHex, request.DeptIdHex, request.EmployeeIdHex, request.StartDay,
            headers.TraceId, headers.RequestId);

    // Command → DTO (para caché de idempotencia)
    public static DayRequest ToDayRequest(this AllocateDayCommand command) =>
        new(command.PeriodIdHex, command.DeptIdHex, command.EmployeeIdHex, command.Day);

    // HttpContext → Headers
    public static AllocationHeaders ToAllocationHeaders(this HttpContext context)
    {
        Option<string> Header(string name) =>
            context.Request.Headers.TryGetValue(name, out var values)
                ? Optional(values.FirstOrDefault()).Filter(notEmpty)
                : Option<string>.None;

        var idempotencyKey = Header("Idempotency-Key").Match(Some: v => v, None: () => null);
        var traceId = Header("X-Trace-ID").IfNone(() => Guid.NewGuid().ToString("N"));
        var requestId = Header("X-Request-ID").IfNone(() => Guid.NewGuid().ToString("N"));

        return new AllocationHeaders(idempotencyKey, traceId, requestId);

        static bool notEmpty(string value) => !string.IsNullOrWhiteSpace(value);
    }
}
```

### Response Mappers

```csharp
public static class VacationResponseMappers
{
    // AllocationResult → DayResponse
    public static DayResponse ToDayResponse(this AllocationResult result, DayRequest request) =>
        new(result.Status, request.Day, result.SlotId);

    // WeekAllocationResult → WeekResponse
    public static WeekResponse ToWeekResponse(this WeekAllocationResult result, WeekRequest request) =>
        new(result.Status, request.StartDay,
            result.Slots?.Select(s => new DaySlotInfo(s.Day, s.SlotId)).ToList());

    // int → CleanupResponse
    public static CleanupResponse ToCleanupResponse(this int deletedCount) =>
        new(deletedCount);
}
```

### Error Mappers

```csharp
public readonly record struct ErrorMapping(int StatusCode, ErrorResponse Payload);

public static class VacationErrorMappers
{
    public static ErrorMapping ToDayErrorMapping(this Error error)
    {
        var message = error.Message ?? "Unexpected error";
        return message switch
        {
            _ when startsWith("INVALID_DATE")
                => new ErrorMapping(400, new ErrorResponse("INVALID_DATE", "The provided date is invalid.")),
            _ when startsWith("RATE_LIMIT_EXCEEDED")
                => new ErrorMapping(429, new ErrorResponse("RATE_LIMIT_EXCEEDED", "Too many requests. Try again later.")),
            _
                => new ErrorMapping(500, new ErrorResponse("DAY_ALLOCATION_FAILED", message))
        };

        bool startsWith(string prefix) => message.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }
}
```

### Uso en Endpoints

```csharp
// POST /requests/day
app.MapPost("/requests/day", async (DayRequest request, HttpContext context, IVacationService service) =>
{
    var headers = context.ToAllocationHeaders();
    var command = request.ToAllocateDayCommand(headers);
    var result = await service.AllocateDayAsync(command);

    return result.Match(
        Right: r => Results.Ok(r.ToDayResponse(request)),
        Left: e => e.ToDayErrorMapping().ToHttpResult()
    );
});

// GET /admin/stats
app.MapGet("/admin/stats", async (IAdminService service) =>
{
    var result = await service.GetSystemStatsAsync();
    return Results.Ok(result.ToResponse());
});
```

## Comparación con Alternativas

| Aspecto | AutoMapper | Constructores Manuales | Mappers Funcionales ✅ |
|---------|------------|------------------------|------------------------|
| **Pureza** | ❌ Config mutable | ✅ Puede ser puro | ✅ Siempre puro |
| **Seguridad de Tipos** | ❌ Runtime | ✅ Tiempo de compilación | ✅ Tiempo de compilación |
| **Composabilidad** | ❌ Pobre con Either/Option | ⚠️ Manual | ✅ Natural |
| **Testabilidad** | ⚠️ Test integración necesario | ✅ Fácil | ✅ Fácil |
| **Dependencias** | ❌ Pesada | ✅ Ninguna | ✅ Ninguna |
| **Explicitud** | ❌ Mágico | ✅ Explícito | ✅ Explícito |
| **SRP** | ✅ Separado | ❌ Mezclado con lógica | ✅ Separado |
| **Performance** | ⚠️ Reflexión | ✅ Directo | ✅ Directo |

## Cumplimiento

### ADRs Relacionados

- [ADR-030: Adoptar LanguageExt](./030-adopt-languageext-functional-programming.md) - Mappers se componen con tipos de LanguageExt
- [ADR-035: Patrón REPR](./035-repr-pattern-strong-typing.md) - Mappers transforman entre tipos Request/Response
- [ADR-023: Adoptar CQRS](./023-adopt-cqrs-pattern.md) - Mappers convierten DTOs a Commands/Queries

### Documentación Relacionada

- [Arquitectura Funcional Pura](../architecture/PURE_FUNCTIONAL_ARCHITECTURE.md)
- [Estándares de Documentación de Código](../standards/CODE_DOCUMENTATION_STANDARDS.md)

## Referencias

- [Documentación de LanguageExt](https://github.com/louthy/language-ext)
- [Functional Programming in C#](https://www.manning.com/books/functional-programming-in-c-sharp-second-edition)
- [Railway-Oriented Programming](https://fsharpforfunandprofit.com/rop/)
- [Extension Methods en C#](https://learn.microsoft.com/es-es/dotnet/csharp/programming-guide/classes-and-structs/extension-methods)

## Notas

- Todos los mappers están definidos en el directorio `src/Api/Mappers/`
- Los mappers son funciones puras - sin acceso a base de datos, sin logging, sin efectos secundarios
- Los métodos de extensión habilitan cadenas de transformación fluidas y legibles
- Pattern matching en mappers de errores proporciona mapeo flexible de códigos de error
- `ErrorMapping` es un record struct ligero para evitar allocaciones
- Los mappers pueden aceptar contexto adicional vía parámetros (headers, request original, etc.)
- Funciona perfectamente con `Either`, `Option`, `Map`, `Bind`, `Match` de LanguageExt
