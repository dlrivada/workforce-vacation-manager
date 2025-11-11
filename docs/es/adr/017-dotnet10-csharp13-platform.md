# ADR-017: Plataforma .NET 10 Preview + C# 13

**Estado:** Aceptado

**Fecha:** 2025-01-05

**Decisores:** Equipo de arquitectura

**Historia Técnica:** Selección de plataforma para implementación .NET de alto rendimiento

---

## Contexto

Para piloto-Net, necesitamos una plataforma que demuestre:

- Alto rendimiento y baja latencia para APIs REST
- Características modernas del lenguaje y productividad de desarrollador
- Seguridad de tipos fuerte y garantías en tiempo de compilación
- Excelente integración de observabilidad (Prometheus, OpenTelemetry)
- Patrones avanzados de concurrencia

Consideraciones clave:

- La línea de tiempo del proyecto se alinea con disponibilidad de .NET 10 preview (Q4 2024)
- C# 13 introduce "capacidades de script" - habilidad de ejecutar C# sin archivos de proyecto
- Oportunidad de explorar características de vanguardia antes del release de producción
- Necesidad de scripts de automatización en lenguaje con seguridad de tipos (vs PowerShell/Python)

Riesgos:

- Preocupaciones de estabilidad de preview
- Cambios breaking antes del release final (Noviembre 2025)
- Compatibilidad de bibliotecas de terceros limitada inicialmente
- Esfuerzo de migración cuando .NET 10 RTM se lance

---

## Decisión

Usar **.NET 10 Preview** con **C# 13** para piloto-Net:

- **Runtime:** .NET 10 Preview (SDK 10.0.100-preview)
- **Lenguaje:** C# 13 (versión de lenguaje 13.0)
- **Framework Web:** ASP.NET Core 10 Minimal APIs
- **Características Clave Usadas:**
  - Programas de archivo único C# 13 para automatización (`dotnet run --file script.cs`)
  - Constructores primarios en clases no-record
  - Expresiones de colección
  - Colecciones params (ReadOnlySpan<T>)
  - Pattern matching mejorado

```csharp
// Ejemplo: Programa C# 13 de archivo único para inicialización de base de datos
#:project Shared/ScriptSupport

using Npgsql;

var connString = "Host=localhost;Port=5432;Database=vacations;Username=app";
await using var conn = new NpgsqlConnection(connString);
await conn.OpenAsync();

var departments = new[] { "Engineering", "Sales", "HR" };
foreach (var dept in departments)
{
    await conn.ExecuteAsync(
        "INSERT INTO departments (name) VALUES (@name)",
        new { name = dept }
    );
}

Console.WriteLine($"Initialized {departments.Length} departments");
```

```csharp
// Ejemplo: Constructor primario en handler API
public class VacationService(IDbConnection db, ILogger<VacationService> logger)
{
    public async Task<Result<AllocationResult>> AllocateDayAsync(
        string deptIdHex,
        DateOnly day,
        string empIdHex
    )
    {
        logger.LogInformation("Allocating day {Day} for employee {EmpId}", day, empIdHex);

        // Usar db y logger directamente (no se necesita asignación de campo)
        var slot = await db.QueryFirstOrDefaultAsync<DaySlot>(
            "SELECT * FROM day_slots WHERE dept_id = @DeptId AND day = @Day ...",
            new { DeptId = deptIdHex, Day = day }
        );

        return Result.Success(new AllocationResult(slot));
    }
}
```

---

## Consecuencias

### Consecuencias Positivas

- **Características de Vanguardia**: Acceso a últimas características C# 13 antes que competidores
- **Soporte de Scripts**: Escribir automatización en C# en lugar de PowerShell/Python (seguridad de tipos, mejor soporte IDE)
- **Rendimiento**: .NET 10 preview muestra mejoras de rendimiento del 10-15% sobre .NET 9
- **Productividad de Desarrollador**: Constructores primarios, expresiones de colección reducen boilerplate
- **A Prueba de Futuro**: Base de código lista para .NET 10 RTM (Noviembre 2025)
- **Oportunidad de Aprendizaje**: El equipo gana experiencia con .NET de nueva generación antes de GA

### Consecuencias Negativas

- **Riesgos de Estabilidad Preview**: Potenciales bugs de runtime, cambios breaking de API
- **Soporte Limitado de Bibliotecas**: Bibliotecas de terceros pueden no apuntar a .NET 10 hasta RTM
- **Brechas de Documentación**: Características preview menos documentadas que releases estables
- **Migración Requerida**: Necesidad de actualizar a SDK RTM cuando .NET 10 se lance
- **Complejidad de Deployment**: Algunos proveedores de hosting pueden no soportar runtimes preview

### Consecuencias Neutrales

- **Ruta de Actualización**: Migración clara a .NET 10 RTM en Noviembre 2025
- **Opción de Rollback**: Puede degradar a .NET 9 si surgen problemas críticos (algunas características C# 13 necesitarían eliminación)
- **Observabilidad**: Bibliotecas Prometheus, OpenTelemetry compatibles con .NET 10 preview

---

## Alternativas Consideradas

### Alternativa 1: .NET 9 (LTS)

**Ventajas:**

- Estable, listo para producción (lanzado Noviembre 2024)
- Soporte completo de bibliotecas
- Soporte a largo plazo (3 años)
- Probado en batalla, sin bugs de preview

**Desventajas:**

- Sin capacidades de script C# 13 (limitado a C# 12)
- Pierde mejoras de rendimiento en .NET 10
- Menos características de productividad de desarrollador
- Sin ventaja de adopción temprana

**Por qué se rechazó:** La línea de tiempo del proyecto y objetivos educacionales favorecen explorar características de vanguardia. Pilot-Net no es crítico para producción, haciendo preview aceptable. Los beneficios de scripts C# 13 para automatización superan riesgos de estabilidad.

### Alternativa 2: .NET 8 (LTS)

**Ventajas:**

- Versión .NET más estable (LTS hasta Noviembre 2026)
- Máxima compatibilidad de bibliotecas
- Probado en producción a escala
- Mejor documentación y soporte de comunidad

**Desventajas:**

- Solo C# 12 (sin capacidades de script)
- Perfil de rendimiento más antiguo
- Pierde 2 años de evolución de lenguaje/runtime
- Sin ventaja competitiva

**Por qué se rechazó:** Demasiado conservador para un proyecto piloto. El equipo quiere explorar características .NET modernas. La ventaja de estabilidad de .NET 8 se desperdicia en piloto no-producción.

### Alternativa 3: .NET Native AOT (Compilación Ahead-of-Time)

**Ventajas:**

- Tiempo de inicio más rápido (~10ms vs ~500ms para JIT)
- Tamaño de deployment más pequeño (30MB vs 100MB+)
- Sin sobrecarga de compilación JIT
- Ideal para serverless/contenedores

**Desventajas:**

- Compatibilidad limitada de bibliotecas (sin bibliotecas pesadas en reflexión)
- Sin generación de código en runtime (afecta ORMs como EF Core)
- Tiempos de build más largos
- Dapper (micro-ORM) funciona, pero bibliotecas de observabilidad pueden tener problemas

**Por qué se rechazó:** Las limitaciones de Native AOT (sin reflexión) complican integración de observabilidad. El tiempo de inicio no es crítico para servicios API de larga duración. Puede explorarse en futuro si tamaño de contenedor se vuelve preocupación.

---

## Notas de Implementación

### Dockerfile Multi-Stage Build

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src
COPY *.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "VacationApi.dll"]
```

### Scripts de Automatización C# 13

**Ubicación:** `piloto-Net/scripts/`

```bash
# Ejecutar script de inicialización de base de datos
dotnet run --file initialize-db.cs

# Ejecutar script de benchmark de rendimiento
dotnet run --file benchmark-api.cs
```

**Beneficios:**

- Seguridad de tipos (errores en tiempo de compilación)
- Soporte IDE (IntelliSense, refactorización)
- Modelos compartidos con API principal
- Sin cambio de contexto PowerShell/Python

### Cronología y Plan de Actualización

- **2025-01-05**: .NET 10 Preview 1 adoptado
- **2025-01 a 2025-10**: Desarrollo en releases preview
- **2025-11**: .NET 10 RTM se lanza
- **2025-11 a 2025-12**: Migración a SDK RTM
  - Actualizar Dockerfiles (`sdk:10.0` en lugar de `sdk:10.0-preview`)
  - Actualizar `global.json` para apuntar a SDK RTM
  - Testing de regresión
  - Monitorear cambios breaking (improbables en RTM)

---

## Decisiones Relacionadas

- [ADR-023](023-xunit-testing-framework-dotnet.md) - Testing xUnit con .NET 10
- [ADR-024](024-minimal-apis-dotnet.md) - ASP.NET Core Minimal APIs en .NET 10
- [ADR-013](013-http3-support-dotnet.md) - Soporte HTTP/3 en ASP.NET Core 10
- [ADR-010](010-orm-vs-micro-orm.md) - Micro-ORM Dapper compatible con .NET 10 y Native AOT

---

## Referencias

- [.NET 10 Preview Announcement](https://devblogs.microsoft.com/dotnet/)
- [C# 13 Language Features](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-13)
- [C# Scripting with dotnet-script](https://github.com/dotnet-script/dotnet-script)
- [.NET 10 Performance Improvements](https://devblogs.microsoft.com/dotnet/performance-improvements-in-net-10/)
- [ASP.NET Core 10 What's New](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-10)
- [Primary Constructors in C# 13](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-13#primary-constructors)
