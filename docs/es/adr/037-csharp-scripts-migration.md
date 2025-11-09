# ADR-037: Migración de Scripts PowerShell a Scripts C #

**Estado:** Aceptado
**Fecha:** 2025-01-09
**Decisores:** Equipo de Desarrollo
**Historia Técnica:** Reemplazar scripts PowerShell con scripts C# usando dotnet-script para aprovechar capacidades de .NET 10 y C# 13

## Contexto y Planteamiento del Problema

El proyecto piloto-Net ha acumulado 12 scripts PowerShell para testing, benchmarking, gestión de datos y tareas de desarrollo. Aunque PowerShell funciona bien en Windows, presenta varias limitaciones:

1. **Inconsistencia multiplataforma**: PowerShell Core se comporta diferente entre Windows/Linux/macOS
2. **Tipado débil**: Verificación de tipos en runtime lleva a errores descubiertos tarde
3. **Soporte IDE limitado**: IntelliSense y debugging pobres comparado con C#
4. **Fragmentación de lenguaje**: Desarrolladores deben cambiar contexto entre C# (código app) y PowerShell (scripts)
5. **Gestión de dependencias**: Paquetes NuGet son más difíciles de usar en PowerShell
6. **Carga de mantenimiento**: Lógica de scripts duplica patrones ya en código C#

Dado que piloto-Net usa .NET 10 y C# 13, podemos aprovechar las capacidades modernas de scripting C# via `dotnet-script` para crear scripts fuertemente tipados y mantenibles en el mismo lenguaje que nuestra aplicación.

## Factores de Decisión

- **Seguridad de tipos**: Verificación en tiempo de compilación para lógica de scripts
- **Experiencia de desarrollo**: Un solo lenguaje para app y scripts
- **Consistencia multiplataforma**: Comportamiento idéntico en todas las plataformas
- **Herramientas**: Soporte IntelliSense, debugging, refactoring
- **Mantenibilidad**: Más fácil de evolucionar junto al código de la app
- **Características modernas**: async/await, pattern matching, top-level statements
- **Acceso al ecosistema**: Ecosistema completo de paquetes NuGet
- **Sin archivos de proyecto**: Archivos `.csx` autocontenidos como `.ps1` de PowerShell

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

### Opción 4: Scripts C# con dotnet-script (archivos .csx) ✅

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

## Resultado de la Decisión

**Opción elegida: Opción 4 - Scripts C# con dotnet-script**

Migramos todos los scripts PowerShell a scripts C# (`.csx`) usando la herramienta global `dotnet-script`.

### Estrategia de Implementación

**Fase 1: Infraestructura & Scripts Core** (Completada)

1. Instalar `dotnet-script` globalmente: `dotnet tool install -g dotnet-script`
2. Crear utilidades compartidas:
   - `scripts/Shared/TestHelpers.csx` - Utilidades de testing de API
   - `scripts/Shared/DockerHelpers.csx` - Operaciones Docker/base de datos
3. Migrar scripts core:
   - `test-api.csx` - Tests de validación de API
   - `reset-test-data.csx` - Resetear datos de prueba
   - `initialize-test-data.csx` - Inicializar datos de benchmark
   - `generate-dev-cert.csx` - Generación de certificados SSL

**Fase 2: Benchmarking & Reportes** (Pendiente)
4. Migrar scripts de benchmark:

- `benchmark-simple.csx`
- `benchmark-optimized.csx`
- `run-benchmarks.csx`

5. Migrar scripts de cobertura/reportes:
   - `generate-coverage-report.csx`
   - `run-coverage-local.csx`
   - `generate-all-test-reports.csx`
6. Migrar scripts de testing extendido:
   - `test-api-extended.csx`
   - `test-api-dotnet.csx`

**Fase 3: Limpieza & Documentación**
7. Mover scripts PowerShell a `.backup/scripts-ps1-{fecha}/`
8. Actualizar `piloto-Net/README.md`
9. Actualizar convenciones en `CLAUDE.md`
10. Actualizar guías que referencian scripts PowerShell

### Guías de Implementación

1. **Nombrado de archivos**: Usar extensión `.csx` (C# Script)

   ```bash
   test-api.ps1  →  test-api.csx
   ```

2. **Shebang para Linux/macOS**:

   ```csharp
   #!/usr/bin/env dotnet-script
   ```

3. **Cargar utilidades compartidas**:

   ```csharp
   #load "Shared/TestHelpers.csx"
   #load "Shared/DockerHelpers.csx"
   ```

4. **Paquetes NuGet** (si es necesario):

   ```csharp
   #r "nuget: Newtonsoft.Json, 13.0.3"
   ```

5. **Async/await** para todo I/O:

   ```csharp
   var response = await ApiPost(url, body);
   ```

6. **Tipado fuerte** en lugar de hashtables:

   ```csharp
   // PowerShell:
   $body = @{ periodIdHex = "aaa"; day = "2025-01-01" }

   // C#:
   var body = new { periodIdHex = "aaa", day = "2025-01-01" };
   ```

7. **Códigos de salida**:

   ```csharp
   Environment.Exit(success ? 0 : 1);
   ```

### Estructura de Utilidades Compartidas

**`Shared/TestHelpers.csx`**:

- Clase `TestRunner` para organizar resultados de tests
- `ApiPost(url, body, headers)` - HTTP POST con bypass SSL
- `ApiGet(url, headers)` - HTTP GET con bypass SSL
- `NewEmployeeHex()` - Generar IDs de empleado para testing
- `TestApiHealth(baseUrl)` - Helper de health check
- Clase `ApiResponse` para respuestas estructuradas

**`Shared/DockerHelpers.csx`**:

- `PostgreSqlQuery(query, container)` - Ejecutar comandos PostgreSQL
- `MySqlQuery(query, container)` - Ejecutar comandos MySQL
- `GetContainerStats(container)` - Obtener stats CPU/memoria
- Clase `ResourceStats` para tracking de métricas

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

⚠️ **Requiere dotnet-script**: Desarrolladores deben instalar herramienta global
⚠️ **Esfuerzo de migración**: Scripts necesitan reescribirse
⚠️ **Curva de aprendizaje**: Equipo debe aprender convenciones dotnet-script

**Mitigación**:

- Instalación de `dotnet-script` es un comando: `dotnet tool install -g dotnet-script`
- Migración es incremental (Fase 1 completa, otras pendientes)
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
```

**Después (C#)**:

```csharp
var emp1 = NewEmployeeHex();
var response = await ApiPost(
    $"{config.BaseUrl}/requests/day",
    new {
        periodIdHex = config.PeriodId,
        deptIdHex = config.DeptId,
        employeeIdHex = emp1,
        day = config.Day1
    }
);

runner.AddResult(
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
var query = @"
SELECT COUNT(*) FROM day_slots
WHERE status='ALLOCATED' AND day='{day}';
";

var result = await DockerHelpers.PostgreSqlQuery(query);
```

## Uso

### Instalar dotnet-script

```bash
dotnet tool install -g dotnet-script
```

### Ejecutar scripts

```bash
# Con shebang (Linux/macOS)
./test-api.csx

# Con dotnet-script
dotnet script test-api.csx

# Desde cualquier directorio
cd piloto-Net/scripts
dotnet script test-api.csx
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

- [dotnet-script GitHub](https://github.com/dotnet-script/dotnet-script)
- [C# Scripting](https://learn.microsoft.com/es-es/archive/msdn-magazine/2016/january/essential-net-csharp-scripting)
- [Top-Level Statements en C#](https://learn.microsoft.com/es-es/dotnet/csharp/fundamentals/program-structure/top-level-statements)
- [C# 13 Novedades](https://learn.microsoft.com/es-es/dotnet/csharp/whats-new/csharp-13)

## Notas

- Todos los scripts C# están en directorio `piloto-Net/scripts/`
- Scripts PowerShell se moverán a `.backup/scripts-ps1-{fecha}/` después de migración completa
- Scripts usan características modernas de C#: top-level statements, pattern matching, async/await
- Validación de certificado SSL automáticamente bypassed para certs auto-firmados
- Scripts son multiplataforma (Windows, Linux, macOS)
- No se necesitan archivos `.csproj` - scripts son autocontenidos
- Migración es incremental: Fase 1 completa, otras en progreso
