# Guía de Testing

Esta guía cubre los procedimientos de testing para ambos pilotos de asignación de vacaciones Node.js y .NET.

---

## Tabla de Contenidos

- [Prerequisitos](#prerequisitos)
- [Tests Unitarios](#tests-unitarios)
- [Tests de Integración](#tests-de-integración)
- [Tests de Carga](#tests-de-carga)
- [Testing Manual](#testing-manual)

---

## Prerequisitos

Antes de ejecutar tests, asegúrese de tener:

- Dependencias de desarrollo instaladas
- Bases de datos de test configuradas
- Docker ejecutándose (para tests de integración)
- Artillery instalado (para tests de carga)

---

## Tests Unitarios

### Piloto Node.js

```bash
# Navegar al piloto Node.js
cd piloto-NodeJs/api

# Instalar dependencias
npm install

# Ejecutar tests unitarios
npm test

# Ejecutar tests con cobertura
npm run test:coverage

# Modo watch para desarrollo
npm run test:watch
```

### Piloto .NET

```bash
# Navegar a solución .NET
cd piloto-Net

# Restaurar dependencias
dotnet restore

# Ejecutar todos los tests
dotnet test

# Ejecutar tests con cobertura
dotnet test /p:CollectCoverage=true

# Ejecutar proyecto de test específico
dotnet test src/Api.Tests/Api.Tests.csproj
```

---

## Tests de Integración

Los tests de integración requieren contenedores de base de datos ejecutándose.

### Configurar Bases de Datos de Test

```bash
# Iniciar bases de datos de test
docker-compose -f docker-compose.test.yml up -d

# Verificar que las bases de datos están ejecutándose
docker ps | grep -E "mysql|postgres"
```

### Ejecutar Tests de Integración

**Node.js:**

```bash
# Configurar entorno de test
export NODE_ENV=test
export DB_HOST=localhost
export DB_PORT=3306

# Ejecutar tests de integración
npm run test:integration
```

**.NET:**

```bash
# Configurar entorno de test
export ASPNETCORE_ENVIRONMENT=Test
export CONNECTIONSTRINGS__DEFAULTCONNECTION="Host=localhost;Database=vacations_test;Username=app;Password=app"

# Ejecutar tests de integración
dotnet test --filter Category=Integration
```

---

## Tests de Carga

Los tests de carga simulan escenarios de alta concurrencia usando Artillery.

### Prerequisitos

```bash
# Instalar Artillery globalmente
npm install -g artillery

# Verificar instalación
artillery --version
```

### Ejecutar Tests de Carga

**Piloto Node.js:**

```bash
# Iniciar API Node.js
docker-compose up -d vacation-nodejs

# Esperar que el servicio esté listo
sleep 5

# Ejecutar test de carga
artillery run tests/load/node-load-test.yml

# Generar reporte HTML
artillery run --output report.json tests/load/node-load-test.yml
artillery report report.json
```

**Piloto .NET:**

```bash
# Iniciar API .NET
docker-compose up -d vacation-dotnet

# Esperar que el servicio esté listo
sleep 5

# Ejecutar test de carga
artillery run tests/load/dotnet-load-test.yml

# Generar reporte HTML
artillery run --output report.json tests/load/dotnet-load-test.yml
artillery report report.json
```

### Configuración de Ejemplo de Artillery

```yaml
config:
  target: 'http://localhost:3000'
  phases:
    - duration: 60
      arrivalRate: 10
      name: "Calentamiento"
    - duration: 120
      arrivalRate: 50
      name: "Carga sostenida"
    - duration: 60
      arrivalRate: 100
      name: "Carga pico"

scenarios:
  - name: "Asignar día de vacaciones"
    flow:
      - post:
          url: "/requests/day"
          json:
            periodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
            deptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
            employeeIdHex: "{{ $randomString() }}"
            day: "2025-12-25"
```

---

## Testing Manual

### Testing de Endpoints de API

Use curl o Postman para probar endpoints de API manualmente.

#### Asignar un Día

```bash
curl -X POST http://localhost:3000/requests/day \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: test-key-123" \
  -d '{
    "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    "employeeIdHex": "cccccccccccccccccccccccccccccccc",
    "day": "2025-12-25"
  }'
```

**Respuesta Esperada:**

```json
{
  "status": "SUCCESS",
  "day": "2025-12-25",
  "slotId": 12345
}
```

#### Asignar Semana Completa

```bash
curl -X POST http://localhost:3000/requests/week \
  -H "Content-Type: application/json" \
  -d '{
    "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    "employeeIdHex": "cccccccccccccccccccccccccccccccc",
    "startDay": "2025-12-23"
  }'
```

**Respuesta Esperada:**

```json
{
  "status": "SUCCESS",
  "startDay": "2025-12-23",
  "slots": [
    {"day": "2025-12-23", "slotId": 100},
    {"day": "2025-12-24", "slotId": 101},
    {"day": "2025-12-25", "slotId": 102},
    {"day": "2025-12-26", "slotId": 103},
    {"day": "2025-12-27", "slotId": 104},
    {"day": "2025-12-28", "slotId": 105},
    {"day": "2025-12-29", "slotId": 106}
  ]
}
```

#### Verificación de Salud

```bash
# Node.js
curl http://localhost:3000/health

# .NET
curl http://localhost:5000/health
```

---

## Almacenamiento y Reporte de Resultados de Tests

Este documento describe dónde se almacenan los resultados de los diferentes tipos de tests para su posterior consulta y documentación.

### Tipos de Tests y Ubicación de Resultados

#### Tests Unitarios y de Integración (xUnit)

**Comando**: `dotnet test`

**Ubicación por defecto**:

- No se persisten resultados por defecto
- Los resultados se muestran solo en consola

**Para generar archivos de resultados**:

```bash
# Generar reporte TRX (formato Visual Studio)
dotnet test --logger "trx;LogFileName=test-results.trx"
# Resultado: tests/TestResults/test-results.trx

# Generar reporte HTML
dotnet test --logger "html;LogFileName=test-results.html"
# Resultado: tests/TestResults/test-results.html

# Generar reporte JSON
dotnet test --logger "json;LogFileName=test-results.json"
# Resultado: tests/TestResults/test-results.json

# Generar múltiples formatos a la vez
dotnet test --logger "trx" --logger "html" --logger "json"
```

**Archivos generados**:

```
tests/
└── TestResults/
    ├── test-results.trx      # Visual Studio Test Results
    ├── test-results.html     # Reporte HTML legible
    └── test-results.json     # Datos estructurados JSON
```

#### Tests de Cobertura de Código

**Comando**: `dotnet test --collect:"XPlat Code Coverage"`

**Ubicación**:

```
tests/
└── TestResults/
    └── {guid}/
        └── coverage.cobertura.xml
```

**Generar reporte HTML de cobertura**:

```bash
# Instalar ReportGenerator (solo una vez)
dotnet tool install -g dotnet-reportgenerator-globaltool

# Generar reporte HTML
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"tests/TestResults/*/coverage.cobertura.xml" \
                -targetdir:"tests/coverage-report" \
                -reporttypes:Html

# Ver reporte: tests/coverage-report/index.html
```

#### Benchmarks de Rendimiento (BenchmarkDotNet)

**Comando**: `dotnet run -c Release --project Benchmarks`

**Ubicación**:

```
Benchmarks/
└── BenchmarkDotNet.Artifacts/
    ├── results/
    │   ├── *.html                    # Reportes HTML individuales por benchmark
    │   ├── *.csv                     # Datos tabulares CSV
    │   ├── *.md                      # Markdown para documentación
    │   └── *-report.json             # Datos estructurados JSON
    └── logs/
        └── *.log                     # Logs de ejecución
```

**Archivos importantes**:

- **HTML reports**: Visualización interactiva de resultados
- **CSV files**: Para análisis en Excel/hojas de cálculo
- **JSON files**: Para procesamiento programático
- **MD files**: Para incluir directamente en documentación

**Ejemplo de comando con salida específica**:

```bash
cd Benchmarks
dotnet run -c Release --exporters json html markdown csv
```

#### Mutation Testing (Stryker.NET)

**Comando**: `dotnet stryker`

**Ubicación**:

```
tests/
└── StrykerOutput/
    └── {timestamp}/
        ├── reports/
        │   ├── mutation-report.html  # Reporte interactivo principal
        │   ├── mutation-report.json  # Datos estructurados
        │   └── mutation-report.xml   # Formato XML
        └── logs/
            └── stryker.log          # Log de ejecución
```

**Archivos clave**:

- **mutation-report.html**: Reporte visual detallado con mutantes sobrevivientes
- **mutation-report.json**: Datos para integración CI/CD
- **Scores**: High (>90%), Low (>70%), Break (<60%)

**Comando para ejecutar**:

```bash
cd tests
dotnet stryker
```

#### Snapshot Testing (Verify)

**Ubicación**:

```
tests/
└── Snapshots/
    ├── *.verified.txt       # Snapshots aprobados (baseline)
    └── *.received.txt       # Snapshots nuevos (temporal)
```

**Flujo de trabajo**:

1. **Primera ejecución**: Genera archivos `.received.txt`
2. **Revisión manual**: Verificar que el contenido es correcto
3. **Aprobación**: Copiar `.received.txt` → `.verified.txt`
4. **Siguientes ejecuciones**: Compara con `.verified.txt`

**Archivos a versionar en git**:

- ✅ `*.verified.txt` - **SÍ** commitear (son la baseline)
- ❌ `*.received.txt` - **NO** commitear (son temporales)

#### Integration Benchmarks

Los integration benchmarks se ejecutan con BenchmarkDotNet y siguen la misma estructura que los benchmarks normales (ver sección de Benchmarks de Rendimiento).

### Estructura Completa de Resultados

```
piloto-Net/
├── Benchmarks/
│   └── BenchmarkDotNet.Artifacts/
│       ├── results/
│       │   ├── PureFunctionBenchmarks-report.html
│       │   ├── IntegrationBenchmarks-report.html
│       │   ├── *.csv
│       │   ├── *.json
│       │   └── *.md
│       └── logs/
│           └── *.log
│
└── tests/
    ├── TestResults/
    │   ├── test-results.trx          # xUnit results (TRX)
    │   ├── test-results.html         # xUnit results (HTML)
    │   ├── test-results.json         # xUnit results (JSON)
    │   └── {guid}/
    │       └── coverage.cobertura.xml # Cobertura
    │
    ├── coverage-report/
    │   └── index.html                # Reporte HTML de cobertura
    │
    ├── StrykerOutput/
    │   └── {timestamp}/
    │       ├── reports/
    │       │   ├── mutation-report.html
    │       │   ├── mutation-report.json
    │       │   └── mutation-report.xml
    │       └── logs/
    │           └── stryker.log
    │
    └── Snapshots/
        ├── *.verified.txt            # Snapshots aprobados
        └── *.received.txt            # Snapshots nuevos (temporal)
```

### Flujo de Trabajo Recomendado para Documentación

**1. Ejecutar todos los tests**:

```bash
# Tests unitarios/integración con reportes
cd tests
dotnet test --logger "trx" --logger "html" --logger "json"

# Cobertura de código
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"TestResults/*/coverage.cobertura.xml" \
                -targetdir:"coverage-report" \
                -reporttypes:Html

# Benchmarks
cd ../Benchmarks
dotnet run -c Release --exporters json html markdown csv

# Mutation testing
cd ../tests
dotnet stryker
```

**2. Recolectar resultados para documentación**:

```bash
# Copiar resultados clave a carpeta de documentación
mkdir -p ../docs/test-results/{date}

cp TestResults/test-results.html ../docs/test-results/{date}/
cp coverage-report/index.html ../docs/test-results/{date}/coverage.html
cp ../Benchmarks/BenchmarkDotNet.Artifacts/results/*.html ../docs/test-results/{date}/
cp StrykerOutput/latest/reports/mutation-report.html ../docs/test-results/{date}/
```

**3. Agregar al README/documentación**:

Incluir enlaces a los reportes HTML en la documentación del proyecto.

### Archivos a Ignorar en Git

Añadir al `.gitignore`:

```gitignore
# Test results
tests/TestResults/
tests/coverage-report/
tests/StrykerOutput/

# Benchmark results
Benchmarks/BenchmarkDotNet.Artifacts/

# Snapshot test temporales
tests/Snapshots/*.received.txt

# Pero INCLUIR snapshots aprobados:
!tests/Snapshots/*.verified.txt
```

### Resumen por Tipo de Test

| Tipo de Test | Comando | Ubicación Resultados | Formato Principal | Versionar |
|--------------|---------|---------------------|-------------------|-----------|
| **Unit/Integration** | `dotnet test --logger trx` | `tests/TestResults/*.trx` | TRX, HTML, JSON | ❌ No |
| **Coverage** | `dotnet test --collect:"XPlat Code Coverage"` | `tests/TestResults/*/coverage.cobertura.xml` | Cobertura XML | ❌ No |
| **Coverage HTML** | `reportgenerator` | `tests/coverage-report/index.html` | HTML | ❌ No |
| **Benchmarks** | `dotnet run -c Release` | `Benchmarks/BenchmarkDotNet.Artifacts/results/` | HTML, CSV, JSON, MD | ❌ No |
| **Mutation** | `dotnet stryker` | `tests/StrykerOutput/{timestamp}/reports/` | HTML, JSON, XML | ❌ No |
| **Snapshots** | `dotnet test` (automático) | `tests/Snapshots/*.verified.txt` | TXT | ✅ **SÍ** |

### Comandos Rápidos

**Generar todos los reportes**:

```bash
#!/bin/bash
# Script: generate-all-reports.sh

cd tests

# 1. Tests con reportes
dotnet test --logger "trx" --logger "html" --collect:"XPlat Code Coverage"

# 2. Cobertura HTML
reportgenerator -reports:"TestResults/*/coverage.cobertura.xml" \
                -targetdir:"coverage-report" \
                -reporttypes:Html

# 3. Benchmarks
cd ../Benchmarks
dotnet run -c Release --exporters json html markdown

# 4. Mutation testing
cd ../tests
dotnet stryker

echo "✅ Todos los reportes generados!"
echo "📊 Tests: tests/TestResults/test-results.html"
echo "📈 Cobertura: tests/coverage-report/index.html"
echo "⚡ Benchmarks: Benchmarks/BenchmarkDotNet.Artifacts/results/"
echo "🧬 Mutation: tests/StrykerOutput/latest/reports/mutation-report.html"
```

---

## Mutation Testing con Stryker.NET

### Resumen

Mutation testing verifica la calidad de sus tests introduciendo pequeños cambios (mutaciones) en su código y verificando si sus tests detectan estos bugs.

**Objetivo**: Asegurar que los tests realmente detectan bugs, no solo pasan con código correcto.

### ¿Qué es Mutation Testing?

Mutation testing crea **mutantes** (versiones modificadas de su código) y ejecuta sus tests contra ellos:

- **Killed mutant** ✅: Los tests detectaron el bug (¡bueno!)
- **Survived mutant** ❌: Los tests no detectaron el bug (¡brecha en tests!)
- **No coverage** ⚠️: No hay tests ejecutados para este código
- **Timeout** ⏱️: El mutante causó un bucle infinito
- **Compile error** 🔧: El mutante no pudo compilar (omitir)

### Puntuación de Mutación

```
Mutation Score = (Mutantes Eliminados / Total de Mutantes Válidos) × 100%
```

**Umbrales**:

- **90%+**: Excelente calidad de tests
- **70-89%**: Buena calidad de tests
- **60-69%**: Aceptable (umbral de advertencia)
- **<60%**: Calidad de tests pobre (build falla)

### Configuración

Ver `stryker-config.json` para configuración.

**Ajustes clave**:

- **Mutar solo funciones puras**: `Domain/Logic/**` y `Domain/Validation/**`
- **Excluir infraestructura**: Sin mutación de repositorios, decoradores, endpoints
- **Umbrales**: High 90%, Low 70%, Break 60%
- **Reporters**: HTML, JSON, Progress, ClearText

### Ejecutar Mutation Tests

**Ejecución completa de mutation testing**:

```bash
cd tests
dotnet stryker
```

Esto:

1. Construye el proyecto
2. Descubre todos los tests
3. Crea mutantes en código de funciones puras
4. Ejecuta tests contra cada mutante
5. Genera reporte HTML

**Tiempo**: ~5-15 minutos (depende del número de mutaciones y tests)

**Ejecución rápida (baseline)**:

```bash
dotnet stryker --baseline
```

Usa resultados cacheados de ejecución previa para probar solo código cambiado.

**Archivo específico**:

```bash
dotnet stryker --mutate "**/AllocationLogic.cs"
```

**Con análisis de cobertura**:

```bash
dotnet stryker --with-coverage
```

Muestra qué tests cubren qué mutantes.

### Entender el Reporte

Después de ejecutar, abrir: `tests/StrykerOutput/[timestamp]/reports/mutation-report.html`

#### Tipos de Mutación

**Operadores aritméticos**:

```csharp
// Original
int sum = a + b;

// Mutante
int sum = a - b;  // ¿Los tests detectaron esto?
```

**Operadores de comparación**:

```csharp
// Original
if (count > 0)

// Mutante
if (count >= 0)  // ¿Los tests detectaron esto?
```

**Literales booleanos**:

```csharp
// Original
return true;

// Mutante
return false;  // ¿Los tests detectaron esto?
```

**Límites condicionales**:

```csharp
// Original
for (int i = 0; i < 7; i++)

// Mutante
for (int i = 0; i <= 7; i++)  // ¿Los tests detectaron esto?
```

**Mutaciones de valores de retorno**:

```csharp
// Original
return result;

// Mutante
return null;  // ¿Los tests detectaron esto?
```

### Ejemplo: Cobertura de Test Buena vs Mala

**Test Malo (Sobreviven Mutaciones)**:

```csharp
[Fact]
public void CalculateWeekDays_ReturnsSeq()
{
    var result = AllocationLogic.CalculateWeekDays(new DateOnly(2026, 1, 15));
    Assert.NotNull(result);  // ¡Demasiado débil!
}
```

**Mutantes sobrevivientes**:

- Cambió 7 a 6 → El test aún pasa
- Cambió AddDays(1) a AddDays(2) → El test aún pasa

**Test Bueno (Elimina Mutaciones)**:

```csharp
[Fact]
public void CalculateWeekDays_Returns7ConsecutiveDays()
{
    var startDay = new DateOnly(2026, 1, 15);
    var result = AllocationLogic.CalculateWeekDays(startDay);

    Assert.Equal(7, result.Count);  // Elimina mutaciones de conteo
    Assert.Equal(startDay, result[0]);  // Elimina mutaciones de offset
    Assert.Equal(startDay.AddDays(6), result[6]);  // Elimina mutaciones de incremento

    // Verificar consecutividad
    for (int i = 0; i < result.Count - 1; i++)
    {
        Assert.Equal(result[i].AddDays(1), result[i + 1]);  // Elimina mutaciones de lógica
    }
}
```

**Mutantes eliminados**:

- ✅ Cambió 7 a 6 → Assert.Equal(7, ...) falla
- ✅ Cambió AddDays(1) a AddDays(2) → Verificación de consecutividad falla
- ✅ Cambió i a 0 → Assert.Equal(startDay, result[0]) falla

### Mejorar Calidad de Tests Basándose en Resultados de Stryker

**1. Revisar Mutantes Sobrevivientes**:

Abrir reporte HTML → Click en archivo → Ver mutantes sobrevivientes resaltados en rojo.

**2. Añadir Aserciones**:

Para cada mutante sobreviviente, preguntar:

- "¿Mis tests actuales detectarían este bug?"
- Si NO → Añadir aserción

**3. Tests Basados en Propiedades Ayudan**:

Los tests de propiedades FsCheck a menudo eliminan más mutantes porque prueban invariantes:

```csharp
[Property]
public Property CalculateWeekDays_Always7Days()
{
    return Prop.ForAll(ValidDateOnly(), startDay =>
    {
        var result = AllocationLogic.CalculateWeekDays(startDay);
        return result.Count == 7;  // Elimina todos los mutantes relacionados con conteo
    });
}
```

### Integración CI/CD

**Ejemplo de GitHub Actions**:

```yaml
- name: Run Mutation Tests
  run: |
    cd piloto-Net/tests
    dotnet stryker --reporter json --reporter html --reporter dashboard

- name: Upload Mutation Report
  uses: actions/upload-artifact@v3
  with:
    name: mutation-report
    path: piloto-Net/tests/StrykerOutput/**/reports/
```

**Fallar Build en Puntuación Baja**:

```yaml
- name: Check Mutation Score
  run: |
    cd piloto-Net/tests
    dotnet stryker --break-at 60
```

Build falla si mutation score < 60%.

### Resultados Esperados para Funciones Puras

Dada nuestra cobertura del 100% en tests unitarios y 36 tests basados en propiedades, esperamos:

**AllocationLogic.cs**:

- Mutation score: **90%+** (excelente)
- Mayoría de mutantes eliminados por tests unitarios + de propiedades
- Posibles sobrevivientes: Casos extremos en condiciones de límite

**RequestValidation.cs**:

- Mutation score: **85%+** (muy bueno)
- Mayoría de mutantes eliminados por tests de validación
- Posibles sobrevivientes: Mutaciones complejas de regex

### Resolución de Problemas

**"No se crearon mutantes"**:

Verificar patrones `mutate` en `stryker-config.json`. Asegurar que las rutas coincidan con la estructura del proyecto.

**Timeouts**:

Aumentar `timeout-ms` en config o usar flag `--timeout 20000`.

**Out of memory**:

Reducir `max-concurrent-test-runners` o `concurrency` en config.

**Rendimiento lento**:

Usar `--baseline` después de la primera ejecución para probar solo código cambiado.

### Referencias

- [Documentación Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction/)
- [Mejores Prácticas de Mutation Testing](https://stryker-mutator.io/docs/General/best-practices/)
- [Entendiendo Mutation Testing](https://en.wikipedia.org/wiki/Mutation_testing)

### Resumen

Mutation testing es la **verificación final** de que sus tests son efectivos:

1. ✅ **Tests unitarios**: Verifican corrección
2. ✅ **Tests de propiedades**: Verifican invariantes
3. ✅ **Tests de contrato**: Verifican cumplimiento de interfaz
4. ✅ **Tests de mutación**: Verifican efectividad de tests

**Objetivo**: 90%+ mutation score en funciones puras (AllocationLogic + RequestValidation).

---

## Snapshot Testing con Verify

### Resumen

Snapshot testing verifica que sus respuestas de API no cambien inesperadamente su estructura, formato o contenido. Es como tomar una "fotografía" de sus respuestas y comparar respuestas futuras contra la fotografía aprobada.

**Objetivo**: Detectar cambios breaking no intencionados en contratos de API.

### ¿Qué es Snapshot Testing?

Los tests de snapshot:

1. **Primera ejecución**: Genera un archivo `.verified.txt` con la respuesta actual
2. **Ejecuciones subsiguientes**: Compara la respuesta actual contra el archivo verificado
3. **Si es diferente**: El test falla y muestra un diff
4. **Revisar diff**: Decidir si el cambio es intencional o un bug
5. **Si es intencional**: Aprobar el nuevo snapshot

### Cómo Funciona

**Primera Ejecución del Test**:

```bash
cd tests
dotnet test --filter "ResponseSnapshotTests"
```

**Resultado**: Los tests fallan porque no existen archivos verificados aún.

**Archivos generados**:

```
tests/Snapshots/
├── ResponseSnapshotTests.DayAllocation_SuccessResponse_MatchesSnapshot.received.txt
├── ResponseSnapshotTests.DayAllocation_ValidationError_MatchesSnapshot.received.txt
└── ...
```

**Revisar y Aprobar Snapshots**:

1. **Revisar cada archivo `.received.txt`** - Asegurar que la estructura de respuesta es correcta
2. **Aprobar snapshots** - Renombrar `.received.txt` a `.verified.txt` o usar herramienta DiffEngine
3. **Commitear archivos `.verified.txt`** a control de versiones

**Aprobación Manual**:

```bash
# Windows PowerShell
Get-ChildItem -Recurse -Filter "*.received.txt" | ForEach-Object {
    $verified = $_.FullName -replace "\.received\.txt$", ".verified.txt"
    Move-Item $_.FullName $verified -Force
}

# Linux/Mac
find tests/Snapshots -name "*.received.txt" -exec bash -c 'mv "$0" "${0/.received.txt/.verified.txt}"' {} \;
```

**Aprobación Automática con DiffEngine**:

DiffEngine abre automáticamente una herramienta diff cuando los snapshots no coinciden:

- **Windows**: Usa KDiff3, WinMerge, u otras herramientas diff instaladas
- **Mac**: Usa Kaleidoscope, Beyond Compare, u otras herramientas diff
- **Linux**: Usa Meld, KDiff3, u otras herramientas diff

Puede aceptar cambios directamente en la herramienta diff.

### Ejemplo de Archivo Snapshot

**Archivo**: `ResponseSnapshotTests.DayAllocation_SuccessResponse_MatchesSnapshot.verified.txt`

```txt
{
  Case: Right,
  IsRight: true,
  IsLeft: false,
  _right: {
    Success: true,
    Status: SUCCESS,
    SlotId: 12345
  }
}
```

### Cuando el Test Falla

Si alguien cambia la estructura de respuesta:

```csharp
// Antes
public record AllocationResult(bool Success, string Status, int SlotId);

// Después (¡CAMBIO BREAKING!)
public record AllocationResult(bool Success, string StatusCode, long SlotId);
```

**Salida del test**:

```
Test Failed: DayAllocation_SuccessResponse_MatchesSnapshot
Expected: Status: SUCCESS
Actual:   StatusCode: SUCCESS
```

DiffEngine mostrará diff visual resaltando los cambios.

### Configuración de Verify

**Setup Global (Opcional)**:

Crear `tests/ModuleInitializer.cs`:

```csharp
using System.Runtime.CompilerServices;

public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Initialize()
    {
        // Personalizar salida de snapshot
        VerifierSettings.DontScrubDateTimes();  // Mantener fechas reales en snapshots
        VerifierSettings.DontScrubGuids();       // Mantener GUIDs reales en snapshots

        // Añadir scrubbers personalizados
        VerifierSettings.AddScrubber(s => s.Replace(
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            "{PERIOD_ID}"));
    }
}
```

**Personalización por Test**:

```csharp
[Fact]
public async Task CustomSnapshot()
{
    var result = await _service.AllocateDayAsync(request);

    await Verifier.Verify(result)
        .ScrubMember("CreatedAt")  // Remover timestamp del snapshot
        .ScrubMember("UpdatedAt")
        .UseDirectory("CustomSnapshots");  // Directorio de snapshot personalizado
}
```

### Mejores Prácticas

**1. Limpiar Valores No Determinísticos**:

```csharp
await Verifier.Verify(result)
    .ScrubMember("CreatedAt")      // Timestamps cambian en cada ejecución
    .ScrubMember("RequestId")      // IDs aleatorios cambian en cada ejecución
    .ScrubMember("TraceId");       // Trace IDs cambian en cada ejecución
```

**2. Nombrar Tests Descriptivamente**:

```csharp
// Bueno ✅
DayAllocation_SuccessResponse_MatchesSnapshot
DayAllocation_ValidationError_MatchesSnapshot
DayAllocation_NoSlotsAvailable_MatchesSnapshot

// Malo ❌
Test1
TestDayAllocation
```

Nombres descriptivos dejan claro qué escenario representa cada snapshot.

**3. Un Escenario Por Test**:

```csharp
// Bueno ✅
[Fact]
public async Task DayAllocation_SuccessResponse_MatchesSnapshot() { ... }

[Fact]
public async Task DayAllocation_ValidationError_MatchesSnapshot() { ... }

// Malo ❌
[Fact]
public async Task AllDayAllocationScenarios_MatchesSnapshot()
{
    await Verifier.Verify(new[] { scenario1, scenario2, scenario3 });
}
```

Un escenario por test facilita identificar qué escenario falló.

**4. Revisar Diffs Cuidadosamente**:

Cuando un test de snapshot falla:

1. **Leer el diff** - ¿Qué cambió?
2. **¿Es intencional?**
   - SÍ → Aprobar el nuevo snapshot
   - NO → Arreglar el bug que causa el cambio
3. **Actualizar documentación de API** si la estructura cambió

**5. Commitear Archivos Verificados**:

Siempre commitear archivos `.verified.txt` a control de versiones:

```gitignore
# .gitignore
*.received.*    # No commitear archivos received
!*.verified.*   # SÍ commitear archivos verified
```

### Integración CI/CD

**GitHub Actions**:

```yaml
- name: Run Snapshot Tests
  run: dotnet test --filter "ResponseSnapshotTests"

- name: Check for Unapproved Snapshots
  run: |
    if git ls-files --others --exclude-standard | grep -q "\.received\.txt$"; then
      echo "ERROR: Unapproved snapshots found"
      git ls-files --others --exclude-standard | grep "\.received\.txt$"
      exit 1
    fi
```

**Prevenir Aprobaciones Accidentales**:

En CI, los tests de snapshot deben **siempre fallar** si los snapshots no coinciden. Nunca auto-aprobar en CI.

### Cuándo Usar Snapshot Testing

**Casos de Uso Buenos ✅**:

- **Estructuras de respuesta de API** - Asegurar compatibilidad hacia atrás
- **Serialización JSON/XML** - Detectar cambios de formato
- **Mensajes de error** - Asegurar que los formatos de error no cambian
- **Objetos complejos** - Cuando las aserciones manuales son tediosas

**Casos de Uso Malos ❌**:

- **Datos que cambian frecuentemente** - Ej., timestamps dinámicos sin limpieza
- **Salida no determinística** - Ej., IDs aleatorios sin limpieza
- **Archivos binarios grandes** - Snapshots funcionan mejor con texto

### Ejemplo: Detectar Cambios Breaking

**Escenario**:

Un desarrollador cambia `AllocationResult`:

```csharp
// Antes
public record AllocationResult(
    bool Success,
    string Status,
    int SlotId);

// Después (¡CAMBIO BREAKING!)
public record AllocationResult(
    bool IsSuccessful,  // Cambió nombre de propiedad
    string Status,
    int SlotId);
```

**El Test Falla**:

```
Test Failed: DayAllocation_SuccessResponse_MatchesSnapshot

Diff:
- Success: true
+ IsSuccessful: true
```

**Revisión**:

- ❌ **Cambio breaking**: Clientes externos dependen de la propiedad `Success`
- **Acción**: Revertir el cambio o proveer guía de migración para clientes

### Comparación con Otros Tests

| Tipo | Propósito | Ejemplo |
|------|-----------|---------|
| **Unit Test** | Verificar comportamiento | `Assert.Equal(true, result.Success)` |
| **Snapshot Test** | Detectar cambios no intencionados | `await Verifier.Verify(result)` |
| **Integration Test** | Verificar flujo de extremo a extremo | Test con base de datos real |
| **Contract Test** | Verificar contratos de interfaz | Asegurar que todas las implementaciones funcionan |

### Resolución de Problemas

**"No existe archivo verificado"**:

**Solución**: Ejecutar tests una vez para generar `.received.txt`, revisar y aprobar.

**DiffEngine no abre automáticamente**:

**Solución**: Instalar una herramienta diff:

- Windows: WinMerge, KDiff3
- Mac: Kaleidoscope, Beyond Compare
- Linux: Meld, KDiff3

**Los snapshots fallan en CI pero pasan localmente**:

**Causa**: Diferencias de final de línea (CRLF vs LF)

**Solución**: Configurar git:

```bash
git config core.autocrlf true
```

**Demasiados cambios de snapshot**:

**Causa**: Valores no determinísticos (timestamps, IDs)

**Solución**: Usar scrubbers:

```csharp
await Verifier.Verify(result)
    .ScrubMember("CreatedAt")
    .ScrubMember("RequestId");
```

### Referencias

- [Documentación Verify](https://github.com/VerifyTests/Verify)
- [Mejores Prácticas de Snapshot Testing](https://github.com/VerifyTests/Verify/blob/main/docs/naming.md)
- [DiffEngine](https://github.com/VerifyTests/DiffEngine)

### Resumen

Snapshot testing es una **red de seguridad** para contratos de API:

1. ✅ Detecta cambios breaking no intencionados
2. ✅ Asegura compatibilidad hacia atrás
3. ✅ Documenta estructuras de respuesta esperadas
4. ✅ Reduce escritura de aserciones manuales

**Objetivo**: Detectar cambios breaking antes de que lleguen a producción.

---

## Escenarios de Test

### Test de Concurrencia

Probar que múltiples solicitudes concurrentes no causen condiciones de carrera.

```bash
# Ejecutar 10 solicitudes concurrentes para el mismo día
for i in {1..10}; do
  curl -X POST http://localhost:3000/requests/day \
    -H "Content-Type: application/json" \
    -d "{
      \"periodIdHex\": \"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\",
      \"deptIdHex\": \"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb\",
      \"employeeIdHex\": \"employee$(uuidgen)\",
      \"day\": \"2025-12-25\"
    }" &
done
wait
```

**Esperado:** Solo 3 solicitudes deberían tener éxito (3 slots por día)

### Test de Idempotencia

Probar que reintentar la misma solicitud retorna el mismo resultado.

```bash
# Primera solicitud
curl -X POST http://localhost:3000/requests/day \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: unique-key-12345" \
  -d '{
    "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    "employeeIdHex": "cccccccccccccccccccccccccccccccc",
    "day": "2025-12-25"
  }'

# Reintentar misma solicitud (debería retornar mismo resultado)
curl -X POST http://localhost:3000/requests/day \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: unique-key-12345" \
  -d '{
    "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    "employeeIdHex": "cccccccccccccccccccccccccccccccc",
    "day": "2025-12-25"
  }'
```

**Esperado:** Ambas solicitudes retornan el mismo slotId

---

## Métricas de Rendimiento

Métricas clave para monitorear durante tests de carga:

- **Tasa de solicitudes:** Solicitudes por segundo
- **Tiempo de respuesta:** Latencias P50, P95, P99
- **Tasa de errores:** Porcentaje de solicitudes fallidas
- **Throughput:** Asignaciones exitosas por segundo
- **Conexiones de base de datos:** Conteo de conexiones activas

---

## Limpieza

```bash
# Detener bases de datos de test
docker-compose -f docker-compose.test.yml down

# Remover datos de test
docker volume prune -f

# Limpiar artefactos de test
rm -rf coverage/
rm -rf test-results/
```

---

Para más información, ver:

- [Guía de Deployment](../guides/DEPLOYMENT.md)
- [Visión General de Arquitectura](../architecture/OVERVIEW.md)
