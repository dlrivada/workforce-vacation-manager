# Patrón CQRS - Implementación y Análisis

**Última actualización**: 2025-10-30
**Estado**: Documentación de implementación intentada
**Piloto**: piloto-Net (.NET 9 + LanguageExt)

## Resumen Ejecutivo

Este documento describe el patrón CQRS (Command Query Responsibility Segregation) y analiza una implementación intentada en el proyecto piloto-Net. La implementación fue iniciada pero encontró desafíos técnicos que resultaron en un rollback temporal. Este documento sirve como:

1. **Guía educativa** sobre CQRS y su aplicación en arquitecturas funcionales
2. **Análisis post-mortem** de los desafíos encontrados
3. **Hoja de ruta** para una futura implementación exitosa

## Tabla de Contenidos

- [¿Qué es CQRS?](#qué-es-cqrs)
- [Beneficios del Patrón](#beneficios-del-patrón)
- [CQRS + Programación Funcional](#cqrs--programación-funcional)
- [Arquitectura Propuesta](#arquitectura-propuesta)
- [Implementación Intentada](#implementación-intentada)
- [Desafíos Encontrados](#desafíos-encontrados)
- [Estrategia Recomendada](#estrategia-recomendada)
- [Referencias](#referencias)

---

## ¿Qué es CQRS?

**CQRS (Command Query Responsibility Segregation)** es un patrón arquitectónico que separa las operaciones de lectura (queries) de las operaciones de escritura (commands).

### Principios Fundamentales

1. **Commands**
   - Representan intenciones de modificar el estado del sistema
   - Pueden fallar (validaciones, reglas de negocio)
   - Devuelven resultado de éxito/error, no datos
   - Ejemplos: `AllocateDayCommand`, `AllocateWeekCommand`

2. **Queries**
   - Representan peticiones de información
   - No modifican el estado del sistema (sin efectos secundarios)
   - Siempre devuelven datos
   - Ejemplos: `GetDayAllocationsQuery`, `GetAuditTrailQuery`

### Diferencia con CQS

CQRS extiende el principio CQS (Command-Query Separation) de Bertrand Meyer:

- **CQS**: Los métodos que devuelven valores no deben tener efectos secundarios
- **CQRS**: Modelos de datos separados para lecturas y escrituras

En nuestra implementación, usamos CQRS a nivel de separación de responsabilidades, sin modelos de datos completamente separados.

---

## Beneficios del Patrón

### 1. Separación de Responsabilidades

```mermaid
graph LR
    subgraph Commands["Commands (Modelo de Escritura)"]
        CV["• Validaciones"]
        CB["• Reglas de negocio"]
        CS["• Efectos secundarios"]
        CA["• Pista de auditoría"]
    end

    subgraph Queries["Queries (Modelo de Lectura)"]
        QN["• Sin validaciones"]
        QD["• Acceso directo a BD"]
        QP["• Proyecciones"]
        QF["• Lecturas rápidas"]
    end

    style Commands fill:#ffebee,stroke:#c62828,stroke-width:3px
    style Queries fill:#e3f2fd,stroke:#1976d2,stroke-width:3px
```

### 2. Optimización Independiente

- **Commands**: Pueden usar transacciones complejas, validaciones, lógica de negocio pesada
- **Queries**: Pueden optimizar con índices, caché, vistas materializadas

### 3. Escalabilidad

- Lecturas y escrituras pueden escalar independientemente
- Queries pueden usar réplicas de solo lectura
- Commands pueden tener diferentes estrategias de persistencia

### 4. Claridad de Intención

```csharp
// ❌ Antes: ¿Qué hace este método?
var result = await service.ProcessDay(request);

// ✅ Después: Intención clara
var result = await handler.HandleAsync(new AllocateDayCommand(...));
```

### 5. Testing Simplificado

- Commands y Queries se testean independientemente
- Handlers son pequeños y enfocados
- Mocks más simples (un handler, una responsabilidad)

---

## CQRS + Programación Funcional

Combinar CQRS con programación funcional (LanguageExt) potencia ambos paradigmas:

### Commands Funcionales

```csharp
public record AllocateDayCommand(
    string PeriodIdHex,
    string DeptIdHex,
    string EmployeeIdHex,
    string Day,
    string? IdempotencyKey = null
) : ICommand<Either<Error, AllocationResult>>;
```

**Ventajas**:

- Inmutabilidad garantizada (record)
- Tipo de retorno explícito con manejo de errores (`Either<Error, T>`)
- Composición funcional natural

### Queries Funcionales

```csharp
public record GetDayAllocationsQuery(
    string Day,
    string DeptIdHex
) : IQuery<List<DayAllocation>>;
```

**Ventajas**:

- Sin efectos secundarios (lectura pura)
- Cacheable por diseño
- Composable con LINQ y LanguageExt

### Pattern Matching

```csharp
return await handler.HandleAsync(command)
    .Match(
        Right: result => Results.Ok(result),
        Left: error => Results.Problem(error.Message)
    );
```

---

## Arquitectura Propuesta

### Estructura de Directorios

```
src/Api/
├── CQRS/
│   ├── ICommand.cs              # Interfaz marcador para commands
│   ├── IQuery.cs                # Interfaz marcador para queries
│   ├── ICommandHandler.cs       # Handler de command
│   ├── IQueryHandler.cs         # Handler de query
│   │
│   ├── Commands/
│   │   ├── AllocateDayCommand.cs
│   │   ├── AllocateWeekCommand.cs
│   │   └── CleanupExpiredSlotsCommand.cs
│   │
│   ├── Queries/
│   │   ├── GetDayAllocationsQuery.cs
│   │   ├── GetAuditTrailQuery.cs
│   │   ├── CheckDuplicatesQuery.cs
│   │   ├── CheckConstraintsQuery.cs
│   │   └── GetSystemStatsQuery.cs
│   │
│   └── Handlers/
│       ├── AllocateDayCommandHandler.cs
│       ├── AllocateWeekCommandHandler.cs
│       ├── CleanupExpiredSlotsCommandHandler.cs
│       ├── GetDayAllocationsQueryHandler.cs
│       ├── GetAuditTrailQueryHandler.cs
│       ├── CheckDuplicatesQueryHandler.cs
│       ├── CheckConstraintsQueryHandler.cs
│       └── GetSystemStatsQueryHandler.cs
```

### Interfaces Base

```csharp
// Interfaz marcador para commands
public interface ICommand<TResult>
{
    // Intencionalmente vacía - solo para type safety
}

// Interfaz marcador para queries
public interface IQuery<TResult>
{
    // Intencionalmente vacía - solo para type safety
}

// Handler para ejecutar commands
public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<TResult> HandleAsync(TCommand command);
}

// Handler para ejecutar queries
public interface IQueryHandler<in TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    Task<TResult> HandleAsync(TQuery query);
}
```

### Ejemplo Completo: AllocateDay

#### 1. Command

```csharp
using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;

namespace VacationApi.CQRS.Commands;

public record AllocateDayCommand(
    string PeriodIdHex,
    string DeptIdHex,
    string EmployeeIdHex,
    string Day,
    string? IdempotencyKey = null,
    string? TraceId = null,
    string? RequestId = null
) : ICommand<Either<Error, AllocationResult>>;
```

#### 2. Handler

```csharp
using LanguageExt;
using LanguageExt.Common;
using VacationApi.Services;
using VacationApi.Models;

namespace VacationApi.CQRS.Handlers;

public class AllocateDayCommandHandler(IVacationService vacationService)
    : ICommandHandler<AllocateDayCommand, Either<Error, AllocationResult>>
{
    public async Task<Either<Error, AllocationResult>> HandleAsync(AllocateDayCommand command)
    {
        var request = new DayRequest(
            command.PeriodIdHex,
            command.DeptIdHex,
            command.EmployeeIdHex,
            command.Day);

        return await vacationService.AllocateDayAsync(
            request,
            command.IdempotencyKey,
            command.TraceId,
            command.RequestId);
    }
}
```

#### 3. Registro con Scrutor

```csharp
using Scrutor;

public static class CqrsConfiguration
{
    public static IServiceCollection AddCqrs(this IServiceCollection services)
    {
        // Auto-registrar todos los command handlers
        services.Scan(scan => scan
            .FromAssemblyOf<ICommand<object>>()
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<,>)))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        // Auto-registrar todos los query handlers
        services.Scan(scan => scan
            .FromAssemblyOf<IQuery<object>>()
            .AddClasses(classes => classes.AssignableTo(typeof(IQueryHandler<,>)))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        return services;
    }
}
```

#### 4. Uso en Endpoints

```csharp
private static async Task<IResult> AllocateDay(
    [FromBody] DayRequest request,
    ICommandHandler<AllocateDayCommand, Either<Error, AllocationResult>> handler,
    ILogger logger,
    HttpContext context)
{
    var command = new AllocateDayCommand(
        request.PeriodIdHex,
        request.DeptIdHex,
        request.EmployeeIdHex,
        request.Day,
        context.Request.Headers["Idempotency-Key"].FirstOrDefault(),
        context.Request.Headers["X-Trace-ID"].FirstOrDefault(),
        context.Request.Headers["X-Request-ID"].FirstOrDefault());

    var either = await handler.HandleAsync(command);

    return either.Match(
        Right: result => result.Status switch
        {
            "SUCCESS" => Results.Ok(new DayResponse(result.Status, request.Day, result.SlotId)),
            "FULL" => Results.Conflict(new DayResponse(result.Status, request.Day)),
            _ => Results.BadRequest(new DayResponse(result.Status, request.Day))
        },
        Left: error => Results.Problem(error.Message)
    );
}
```

---

## Implementación Intentada

### Timeline

1. **Fase 1**: Creación de interfaces base (ICommand, IQuery, ICommandHandler, IQueryHandler)
2. **Fase 2**: Implementación de Commands (AllocateDay, AllocateWeek, CleanupExpired)
3. **Fase 3**: Implementación de Queries (GetDayAllocations, GetAuditTrail, etc.)
4. **Fase 4**: Implementación de Handlers
5. **Fase 5**: Configuración de Scrutor para auto-registro
6. **Fase 6**: Refactorización de endpoints
7. **Fase 7**: Compilación → **32 errores**
8. **Fase 8**: Rollback completo

### Código Creado

Se crearon 17 archivos:

- 4 interfaces base
- 3 commands
- 5 queries
- 8 handlers
- 1 configuración DI

**Total líneas de código**: ~500 LOC

---

## Desafíos Encontrados

### 1. Errores de Compilación (32 errores)

#### Tipo de Error 1: Falta `using LanguageExt`

```
error CS0246: The type or namespace name 'Either<,>' could not be found
```

**Archivos afectados**: Commands y Handlers
**Causa**: Se olvidó incluir `using LanguageExt;` y `using LanguageExt.Common;`

#### Tipo de Error 2: Tipos de modelo no encontrados

```
error CS0246: The type or namespace name 'DayAllocation' could not be found
```

**Archivos afectados**: Queries y Handlers
**Causa**: Falta `using VacationApi.Models;` en archivos Query

#### Tipo de Error 3: Violaciones de constraint genérico

```
error CS0311: The type 'AllocateDayCommand' cannot be used as parameter type 'TCommand'
```

**Causa**: Inconsistencia entre definición de `ICommand<TResult>` y su uso en handlers

#### Tipo de Error 4: Parámetros opcionales mal ordenados

```
error CS1737: Optional parameters must appear after all required parameters
```

**Ubicación**: `AdminHREndpoints.GetAuditTrail`
**Causa**: Parámetro opcional `IConfiguration configuration = null!` antes de otros parámetros

### 2. Complejidad de Dependencias

La implementación requirió:

- Importar correctamente todos los namespaces en 17 archivos
- Definir tipos de resultado para cada Query
- Mantener coherencia entre Commands, Handlers y capa de Service existente

### 3. Falta de Verificación Incremental

**Error de proceso**: Se implementaron todos los archivos antes de verificar compilación
**Consecuencia**: 32 errores acumulados difíciles de resolver juntos

---

## Estrategia Recomendada

### Enfoque Incremental

#### Fase 0: Preparación

- [ ] Definir todos los tipos de resultado necesarios (`DayAllocation`, `AuditEvent`, etc.)
- [ ] Crear template con todos los `using` statements necesarios
- [ ] Configurar análisis estático (Roslyn analyzers)

#### Fase 1: Interfaces Core (✅ Compilación)

- [ ] Crear `ICommand<TResult>`
- [ ] Crear `IQuery<TResult>`
- [ ] Crear `ICommandHandler<TCommand, TResult>`
- [ ] Crear `IQueryHandler<TQuery, TResult>`
- [ ] **Checkpoint**: `dotnet build` debe pasar

#### Fase 2: Un Command de Prueba (✅ Compilación + Tests)

- [ ] Implementar `AllocateDayCommand`
- [ ] Implementar `AllocateDayCommandHandler`
- [ ] Registrar en DI manualmente (sin Scrutor todavía)
- [ ] Refactorizar endpoint `/requests/day`
- [ ] **Checkpoint**: `dotnet build && dotnet test` debe pasar

#### Fase 3: Resto de Commands (✅ Compilación + Tests)

- [ ] Implementar `AllocateWeekCommand` + Handler
- [ ] Implementar `CleanupExpiredSlotsCommand` + Handler
- [ ] Refactorizar endpoints correspondientes
- [ ] **Checkpoint**: `dotnet build && dotnet test` debe pasar

#### Fase 4: Una Query de Prueba (✅ Compilación + Tests)

- [ ] Implementar `GetDayAllocationsQuery`
- [ ] Implementar `GetDayAllocationsQueryHandler`
- [ ] Refactorizar endpoint `/admin/day-allocations`
- [ ] **Checkpoint**: `dotnet build && dotnet test` debe pasar

#### Fase 5: Resto de Queries (✅ Compilación + Tests)

- [ ] Implementar queries restantes + handlers
- [ ] Refactorizar admin endpoints
- [ ] **Checkpoint**: `dotnet build && dotnet test` debe pasar

#### Fase 6: Auto-registro con Scrutor

- [ ] Crear `CqrsConfiguration.AddCqrs()`
- [ ] Reemplazar registros manuales
- [ ] Verificar que DI resuelve correctamente
- [ ] **Checkpoint**: `dotnet build && dotnet test` debe pasar

#### Fase 7: Documentación y ADR

- [ ] Crear ADR documentando decisión de adoptar CQRS
- [ ] Actualizar documentación de arquitectura
- [ ] Ejemplos de uso para el equipo

### Tiempo Estimado

- Fase 0: 1 hora (preparación)
- Fase 1: 30 minutos (interfaces)
- Fase 2: 2 horas (primer command completo con tests)
- Fase 3: 1 hora (commands restantes)
- Fase 4: 1.5 horas (primera query con tests)
- Fase 5: 2 horas (queries restantes)
- Fase 6: 1 hora (Scrutor)
- Fase 7: 1 hora (docs)

**Total**: ~10 horas de trabajo enfocado

### Herramientas Recomendadas

1. **Roslyn Analyzers**

   ```xml
   <PackageReference Include="SonarAnalyzer.CSharp" Version="9.x" />
   ```

2. **Templates de Archivos** (.NET Templates)
   - Template para Commands
   - Template para Queries
   - Template para Handlers

3. **Scripts de Verificación**

   ```bash
   # verify-cqrs.sh
   dotnet build src/Api/Api.csproj && \
   dotnet test tests/Tests.csproj && \
   echo "✅ Checkpoint de fase CQRS pasado"
   ```

---

## Lecciones Aprendidas

### ❌ Qué NO hacer

1. **No implementar todo de golpe** sin verificar compilación
2. **No asumir** que todos los `using` statements son correctos
3. **No saltarse** la fase de diseño de tipos de resultado
4. **No refactorizar** múltiples endpoints simultáneamente

### ✅ Qué SÍ hacer

1. **Verificar compilación** después de cada archivo nuevo
2. **Usar templates** para garantizar imports correctos
3. **Testear cada handler** antes de pasar al siguiente
4. **Hacer commits pequeños** por fase
5. **Documentar decisiones** con ADRs

---

## Comparación: Antes vs. Después de CQRS

### Arquitectura Actual (Sin CQRS)

```mermaid
graph TD
    Endpoint["Endpoint<br/>• Validación<br/>• Mapeo<br/>• Logging"]
    Service["Service<br/>• Lógica de Negocio<br/>• Validación<br/>• Repositorio"]
    Repository["Repository<br/>• Acceso a BD<br/>• Mapeo"]

    Endpoint --> Service
    Service --> Repository

    style Endpoint fill:#e8eaf6,stroke:#3f51b5,stroke-width:2px
    style Service fill:#f3e5f5,stroke:#6a1b9a,stroke-width:2px
    style Repository fill:#ffebee,stroke:#c62828,stroke-width:2px
```

**Características**:

- ✅ Simple y directo
- ✅ Menos archivos
- ❌ Service hace demasiado (violación SRP)
- ❌ Difícil testear en aislamiento
- ❌ Lecturas y escrituras mezcladas

### Arquitectura con CQRS

```mermaid
graph TD
    subgraph Writes["ESCRITURAS (Commands)"]
        WEndpoint["Endpoint"]
        WHandler["Command Handler<br/>• Delega a Service"]
        WService["Service<br/>• Lógica de Negocio Pura"]
        WRepo["Repository"]

        WEndpoint --> WHandler
        WHandler --> WService
        WService --> WRepo
    end

    subgraph Reads["LECTURAS (Queries)"]
        REndpoint["Endpoint"]
        RHandler["Query Handler<br/>• Acceso Directo a BD"]
        RRepo["Repository"]

        REndpoint --> RHandler
        RHandler --> RRepo
    end

    style Writes fill:#ffebee,stroke:#c62828,stroke-width:3px
    style Reads fill:#e3f2fd,stroke:#1976d2,stroke-width:3px
    style WEndpoint fill:#e8eaf6,stroke:#3f51b5,stroke-width:2px
    style REndpoint fill:#e8eaf6,stroke:#3f51b5,stroke-width:2px
    style WHandler fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style RHandler fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style WService fill:#f3e5f5,stroke:#6a1b9a,stroke-width:2px
```

**Características**:

- ✅ Clara separación de responsabilidades
- ✅ Queries optimizadas (sin pasar por Service)
- ✅ Commands mantienen toda la lógica de negocio
- ✅ Fácil testear cada handler independientemente
- ✅ Escalabilidad independiente
- ❌ Más archivos y código boilerplate
- ❌ Curva de aprendizaje inicial

---

## Referencias

### Libros

- **"Implementing Domain-Driven Design"** - Vaughn Vernon (Capítulo CQRS)
- **"Patterns, Principles, and Practices of Domain-Driven Design"** - Scott Millett
- **"Functional Programming in C#"** - Enrico Buonanno (LanguageExt)

### Artículos

- [CQRS - Martin Fowler](https://martinfowler.com/bliki/CQRS.html)
- [CQRS Journey - Microsoft](https://docs.microsoft.com/en-us/previous-versions/msp-n-p/jj554200(v=pandp.10))
- [LanguageExt Wiki](https://github.com/louthy/language-ext/wiki)

### Ejemplos de Código

- [CQRS con MediatR](https://github.com/jbogard/MediatR/wiki)
- [Clean Architecture Template](https://github.com/jasontaylordev/CleanArchitecture)

### Herramientas

- **Scrutor**: <https://github.com/khellang/Scrutor>
- **LanguageExt**: <https://github.com/louthy/language-ext>
- **MediatR** (alternativa): <https://github.com/jbogard/MediatR>

---

## Conclusión

El patrón CQRS es una excelente adición a una arquitectura funcional con LanguageExt. Aunque la primera implementación encontró desafíos técnicos, estos son completamente resolubles siguiendo un enfoque incremental.

**Próximos pasos**:

1. Revisar y aprobar esta documentación
2. Decidir si implementar CQRS siguiendo la estrategia recomendada
3. Crear ADR (Architecture Decision Record) si se aprueba
4. Ejecutar implementación incremental con checkpoints

**Estado del proyecto**: Código estable, compilando correctamente, todos los tests pasando (35/35 ✅).
