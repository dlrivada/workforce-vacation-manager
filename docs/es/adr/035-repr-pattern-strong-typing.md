# ADR-035: Patrón REPR - Tipado Fuerte para Requests y Responses

**Estado:** Aceptado
**Fecha:** 2025-01-09
**Decisores:** Equipo de Desarrollo
**Historia Técnica:** Implementar contratos de API con tipado fuerte para el piloto .NET

## Contexto y Planteamiento del Problema

Las Minimal APIs en .NET permiten definiciones flexibles de endpoints, pero esta flexibilidad puede llevar a:

1. **Tipado débil**: Usar tipos anónimos o diccionarios para requests/responses
2. **Pobre mantenibilidad**: Contratos poco claros entre API y consumidores
3. **Errores en tiempo de ejecución**: Incompatibilidades de tipos descubiertas solo en runtime
4. **Difícil testeo**: Complicado mockear y validar sin tipos explícitos
5. **Documentación pobre**: Sin contrato claro para consumidores de la API

¿Cómo deberíamos estructurar nuestros endpoints de API para maximizar la seguridad de tipos, mantenibilidad y claridad?

## Factores de Decisión

- **Seguridad de tipos**: Detectar errores en tiempo de compilación, no en ejecución
- **Claridad**: Contratos claros para consumidores de API (equipos frontend, docs API)
- **Mantenibilidad**: Fácil de refactor

izar y evolucionar

- **Testabilidad**: Sencillo de mockear y validar
- **Documentación**: Código autodocumentado mediante tipos fuertes
- **Compatibilidad**: Coincidir con el contrato de API de Node.js para consistencia cross-platform

## Opciones Consideradas

### Opción 1: Tipos Anónimos y Diccionarios

```csharp
app.MapPost("/requests/day", async (dynamic request) =>
{
    var day = request.day;
    var slotId = await AllocateDay(day);
    return new { status = "SUCCESS", slotId };
});
```

**Pros:**

- Rápido de escribir
- Flexible

**Contras:**

- Sin verificación de tipos en tiempo de compilación
- Errores en runtime por typos o campos faltantes
- Pobre soporte de IntelliSense
- Difícil de testear
- Sin documentación OpenAPI automática

### Opción 2: Patrón REPR (Request-Endpoint-Response)

```csharp
// Request con tipado fuerte
public record DayRequest(
    [Required] string PeriodIdHex,
    [Required] string DeptIdHex,
    [Required] string EmployeeIdHex,
    [Required] string Day);

// Response con tipado fuerte
public record DayResponse(
    string Status,
    string Day,
    long? SlotId = null);

// Endpoint con tipos explícitos
app.MapPost("/requests/day", async (DayRequest request, IVacationService service) =>
{
    var result = await service.AllocateDayAsync(request);
    return Results.Ok(new DayResponse(result.Status, request.Day, result.SlotId));
});
```

**Pros:**

- Seguridad de tipos en tiempo de compilación
- Contrato claro para consumidores
- Validación automática via Data Annotations
- Excelente soporte de IntelliSense
- Fácil de testear con mocks fuertemente tipados
- Documentación OpenAPI/Swagger automática
- Inmutable por defecto (records)
- Soporte de pattern matching

**Contras:**

- Más código para escribir inicialmente
- Tipos separados para cada endpoint

### Opción 3: DTOs Compartidos Sin Nombres Específicos de Endpoint

```csharp
public class AllocationRequest { ... }
public class AllocationResponse { ... }
```

**Pros:**

- Reutilizable entre múltiples endpoints

**Contras:**

- Poco claro qué endpoint usa qué DTO
- Tentación de añadir campos para múltiples casos de uso
- Más difícil de evolucionar independientemente
- Viola el Principio de Responsabilidad Única

## Resultado de la Decisión

**Opción elegida: Opción 2 - Patrón REPR**

Adoptamos el **Patrón REPR (Request-Endpoint-Response)** con tipos `record` fuertemente tipados para todos los endpoints de la API.

### Guías de Implementación

1. **Un par Request/Response por endpoint**:

   ```csharp
   public record DayRequest(...);           // Request para POST /requests/day
   public record DayResponse(...);          // Response para POST /requests/day
   public record WeekRequest(...);          // Request para POST /requests/week
   public record WeekResponse(...);         // Response para POST /requests/week
   ```

2. **Usar records de C# para inmutabilidad**:

   ```csharp
   public record DayRequest(
       [Required] string PeriodIdHex,
       [Required] string DeptIdHex,
       [Required] string EmployeeIdHex,
       [Required] string Day);
   ```

3. **Data Annotations para validación**:

   ```csharp
   public record DayRequest(
       [Required] string PeriodIdHex,
       [Required] [StringLength(32, MinimumLength = 32)] string DeptIdHex,
       ...);
   ```

4. **Documentación XML descriptiva**:

   ```csharp
   /// <summary>
   /// EN: Request for allocating a single vacation day
   /// ES: Solicitud para asignar un único día de vacaciones
   /// </summary>
   /// <param name="Day">ES: Fecha en formato ISO (YYYY-MM-DD)</param>
   public record DayRequest(...);
   ```

5. **Convención de nombres explícita**:
   - Requests: `{Operación}Request` (ej: `DayRequest`, `WeekRequest`)
   - Responses: `{Operación}Response` (ej: `DayResponse`, `WeekResponse`)
   - Consultas admin: `{Entidad}{Operación}Request/Response` (ej: `DayAllocationsRequest`)

6. **Nombres de propiedades coinciden con el contrato de API**:

   ```csharp
   // Coincidir exactamente con API de Node.js para compatibilidad cross-platform
   public record DayRequest(
       string PeriodIdHex,  // No PeriodId - coincide con Node.js
       string DeptIdHex,    // No DepartmentId
       string EmployeeIdHex,
       string Day);         // No Date
   ```

### Consecuencias Positivas

✅ **Seguridad en tiempo de compilación**: Typos e incompatibilidades de tipos detectados por el compilador
✅ **Contratos claros**: Equipos frontend saben exactamente qué enviar/esperar
✅ **Autodocumentado**: Los tipos sirven como documentación
✅ **Validación automática**: Data Annotations validados automáticamente
✅ **Generación OpenAPI**: Docs de Swagger generados automáticamente
✅ **Testabilidad**: Fácil de mockear y hacer asserts con tipos concretos
✅ **Confianza en refactoring**: Cambios rompen compilación, no runtime
✅ **Soporte IntelliSense**: IDE proporciona autocompletado y hints
✅ **Pattern matching**: Records soportan switch expressions y deconstrucción

### Consecuencias Negativas

⚠️ **Más boilerplate**: Necesidad de definir tipos para cada endpoint
⚠️ **Duplicación de código**: Algunos campos repetidos en requests similares
⚠️ **Esfuerzo inicial**: Toma tiempo definir todos los tipos por adelantado

**Mitigación**: Los beneficios superan ampliamente los costos. El boilerplate es manejable con:

- Snippets de código
- Generadores de código fuente (mejora futura)
- Records base compartidos para campos comunes (si es necesario)

## Ejemplos

### Endpoints Worker

```csharp
// POST /requests/day
public record DayRequest(
    [Required] string PeriodIdHex,
    [Required] string DeptIdHex,
    [Required] string EmployeeIdHex,
    [Required] string Day);

public record DayResponse(
    string Status,
    string Day,
    long? SlotId = null);

// POST /requests/week
public record WeekRequest(
    [Required] string PeriodIdHex,
    [Required] string DeptIdHex,
    [Required] string EmployeeIdHex,
    [Required] string StartDay);

public record WeekResponse(
    string Status,
    string StartDay,
    List<DaySlotInfo>? Slots = null);
```

### Endpoints Admin

```csharp
// GET /admin/day-allocations
public record DayAllocationsRequest(
    [Required] string Day,
    [Required] string DeptIdHex);

public record DayAllocationsResponse(
    string Day,
    string DeptIdHex,
    int Count,
    int MaxSlots,
    List<DayAllocationSlotResponse> Slots);

// GET /admin/stats
public record SystemStatsResponse(
    SlotStatsResponse Slots,
    AuditStatsResponse Audit);

public record SlotStatsResponse(int Total, int Allocated, int Available, double UtilizationPercent);
public record AuditStatsResponse(int TotalEvents);
```

### Error Responses

```csharp
public record ErrorResponse(string ErrorCode, string Message);
```

## Cumplimiento

### ADRs Relacionados

- [ADR-019: Minimal APIs para .NET](./019-minimal-apis-dotnet.md) - REPR complementa Minimal APIs
- [ADR-030: Adoptar LanguageExt](./030-adopt-languageext-functional-programming.md) - Records funcionan bien con patrones funcionales
- [ADR-036: Mappers Funcionales](./036-functional-mappers.md) - Mappers transforman entre tipos Request/Response

### Documentación Relacionada

- [Diseño de Contrato de API](./009-api-contract-design.md) - Estructura general de API
- [Estándares de Documentación de Código](../standards/CODE_DOCUMENTATION_STANDARDS.md)

## Referencias

- [REPR Pattern por Steve Smith](https://ardalis.com/repr-pattern/)
- [Documentación de C# Records](https://learn.microsoft.com/es-es/dotnet/csharp/language-reference/builtin-types/record)
- [Validación de Modelos en ASP.NET Core](https://learn.microsoft.com/es-es/aspnet/core/mvc/models/validation)
- [OpenAPI y Minimal APIs](https://learn.microsoft.com/es-es/aspnet/core/fundamentals/minimal-apis/openapi)

## Notas

- Todos los tipos request/response están definidos en `src/Api/Models/DTOs.cs`
- Los records son inmutables por defecto, soportando patrones de programación funcional
- Nombres de propiedades coinciden intencionalmente con la API de Node.js (`PeriodIdHex` no `PeriodId`) para compatibilidad cross-platform
- Data Annotations activan validación automática en Minimal APIs
- Documentación Swagger/OpenAPI generada automáticamente desde estos tipos
