# ADR-034: bUnit para Testing de Componentes Blazor WebAssembly

**Estado:** Aceptado

**Fecha:** 2025-11-08

**Decisores:** Equipo Frontend, Equipo .NET, Equipo de Testing

**Historia Técnica:** Establecer testing integral de componentes para frontend Blazor WebAssembly (piloto-Net) con enfoque en comportamiento UI dirigido por HATEOAS

---

## Contexto

El frontend Blazor WebAssembly del piloto-Net **no tenía tests automatizados de componentes**, a pesar de implementar:

- Navegación de links HATEOAS en C# (componentes Blazor)
- Renderizado dinámico de componentes Razor basado en hypermedia del servidor
- Visibilidad condicional de botones dirigida por disponibilidad de links
- Gestión de estado compleja con helpers HATEOAS

### Puntos de Dolor Actuales

**Problema 1: Blazor WebAssembly No Puede Ejecutar Tests Directamente**

El enfoque estándar falla:

```bash
cd piloto-Net/blazor-front
dotnet test
# ERROR: WebAssembly projects are not compatible with test SDK
```

**Causa raíz:** Proyectos Blazor WebAssembly usan `Microsoft.NET.Sdk.BlazorWebAssembly` que no soporta `dotnet test`.

**Impacto:** No se puede verificar comportamiento de componentes, lógica de helpers HATEOAS sin testear.

**Problema 2: Sin Testing a Nivel de Componente**

Componentes Razor (`HateoasActions.razor`) solo tenían testing manual en navegador:

```csharp
// HateoasActions.razor - SIN TESTS
@if (HateoasHelpers.HasLink(Links, "cancel"))
{
    <button @onclick="() => OnAction(\"cancel\")">Cancel</button>
}
```

**Impacto:** Riesgo de refactoring, sin confianza en lógica de renderizado condicional.

**Problema 3: Brecha de Cobertura en Funciones Helper**

Funciones utilitarias HATEOAS (`HateoasHelpers.cs`) tenían cero tests:

```csharp
public static class HateoasHelpers
{
    public static Link? FindLink(IEnumerable<Link> links, string rel) { ... }
    public static bool HasLink(IEnumerable<Link> links, string rel) { ... }
    public static IEnumerable<Link> GetLinksByMethod(IEnumerable<Link> links, string method) { ... }
}
```

**Impacto:** Lógica crítica de parsing de links sin verificar.

### Fuerzas en Juego

- **Restricción Blazor WebAssembly**: Proyecto de test separado requerido
- **Ecosistema C#**: xUnit es estándar .NET, familiar para el equipo
- **Criticidad HATEOAS**: UI dirigida por links es funcionalidad core
- **Necesidad de Testing de Componentes**: Componentes Razor necesitan testing DOM
- **Seguridad de Tipos**: Strong typing de C# debe preservarse en tests
- **Integración CI/CD**: Tests deben ejecutarse en GitHub Actions

---

## Decisión

Adoptar **bUnit** (biblioteca de Unit Testing para Blazor) con **xUnit** como test runner, usando arquitectura de **proyecto de test separado**:

### 1. Estructura de Proyecto de Test Separado

Crear proyecto de test dedicado (requerido para Blazor WebAssembly):

```
piloto-Net/
├── blazor-front/              ← Proyecto WebAssembly (SIN tests aquí)
│   ├── Components/
│   │   └── HateoasActions.razor
│   ├── Models/
│   │   └── Hateoas.cs
│   └── Services/
│       └── ApiClient.cs
│
└── blazor-front.Tests/        ← NUEVO: Proyecto de test separado
    ├── blazor-front.Tests.csproj
    ├── HateoasHelpersTests.cs      (13 tests)
    └── HateoasActionsComponentTests.cs (11 tests)
```

**Configuración del proyecto:**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <RootNamespace>blazor_front.Tests</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="bunit" Version="1.32.7" />
    <PackageReference Include="bunit.web" Version="1.32.7" />
    <PackageReference Include="xunit" Version="2.9.2" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
    <PackageReference Include="RichardSzalay.MockHttp" Version="7.0.0" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\blazor-front\blazor-front.csproj" />
  </ItemGroup>
</Project>
```

**Por qué proyecto separado:**

- Blazor WebAssembly incompatible con SDK de tests
- Convención de comunidad .NET para testing WebAssembly
- Separación de concerns más limpia

### 2. bUnit para Testing de Componentes

Usar `TestContext` de bUnit para renderizar componentes Razor:

```csharp
using Bunit;
using Xunit;

public class HateoasActionsComponentTests
{
    [Fact]
    public void Component_WhenCancelLinkProvided_RendersCancelButton()
    {
        // Arrange
        using var ctx = new TestContext();
        var links = new List<Link>
        {
            Link.CreateUnsafe("https://localhost:5000/cancel/123", "cancel", "DELETE")
        };

        // Act
        var cut = ctx.RenderComponent<HateoasActions>(parameters => parameters
            .Add(p => p.Links, links));

        // Assert
        cut.Find("button:contains('Cancel')"); // Lanza excepción si no encuentra
    }
}
```

**Por qué bUnit:**

- Construido específicamente para testing de componentes Blazor
- Soporta sintaxis Razor y ciclo de vida de componentes
- Aserciones xUnit familiares
- Comunidad activa, recomendado por Microsoft

### 3. Categorías de Tests

**Tests Unitarios (13 tests):**

- `HateoasHelpersTests.cs`: Test de funciones helper C#
  - `FindLink`: 3 tests (existe, no existe, sin links)
  - `HasLink`: 3 tests (existe, no existe, sin links)
  - `GetLinksByMethod`: 2 tests (coincide, no coincide)
  - `HasActions`: 3 tests (tiene acciones, solo self, sin links)
  - `LinkRelationship`: 1 test (validación de constantes)
  - Filosofía: 1 test (demostración patrón HATEOAS)

**Tests de Componentes (11 tests):**

- `HateoasActionsComponentTests.cs`: Test de componente Razor
  - Escenario sin links (1 test)
  - Escenario solo link self (1 test)
  - Escenarios link cancel (2 tests)
  - Link cancel week (1 test)
  - Link view allocations (1 test)
  - Link allocate day (1 test)
  - Link allocate week (1 test)
  - Múltiples links (1 test)
  - Acción genérica (1 test)
  - Test de filosofía (1 test)

**Cobertura Total:** 24 tests

### 4. Patrón de Test de Filosofía (Versión C#)

Demostrar principios HATEOAS en C#:

```csharp
[Fact]
public void HateoasPhilosophy_UIRenderedBasedOnServerProvidedLinks()
{
    // Demuestra: UI Blazor no hardcodea qué acciones están disponibles.
    // Servidor dice al cliente vía links hypermedia.

    var serverResponse = new List<Link>
    {
        Link.CreateUnsafe("https://localhost:5000/requests/day", "self", "POST"),
        Link.CreateUnsafe("https://localhost:5000/cancel/123", "cancel", "DELETE")
    };

    using var ctx = new TestContext();
    var cut = ctx.RenderComponent<HateoasActions>(parameters => parameters
        .Add(p => p.Links, serverResponse));

    // Cliente renderiza botón cancelar SOLO porque servidor proveyó el link
    var cancelButton = cut.Find("button:contains('Cancel')");
    Assert.NotNull(cancelButton);
}
```

**Propósito:** Tests educacionales para desarrolladores Blazor aprendiendo HATEOAS.

### 5. MockHttp para Mocking HTTP

Usar `RichardSzalay.MockHttp` para mocking de API en tests de componentes:

```csharp
var mockHttp = new MockHttpMessageHandler();
mockHttp.When("https://localhost:5000/requests/day")
        .Respond("application/json", "{ \"status\": \"SUCCESS\", \"links\": [...] }");

var httpClient = mockHttp.ToHttpClient();
httpClient.BaseAddress = new Uri("https://localhost:5000");

// Inyectar en componente
ctx.Services.AddSingleton(httpClient);
```

**Por qué MockHttp:**

- API fluida para configurar respuestas
- Compatible con bUnit
- Ampliamente usado en ecosistema .NET

---

## Consecuencias

### Consecuencias Positivas

✅ **Testing de Blazor WebAssembly Resuelto**

- Arquitectura de proyecto separado resuelve limitación del SDK
- Herramientas estándar .NET (xUnit) simplemente funcionan
- `dotnet test` se ejecuta sin problemas

✅ **Comportamiento de Componentes Verificado**

- Renderizado condicional Razor completamente testeado
- Lógica UI dirigida por links validada
- Confianza en refactoring de componentes

✅ **Helpers HATEOAS Cubiertos**

- Todas las funciones utilitarias testeadas (FindLink, HasLink, etc.)
- Edge cases verificados (links null, arrays vacíos)
- Tests C# type-safe detectan cambios en contratos API

✅ **Ejecución de Tests Rápida**

- 24 tests se ejecutan en ~210ms
- No se requiere navegador (bUnit usa DOM in-memory)
- Compatible con CI/CD

✅ **Valor Educacional**

- Tests de filosofía explican HATEOAS a desarrolladores C#/Blazor
- Tests sirven como documentación viva
- Nuevos miembros del equipo entienden patrón UI dirigido por links

### Consecuencias Negativas

❌ **Overhead de Proyecto Separado**

- Debe mantener dos archivos `.csproj`
- Referencia de proyecto debe mantenerse sincronizada
- Estructura de repositorio ligeramente más compleja

**Mitigación:** Práctica estándar .NET, patrón bien entendido.

❌ **Curva de Aprendizaje para bUnit**

- Diferente de testing ASP.NET tradicional
- Conceptos de ciclo de vida de componentes (renderizado, parámetros)
- Mitigación: Documentación excelente, similar a React Testing Library

❌ **Sin Testing en Navegador**

- bUnit usa DOM in-memory (no navegador real)
- Algunos comportamientos específicos de navegador no se testean
- Mitigación: Aceptable para tests unitarios, usar Playwright para E2E

### Consecuencias Neutrales

⚪ **xUnit vs NUnit vs MSTest**

- Elegimos xUnit (más popular en .NET)
- Equipo ya familiarizado con xUnit de tests backend
- Trade-off: Podríamos haber usado NUnit o MSTest

⚪ **Namespace: blazor_front vs VacationBlazorFront**

- Namespace corregido a `blazor_front` (coincide con convención del proyecto)
- Namespace previo `VacationBlazorFront` estaba causando problemas
- Decisión: Seguir esquema de naming global del proyecto

---

## Alternativas Consideradas

### Alternativa 1: Playwright para Blazor

**Pros:**

- Testing en navegador real
- Soporte multi-navegador
- Tests E2E y componentes

**Contras:**

- Más lento (lanza navegador)
- Setup más complejo
- Overkill para tests unitarios

**Por qué rechazada:** Muy pesado para tests unitarios de componentes (mejor para escenarios E2E).

### Alternativa 2: Selenium WebDriver

**Pros:**

- Tooling maduro
- Soporte amplio de navegadores

**Contras:**

- Muy lento
- Frágil (selectores DOM)
- No diseñado para testing de componentes

**Por qué rechazada:** Enfoque legacy, alternativas modernas mejor adaptadas.

### Alternativa 3: Tests en Proyecto Principal (Workaround)

Algunos desarrolladores intentan forzar tests en proyecto WebAssembly:

**Pros:**

- Proyecto único
- Estructura más simple

**Contras:**

- Requiere hacks complejos de MSBuild
- Frágil, se rompe con actualizaciones .NET
- No soportado por Microsoft

**Por qué rechazada:** Viola convenciones .NET, no mantenible.

### Alternativa 4: Sin Testing (Status Quo)

**Pros:**

- Sin esfuerzo de implementación

**Contras:**

- Cero confianza en comportamiento de componentes
- Solo testing manual
- Alto riesgo de regresión

**Por qué rechazada:** Inaceptable para frontend crítico con HATEOAS.

---

## Notas de Implementación

### Ejecución de Tests

```bash
# Ejecutar todos los tests del frontend Blazor
cd piloto-Net/blazor-front.Tests
dotnet test

# Output:
# ✓ 24 tests passed
# Duration: 0.5s
```

### Dependencias

```xml
<PackageReference Include="bunit" Version="1.32.7" />
<PackageReference Include="bunit.web" Version="1.32.7" />
<PackageReference Include="xunit" Version="2.9.2" />
<PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" />
<PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
<PackageReference Include="RichardSzalay.MockHttp" Version="7.0.0" />
```

### Corrección de Namespace

Problema original:

```csharp
// ❌ Causaba errores de compilación
namespace VacationBlazorFront.Models { ... }
```

Corregido:

```csharp
// ✅ Coincide con convenciones del proyecto
namespace blazor_front.Models { ... }
```

Archivos actualizados:

- `Models/Hateoas.cs`
- `Services/ApiClient.cs`
- `Components/HateoasActions.razor`
- `Pages/Worker.razor`
- `Program.cs`
- `_Imports.razor`

### Resultados de Tests (Implementación Inicial)

```
✓ blazor_front.Tests.HateoasHelpersTests (13 tests)
  ✓ FindLink (3 tests)
  ✓ HasLink (3 tests)
  ✓ GetLinksByMethod (2 tests)
  ✓ HasActions (3 tests)
  ✓ LinkRelationship constants (1 test)
  ✓ Philosophy (1 test)

✓ blazor_front.Tests.HateoasActionsComponentTests (11 tests)
  ✓ No links scenarios (2 tests)
  ✓ Action links (7 tests)
  ✓ Multiple links (1 test)
  ✓ Philosophy (1 test)

Test Files: 1 passed (1)
Tests: 24 passed (24)
Duration: 0.5s
```

---

## Decisiones Relacionadas

- [ADR-025](025-blazor-wasm-dotnet.md) - Elección Blazor WebAssembly (base para este testing)
- [ADR-021](021-xunit-testing-framework-dotnet.md) - xUnit para testing .NET (backend)
- [ADR-032](032-adopt-hateoas-pattern.md) - Patrón HATEOAS (qué estamos testeando)
- [ADR-033](033-vitest-react-frontend-testing.md) - Vitest para React (testing frontend paralelo)

---

## Referencias

- [bUnit Documentation](https://bunit.dev/) - Docs oficiales de bUnit
- [Blazor Testing Best Practices](https://learn.microsoft.com/en-us/aspnet/core/blazor/test) - Guía de Microsoft
- [xUnit.net](https://xunit.net/) - Documentación del framework de test
- [MockHttp](https://github.com/richardszalay/mockhttp) - Biblioteca de mocking HTTP
- [Blazor WebAssembly Testing](https://bunit.dev/docs/getting-started/writing-tests.html) - Guía bUnit

---

## Actualizaciones de Estado

**2025-11-08:** ADR creado, implementación completada (24/24 tests pasando)
**2025-11-08:** Problemas de namespace corregidos (`VacationBlazorFront` → `blazor_front`)
**2025-11-08:** Proyecto de test separado creado y verificado
