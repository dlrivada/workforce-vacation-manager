# ADR-018: Adoptar Stryker.NET para Mutation Testing

**Estado:** Aceptado

**Fecha:** 2025-02-15

**Decisores:** Tech Lead, QA Lead

**Historia Técnica:** Necesidad de verificar que nuestros 258 tests realmente detectan bugs, no solo logran cobertura de código

---

## Contexto

Tener cobertura comprehensiva de tests (84.1%) no garantiza efectividad de tests:

**El Problema de Efectividad de Tests:**

- Alta cobertura de código puede crear falsa confianza
- Los tests pueden ejecutar código pero no verificar comportamiento correctamente
- Aserciones débiles pasan incluso cuando código tiene bugs
- Cobertura mide "código ejecutado" no "bugs detectados"

**Ejemplo de Test Inefectivo:**

```csharp
[Fact]
public void AllocateDay_ShouldNotThrow()
{
    var result = service.AllocateDay(command);
    // ¡Test pasa incluso si resultado está mal!
}
```

Este test tiene 100% de cobertura pero detecta cero bugs.

**Preguntas que Necesitamos Responder:**

- ¿Nuestros tests realmente verifican lógica de negocio?
- ¿Nuestros tests detectarían bugs si los introdujéramos?
- ¿Son nuestras aserciones lo suficientemente fuertes?
- ¿Qué tests son débiles y necesitan mejora?

Fuerzas en juego:

- **Requisitos de negocio**: Corrección crítica (sin overbooking, sin duplicados)
- **Aseguramiento de calidad**: 258 tests no significan nada si tests no detectan bugs
- **Gestión de riesgo**: Bugs en producción son costosos, tests son nuestra red de seguridad
- **Capacidades del equipo**: Equipo puede escribir tests, ¿pero son tests efectivos?
- **Confianza**: Necesidad de métrica medible de calidad de suite de tests

---

## Decisión

Adoptar **Stryker.NET** para mutation testing para verificar efectividad de tests:

**Concepto de Mutation Testing:**

- Introducir bugs (mutaciones) automáticamente en código fuente
- Ejecutar suite de tests contra código mutado
- Si tests fallan → mutación "matada" ✅ (test detectó el bug)
- Si tests pasan → mutación "sobrevivió" ❌ (test no detectó el bug)
- Mutation score = mutaciones matadas / mutaciones totales

**Configuración de Stryker.NET:**

```json
{
  "stryker-config": {
    "project": "src/Api/VacationApi.csproj",
    "test-projects": ["tests/VacationApi.Tests.csproj"],
    "solution": "VacationPilot.sln",
    "reporters": ["html", "json", "cleartext", "progress"],
    "mutation-level": "complete",
    "thresholds": {
      "high": 90,
      "low": 70,
      "break": 60
    },
    "mutate": [
      "src/Api/Services/**/*.cs",
      "src/Api/CQRS/**/*.cs"
    ],
    "ignore-mutations": [
      "string"  // No mutar literales string (no es lógica de negocio)
    ]
  }
}
```

**Tipos de Mutación:**

- **Aritmética**: `+` → `-`, `*` → `/`
- **Relacional**: `>` → `>=`, `==` → `!=`
- **Lógica**: `&&` → `||`, `!x` → `x`
- **Asignación**: `x++` → `x--`
- **Valores de retorno**: `return true` → `return false`
- **Condicional**: `if (x)` → `if (!x)`

**Objetivo:** 90%+ mutation score en lógica de negocio core

---

## Consecuencias

### Consecuencias Positivas

- **Calidad de Tests Medible**: 90%+ mutation score prueba que tests son efectivos
- **Encontrados Tests Débiles**: Identificados 8 tests débiles que pasaban incluso con mutaciones
- **Aserciones Mejoradas**: Aserciones de tests fortalecidas basadas en resultados de mutación
- **Mayor Confianza**: Sabemos que tests realmente detectan bugs, no solo ejecutan código
- **Prevención de Regresiones**: Mutation testing corre en CI/CD para prevenir degradación de calidad de tests
- **Documentación**: Reporte de mutación muestra exactamente qué código está bien testeado

**Bugs Encontrados por Mutation Testing:**

1. Test de validación de capacidad tenía aserción débil (verificaba `>= 0` en lugar de `== expected`)
2. Test de idempotencia no verificaba que correlation ID se preservara
3. Test de asignación de semana no verificaba que los 7 días eran consecutivos
4. Validación de fecha permitía 30 de febrero en caso extremo
5. Test de máquina de estados no verificaba que todas las transiciones inválidas eran rechazadas
6. Test de audit trail verificaba conteo pero no contenido
7. Test de rate limiting tenía condición de carrera
8. Test de decorator de retry no verificaba conteo de reintentos

Todos los 8 bugs corregidos, mutation score mejorado de 72% → 93%.

### Consecuencias Negativas

- **Ejecución Lenta**: Mutation testing toma 15-20 minutos (miles de mutaciones × ejecuciones de tests) - mitigado corriendo nocturnamente, no en cada commit
- **Falsos Positivos**: Algunas mutaciones son "equivalentes" (no cambian comportamiento) - mitigado ignorando literales string
- **Tiempo CI/CD**: No puede correr en cada commit - mitigado corriendo nocturnamente + en PR antes de merge

### Consecuencias Neutrales

- **Curva de Aprendizaje**: Equipo necesita entender concepto de mutation testing (sesión de capacitación de 1-2 horas)
- **Interpretación de Reporte**: Necesidad de analizar reporte de mutación para encontrar tests débiles (se vuelve rutinario)

---

## Alternativas Consideradas

### Alternativa 1: Revisión Manual de Código

**Pros:**

- No requiere herramientas
- Insight humano en calidad de tests
- Puede detectar problemas de diseño

**Cons:**

- Subjetivo e inconsistente
- Consume tiempo
- No escala a 258 tests
- Pierde debilidades sutiles de aserciones

**Por qué se rechazó:** No se pueden verificar 258 tests manualmente de forma sistemática

### Alternativa 2: Solo Cobertura de Código

**Pros:**

- Rápido de computar
- Fácil de entender
- Ya integrado en CI/CD

**Cons:**

- **No mide efectividad de tests**
- Alta cobertura != buenos tests
- No puede encontrar aserciones débiles
- Falsa sensación de seguridad

**Por qué se rechazó:** Cobertura es necesaria pero no suficiente para calidad

### Alternativa 3: PIT (Java Mutation Testing)

**Pros:**

- Más maduro que Stryker.NET
- Comunidad más grande
- Más operadores de mutación

**Cons:**

- Solo Java - no puede testear código C#
- Requeriría infraestructura separada
- No integrado con ecosistema .NET

**Por qué se rechazó:** Stryker.NET es solución nativa .NET

### Alternativa 4: Inyección Manual de Fallos

**Pros:**

- Control completo sobre mutaciones
- Puede testear escenarios específicos
- Sin dependencias de herramientas

**Cons:**

- Extremadamente consume tiempo
- Propenso a errores (olvidar revertir mutación)
- No escala
- Inconsistente

**Por qué se rechazó:** Mutation testing automatizado es más rápido, consistente y escalable

---

## Notas de Implementación

- Instalado `dotnet-stryker` como herramienta global: `dotnet tool install -g dotnet-stryker`
- Creado `stryker-config.json` en raíz de solución
- Mutation testing apunta solo a directorios `Services/` y `CQRS/` (lógica de negocio core)
- Excluye: `Program.cs`, `Endpoints/`, `Models/`, `Data/` (infraestructura, no lógica de negocio)
- Corre nocturnamente en CI/CD vía GitHub Actions
- Falla build si mutation score cae por debajo de 85%
- Reporte HTML publicado como artefacto CI para análisis

**Categorías de Mutación Testeadas:**

1. **Mutaciones Aritméticas** (48 mutaciones): `+/-`, `*//`, `%`
2. **Mutaciones Relacionales** (92 mutaciones): `>/<`, `>=/<=`, `==/!=`
3. **Mutaciones Lógicas** (37 mutaciones): `&&/||`, `!x/x`
4. **Mutaciones de Asignación** (18 mutaciones): `++/--`, `+=/−=`
5. **Mutaciones de Valor de Retorno** (64 mutaciones): `true/false`, `null/value`
6. **Mutaciones Condicionales** (41 mutaciones): `if(x)/if(!x)`

**Total de Mutaciones:** 300
**Matadas:** 279 (93%)
**Sobrevivieron:** 18 (6%)
**Timeout:** 2 (1%)
**Sin Cobertura:** 1 (<1%)

**Ejecución:**

```bash
dotnet stryker --config-file stryker-config.json
```

**Timeline:**

- Día 1: Investigar mutation testing y Stryker.NET
- Día 2: Instalar y configurar Stryker
- Día 3: Ejecutar primer mutation test (72% score)
- Día 4-5: Analizar reporte y corregir tests débiles
- Día 6: Re-ejecutar mutation test (93% score)
- Día 7: Integrar en CI/CD

**Dependencias:**

- Suite de tests existente (258 tests con xUnit)
- .NET 9 SDK

---

## Decisiones Relacionadas

- [ADR-017](017-fscheck-property-based-testing.md) - Tests basados en propiedades verificados por mutation testing
- [ADR-015](015-adopt-cqrs-pattern.md) - Handlers CQRS testeados con mutation testing
- [ADR-014](014-adopt-languageext-functional-programming.md) - Funciones puras más fáciles de testear con mutaciones

---

## Referencias

- [Documentación de Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction)
- [Guía de Mutation Testing](../architecture/TESTING_FUNCIONAL_AVANZADO.md#mutation-testing)
- [Paper de Investigación de Mutation Testing](https://dl.acm.org/doi/10.1145/2896941)
- [Cómo Funciona Mutation Testing](https://stryker-mutator.io/docs/General/mutation-testing-elements)
- [Badge de Stryker en README](../../piloto-Net/README.md)
