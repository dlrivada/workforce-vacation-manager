# ADR-037: Migración de Scripts PowerShell a Aplicaciones C# de Archivo Único

**Estado:** Aceptado
**Fecha:** 2025-01-09
**Decisores:** Equipo de Desarrollo
**Historia Técnica:** Reemplazar scripts PowerShell con aplicaciones C# de archivo único aprovechando .NET 10 y C# 14

## Contexto y Planteamiento del Problema

El proyecto piloto-Net ha acumulado 12 scripts PowerShell para testing, benchmarking, gestión de datos y tareas de desarrollo. Aunque PowerShell funciona bien en Windows, presenta varias limitaciones:

1. **Inconsistencia multiplataforma**: PowerShell Core se comporta diferente entre Windows/Linux/macOS
2. **Tipado débil**: Verificación de tipos en runtime lleva a errores descubiertos tarde
3. **Soporte IDE limitado**: IntelliSense y debugging pobres comparado con C#
4. **Fragmentación de lenguaje**: Desarrolladores deben cambiar contexto entre C# (código app) y PowerShell (scripts)
5. **Gestión de dependencias**: Paquetes NuGet son más difíciles de usar en PowerShell
6. **Carga de mantenimiento**: Lógica de scripts duplica patrones ya en código C#

Dado que piloto-Net usa .NET 10 y C# 14, podemos aprovechar las nuevas capacidades de **aplicaciones de archivo único** (file-based programs) para crear scripts fuertemente tipados y mantenibles usando el mismo lenguaje que nuestra aplicación, sin depender de herramientas externas como `dotnet-script`.

## Factores de Decisión

- **Seguridad de tipos**: Verificación en tiempo de compilación para lógica de scripts
- **Experiencia de desarrollo**: Un solo lenguaje para app y scripts
- **Consistencia multiplataforma**: Comportamiento idéntico en todas las plataformas
- **Herramientas**: Soporte IntelliSense, debugging, refactoring
- **Mantenibilidad**: Más fácil de evolucionar junto al código de la app
- **Características modernas**: async/await, pattern matching, top-level statements
- **Acceso al ecosistema**: Ecosistema completo de paquetes NuGet
- **Sin proyectos dedicados**: Archivos `.cs` autocontenidos ejecutados con `dotnet run --file`

## Opciones Consideradas

### Opción 1: Mantener Scripts PowerShell

**Pros:**

- Sin esfuerzo de migración
- Familiaridad del equipo con PowerShell
- Funciona bien en Windows

**Contras:**

- ❌ Tipado débil (errores en runtime)
- ❌ Inconsistencias multiplataforma
- ❌ Pobre soporte IDE
- ❌ Fragmentación de lenguaje
- ❌ Integración NuGet limitada
- ❌ Difícil compartir código con app

### Opción 2: Scripts Bash

**Pros:**

- Universal en Linux/macOS
- Sintaxis simple para tareas de sistema

**Contras:**

- ❌ Tipado aún más débil que PowerShell
- ❌ Pobre soporte Windows
- ❌ Sin acceso al ecosistema .NET
- ❌ Manejo limitado de datos estructurados
- ❌ Lenguaje completamente diferente a C#

### Opción 3: Aplicaciones de Consola C# (con .csproj)

**Pros:**

- Características completas del lenguaje C#
- Tipado fuerte
- Excelentes herramientas

**Contras:**

- ❌ Requiere archivos `.csproj`
- ❌ Paso de compilación necesario
- ❌ Más boilerplate que scripts
- ❌ Iteración más lenta (editar-compilar-ejecutar)
- ❌ Excesivo para tareas simples

### Opción 4: Scripts C# con dotnet-script (archivos .csx)

```csharp
#!/usr/bin/env dotnet-script
#load "Shared/TestHelpers.csx"

var response = await ApiPost("https://localhost:5000/requests/day", new {
    periodIdHex = "aaaaa...",
    deptIdHex = "bbbbb...",
    employeeIdHex = NewEmployeeHex(),
    day = "2025-11-01"
});

Console.WriteLine($"Status: {response.StatusCode}");
Environment.Exit(response.StatusCode == 200 ? 0 : 1);
```

**Pros:**

- ✅ Tipado fuerte con verificación en tiempo de compilación
- ✅ Mismo lenguaje que la aplicación
- ✅ Consistencia multiplataforma
- ✅ Excelente soporte IDE
- ✅ Acceso completo al ecosistema NuGet
- ✅ Características modernas de C# (C# 13)
- ✅ No necesita `.csproj`
- ✅ Top-level statements (mínimo boilerplate)
- ✅ Puede hacer `#load` de utilidades compartidas
- ✅ Soporte shebang (`#!/usr/bin/env dotnet-script`)
- ✅ Iteración rápida (sin paso de compilación)

**Contras:**

- ⚠️ Requiere herramienta global `dotnet-script`
- ⚠️ Esfuerzo de migración

### Opción 5: Aplicaciones C# de archivo único con `dotnet run --file` ✅

```csharp
#pragma warning disable IDE0005
#:project Shared/ScriptSupport

using ScriptSupport;

var globals = await ScriptGlobals.CreateAsync();
await globals.Audit("health-check");

return 0;
```

**Pros:**

- ✅ Tipado fuerte con verificación de compilador
- ✅ Mismo lenguaje que la aplicación y acceso a C# 14
- ✅ Multiplataforma con tooling oficial .NET
- ✅ Sin dependencias externas (solo SDK .NET 10)
- ✅ Reutiliza proyectos compartidos mediante `#:project`
- ✅ Diagnósticos de compilación idénticos a la app
- ✅ Ejecutable con `dotnet run --file` sin `.csproj` dedicado
- ✅ Integra Class Library `Shared/ScriptSupport`

**Contras:**

- ⚠️ Requiere SDK .NET 10 (preview a inicios de 2025)
- ⚠️ Necesita reorganizar utilidades compartidas en Class Library

## Resultado de la Decisión

**Opción elegida: Opción 5 - Aplicaciones C# de archivo único con `dotnet run --file`**

Migramos todos los scripts PowerShell a aplicaciones C# (`.cs`) que se ejecutan con el comando oficial `dotnet run --file`, eliminando la dependencia de `dotnet-script` y habilitando el uso de una Class Library compartida (`Shared/ScriptSupport`).

### Estrategia de Implementación

**Fase 1: Infraestructura & Scripts Core** (Completada)

1. Crear la librería compartida `piloto-Net/scripts/Shared/ScriptSupport/ScriptSupport.csproj` con helpers comunes (`ScriptGlobals`, `DockerHelpers`, `AuditLogger`).
2. Migrar scripts core a `.cs` file-based:
   - `test-api.cs`
   - `reset-test-data.cs`
   - `initialize-test-data.cs`
   - `generate-dev-cert.cs`

**Fase 2: Benchmarking & Testing Extendido** (Completada)
3. Convertir scripts de benchmark y stress:

- `benchmark-simple.cs`
- `benchmark-optimized.cs`
- `run-benchmarks.cs`
- `test-api-extended.cs`
- `test-api-dotnet.cs`

4. Exponer helpers para Artillery y pruebas mixtas desde ScriptSupport.

**Fase 3: Limpieza & Documentación** (Completada)
5. Archivar scripts PowerShell legados.
6. Actualizar `piloto-Net/scripts/README-CSHARP-SCRIPTS.md`.
7. Ajustar `CLAUDE.md` y guías internas para reflejar `dotnet run --file`.

### Guías de Implementación

1. **Nombrado de archivos**: Usar extensión `.cs` (file-based program)

   ```bash
   test-api.ps1  →  test-api.cs
   ```

2. **Directivas de proyecto** para compartir código**:**

   ```csharp
   #:project Shared/ScriptSupport
   ```

3. **Helpers globales**: Crear el objeto `ScriptGlobals` para configurar HTTP clients, acceso a Docker y logging.

4. **Async/await** para todas las llamadas I/O:

   ```csharp
   var response = await globals.Api.PostAsync(url, body);
   ```

5. **Tipado fuerte** y records para datos estructurados:

   ```csharp
   var body = new DayRequest(config.PeriodId, config.DeptId, globals.NewEmployee(), config.Day1);
   ```

6. **Códigos de salida explícitos**:

   ```csharp
   return results.AllPassed ? 0 : 1;
   ```

### Estructura de Utilidades Compartidas

**`Shared/ScriptSupport` (Class Library)**:

- `ScriptGlobals` - Inicializa configuración, HttpClient y logging
- `TestRunner` - Orquesta resultados de pruebas y reporting
- `DockerHelpers` - Ejecuta comandos PostgreSQL/MySQL vía Docker Compose
- `AuditLogger` - Registra eventos en la base de datos `audit_events`
- `HttpJsonClient` - Envuelve `HttpClient` con serialización System.Text.Json
- `ResultPrinter` - Renderiza reportes de tests y benchmarks

### Consecuencias Positivas

✅ **Tipado fuerte**: Errores atrapados en tiempo de compilación, no runtime
✅ **Mejor soporte IDE**: IntelliSense, Go To Definition, refactoring
✅ **Un solo lenguaje**: Sin cambio de contexto entre C# y PowerShell
✅ **Multiplataforma**: Comportamiento idéntico en Windows, Linux, macOS
✅ **Características modernas de C#**: async/await, pattern matching, records
✅ **Ecosistema .NET completo**: Cualquier paquete NuGet puede usarse
✅ **Compartir código**: Utilidades fácilmente compartidas entre scripts
✅ **Debugging**: Herramientas estándar de debugging .NET funcionan
✅ **Consistencia**: Mismos estándares de código que la aplicación
✅ **Mantenibilidad**: Más fácil de evolucionar junto al código de la app

### Consecuencias Negativas

⚠️ **SDK 10 como prerrequisito**: Equipos deben tener instalado el SDK
⚠️ **Esfuerzo de migración**: Scripts necesitan reescribirse
⚠️ **Nueva convención**: Equipo debe interiorizar `dotnet run --file`

**Mitigación**:

- Distribuir imagen devcontainer con SDK 10 preinstalado.
- Documentación proporciona ejemplos claros y patrones
- Scripts son más simples en C# que PowerShell para mayoría de casos

## Ejemplos

### Script de Testing de API

**Antes (PowerShell)**:

```powershell
$emp1 = New-EmployeeHex
$response = Invoke-ApiPost `
    -Url "$($config.BaseUrl)/requests/day" `
    -Body @{
        periodIdHex = $config.PeriodId
        deptIdHex = $config.DeptId
        employeeIdHex = $emp1
        day = $config.Day1
    }

$runner.AddResult(
    "day request success",
    ($response.StatusCode -eq 200 -and $response.Body.Status -eq "SUCCESS"),
    "HTTP $($response.StatusCode)"
)
```csharp
var globals = await ScriptGlobals.CreateAsync();
var emp1 = globals.NewEmployee();
var response = await globals.Api.PostAsync(
   $"{config.BaseUrl}/requests/day",
   new DayRequest(config.PeriodId, config.DeptId, emp1, config.Day1)
);

runner.AddResult(
   "day request success",
   response.StatusCode == HttpStatusCode.OK && response.Body?.Status == "SUCCESS",
   $"HTTP {response.StatusCode}"
);
    "day request success",
    response.StatusCode == 200 && response.Body?.Status == "SUCCESS",
    $"HTTP {response.StatusCode}"
);
```

### Script de Query de Base de Datos

**Antes (PowerShell)**:

```powershell
$query = @"
SELECT COUNT(*) FROM day_slots
WHERE status='ALLOCATED' AND day='$day';
"@

$result = docker compose exec -T postgres sh -lc "psql -U app -d vacations -t -c `"$query`""
```

**Después (C#)**:

```csharp
var query = $$""
SELECT COUNT(*)
FROM day_slots
WHERE status = 'ALLOCATED' AND day = '{targetDay}';
"";

var result = await globals.Docker.PostgreSqlQueryAsync(query);
```

## Uso

### Ejecutar scripts

```bash
# Desde la raíz del repo
dotnet run --file piloto-Net/scripts/test-api.cs -- \
   --base-url https://localhost:5299 \
   --days 2025-11-01

# Desde el directorio scripts
cd piloto-Net/scripts
dotnet run --file test-api.cs -- --base-url https://localhost:5299
```

### Salida esperada

```
🔄 Preparing test data...
✅ Test data created successfully
[PASS] health endpoint
[PASS] day request success (2025-11-01 EMP)
[PASS] idempotency same key returns same result
...
============ RESUMEN ============
Passed 8/8
✅ All tests passed
```

## Cumplimiento

### ADRs Relacionados

- [ADR-017: Plataforma .NET 10 + C# 13](./017-dotnet10-csharp13-platform.md) - Habilita scripting C#
- [ADR-019: Minimal APIs](./019-minimal-apis-dotnet.md) - Scripts testean Minimal APIs
- [ADR-021: Framework de Testing xUnit](./021-xunit-testing-framework-dotnet.md) - Scripts complementan tests unitarios

### Documentación Relacionada

- [README Scripts piloto-Net](../../piloto-Net/scripts/README-CSHARP-SCRIPTS.md) - Guía de uso
- [CLAUDE.md](../../CLAUDE.md) - Convenciones del proyecto

## Referencias

- [Aplicaciones de archivo único en .NET 10](https://learn.microsoft.com/dotnet/core/project-sdk/overview#file-based-programs)
- [`dotnet run --file`](https://learn.microsoft.com/dotnet/core/tools/dotnet-run#run-a-file)
- [Top-Level Statements en C#](https://learn.microsoft.com/es-es/dotnet/csharp/fundamentals/program-structure/top-level-statements)
- [Novedades de C# 14](https://learn.microsoft.com/es-es/dotnet/csharp/whats-new/csharp-14)

## Notas

- La automatización principal vive en `scripts/` (p. ej. `benchmark-*.cs`, `run-benchmarks-comparison.cs`, `start-benchmarks.cs`) con utilidades compartidas en `scripts/Shared/ScriptSupport/`
- Scripts PowerShell se archivaron en `.backup/scripts-ps1-{fecha}/`
- Scripts usan características modernas de C#: top-level statements, pattern matching, async/await
- Validación de certificado SSL automáticamente bypassed para certs auto-firmados
- Scripts son multiplataforma (Windows, Linux, macOS)
- No se necesitan archivos `.csproj` dedicados - `dotnet run --file` compila y ejecuta en un paso
- Librería `Shared/ScriptSupport` centraliza lógica común y se referencia con `#:project`
