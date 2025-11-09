# ADR-021: xUnit como Framework de Testing para piloto-Net

**Estado:** Aceptado

**Fecha:** 2025-01-15

**Decisores:** Equipo de arquitectura

**Historia Técnica:** Selección de framework de testing para implementación .NET

---

## Contexto

piloto-Net requiere un framework de testing para:

- **Tests unitarios**: Lógica de servicio, validación, reglas de negocio
- **Tests de integración**: Consultas de base de datos, handlers de endpoint, handlers CQRS
- **Tests basados en propiedades**: Usando FsCheck para verificación de invariantes
- **Tests de rendimiento**: Benchmarking con integración BenchmarkDotNet

Requisitos:

- Framework moderno, activamente mantenido
- Buen soporte async/await (todas las operaciones de base de datos son async)
- Ejecución paralela de tests (builds CI más rápidas)
- Extensible para aserciones personalizadas y patrones de test
- Fuerte soporte IDE (Visual Studio, Rider, VS Code)
- Se integra con dotnet test CLI y pipelines CI

Cobertura de tests actual:

- 30 tests total: 8 integración, 12 admin, 9 servicio, 1 fairness
- Objetivo: 100% tests pasando con buena cobertura de lógica de negocio

---

## Decisión

Usar **xUnit.net 2.6+** como framework de testing para piloto-Net:

- **Paquete Core:** `xunit` (2.6.0+)
- **Runner:** `xunit.runner.visualstudio` para integración IDE
- **Aserciones:** Clase `Assert` incorporada (sin dependencia FluentAssertions inicialmente)
- **Organización de Tests:**
  - `[Fact]` para tests de caso único
  - `[Theory]` con `[InlineData]` para tests parametrizados
  - `IAsyncLifetime` para setup/teardown con async
- **Ejecución Paralela:** Habilitada por defecto (configurable via `xunit.runner.json`)
- **Cobertura de Código:** Coverlet + ReportGenerator

```csharp
// Ejemplo: Test de integración para asignación de día
public class RequestDayTests : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public RequestDayTests()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task AllocateDay_WhenSlotAvailable_ReturnsSuccess()
    {
        // Arrange
        var request = new
        {
            deptIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            day = "2026-12-25",
            empIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/requests/day", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AllocationResult>();
        Assert.NotNull(result);
        Assert.Equal(1, result.Slot);
    }

    [Theory]
    [InlineData("2026-01-01")]
    [InlineData("2026-12-25")]
    [InlineData("2026-07-04")]
    public async Task AllocateDay_WithDifferentDates_ReturnsSuccess(string day)
    {
        var request = new { deptIdHex = "aaa...", day, empIdHex = "bbb..." };
        var response = await _client.PostAsJsonAsync("/requests/day", request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _factory.DisposeAsync();
}
```

---

## Consecuencias

### Consecuencias Positivas

- **Diseño Moderno**: Construido para async/await, sin problemas sync-over-async
- **Ejecución Paralela**: Tests se ejecutan en paralelo por defecto (20-30% builds CI más rápidos)
- **Extensible**: Aserciones personalizadas, colecciones de tests, fixtures fáciles de añadir
- **Patrón Theory**: `[Theory]` con `[InlineData]` reduce duplicación de tests
- **Sin Contaminación de Tests**: Instancia de clase fresca por método de test (sin bugs de estado compartido)
- **Herramientas Fuertes**: Excelente soporte en Visual Studio, Rider, VS Code, dotnet CLI

### Consecuencias Negativas

- **Curva de Aprendizaje**: Desarrolladores de NUnit/MSTest necesitan aprender idiomas xUnit
- **Sin Atributos SetUp/TearDown**: Debe usar patrón constructor/IDisposable (más verboso para casos simples)
- **Biblioteca de Aserciones Básica**: `Assert` incorporado menos fluido que FluentAssertions (pero suficiente)
- **Complejidad de Colección de Tests**: Ejecución paralela requiere entender colecciones de tests para fixtures compartidas

### Consecuencias Neutrales

- **FluentAssertions Opcional**: Puede añadirse después si el equipo prefiere sintaxis fluida
- **BenchmarkDotNet Separado**: Benchmarks de rendimiento usan harness separado (no xUnit)
- **Integración FsCheck**: Testing basado en propiedades via paquete `FsCheck.Xunit`

---

## Alternativas Consideradas

### Alternativa 1: NUnit

**Ventajas:**

- Familiar para desarrolladores de proyectos .NET antiguos
- Biblioteca de aserciones rica incorporada
- Atributos `[SetUp]`/`[TearDown]` más simples que patrón constructor xUnit
- Más rico en características (casos de test parametrizados, fuentes de casos de test)

**Desventajas:**

- Más pesado que xUnit (más características = más complejidad)
- Ejecución paralela no habilitada por defecto
- Instancias de clase compartidas entre tests (puede causar contaminación de tests)
- Diseño menos moderno (precede async/await)

**Por qué se rechazó:** El diseño moderno de xUnit y ejecución paralela por defecto se alinean mejor con código .NET async-first. Instancia fresca por test reduce tests flaky por estado compartido. Las características extra de NUnit no son necesarias para este proyecto.

### Alternativa 2: MSTest

**Ventajas:**

- Incorporado en Visual Studio (sin paquete extra necesario)
- Soporte oficial de Microsoft
- Buena documentación
- Familiar para desarrolladores .NET

**Desventajas:**

- El más lento de los tres frameworks
- Menos extensible que xUnit/NUnit
- Sin ejecución paralela incorporada
- Diseño de API anticuado (atributos como `[TestMethod]` verbosos)
- Ecosistema más pequeño que xUnit

**Por qué se rechazó:** MSTest es la elección más conservadora pero no ofrece ventajas sobre xUnit. El rendimiento, extensibilidad y diseño moderno de xUnit lo hacen superior para proyectos nuevos.

### Alternativa 3: SpecFlow (BDD)

**Ventajas:**

- Desarrollo dirigido por comportamiento (sintaxis Gherkin)
- Escenarios de test legibles para negocio
- Cierra brecha de comunicación con stakeholders no técnicos

**Desventajas:**

- Excesivo para testing técnico (sin stakeholders de negocio revisando tests)
- Añade capa de abstracción (Given/When/Then mapea a código)
- Ejecución de tests más lenta
- Setup y mantenimiento más complejos

**Por qué se rechazó:** Los frameworks BDD son valiosos cuando los tests sirven como documentación viva para stakeholders de negocio. Este proyecto es comparación técnica de arquitecturas, no de cara a stakeholders. La simplicidad de xUnit es más apropiada.

---

## Notas de Implementación

### Estructura de Proyecto

```
piloto-Net/
├── src/
│   └── Api/
│       └── VacationApi.csproj
└── tests/
    ├── Integration/
    │   ├── RequestDayTests.cs
    │   ├── RequestWeekTests.cs
    │   └── HealthCheckTests.cs
    ├── Admin/
    │   ├── DayAllocationsTests.cs
    │   ├── DuplicatesTests.cs
    │   └── AuditTrailTests.cs
    ├── Services/
    │   ├── VacationServiceTests.cs
    │   └── IdempotencyTests.cs
    └── VacationApi.Tests.csproj
```

### Configuración de Proyecto de Test

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="xunit" Version="2.6.0" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.5" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.0" />
    <PackageReference Include="coverlet.collector" Version="6.0.0" />
    <PackageReference Include="FsCheck.Xunit" Version="2.16.6" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\src\Api\VacationApi.csproj" />
  </ItemGroup>
</Project>
```

### Ejecutar Tests

```bash
# Ejecutar todos los tests
dotnet test

# Ejecutar con cobertura de código
dotnet test --collect:"XPlat Code Coverage"

# Ejecutar clase de test específica
dotnet test --filter "FullyQualifiedName~RequestDayTests"

# Ejecutar tests en paralelo (por defecto)
dotnet test --parallel

# Generar reporte de cobertura
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coverage-report"
```

### Integración CI (GitHub Actions)

```yaml
- name: Run tests
  run: dotnet test --configuration Release --logger "trx" --results-directory ./test-results

- name: Publish test results
  uses: dorny/test-reporter@v1
  if: always()
  with:
    name: .NET Tests
    path: ./test-results/*.trx
    reporter: dotnet-trx
```

---

## Decisiones Relacionadas

- [ADR-022](022-dotnet10-csharp13-platform.md) - Elección de plataforma .NET 10
- [ADR-012](012-jest-testing-framework.md) - Contrasta con Jest para pilotos Node.js
- [ADR-017](017-fscheck-property-based-testing.md) - Integración FsCheck con xUnit
- [ADR-018](018-stryker-mutation-testing.md) - Testing de mutación con Stryker.NET

---

## Referencias

- [xUnit.net Documentation](https://xunit.net/)
- [xUnit vs NUnit vs MSTest Comparison](https://xunit.net/docs/comparisons)
- [Async Testing with xUnit](https://xunit.net/docs/async-testing)
- [Microsoft.AspNetCore.Mvc.Testing](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests)
- [Coverlet Code Coverage](https://github.com/coverlet-coverage/coverlet)
- [FsCheck.Xunit](https://fscheck.github.io/FsCheck/QuickStart.html)
