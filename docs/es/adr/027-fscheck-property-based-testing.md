# ADR-017: Adoptar FsCheck para Property-Based Testing

**Estado:** Aceptado

**Fecha:** 2025-02-10

**Decisores:** Tech Lead, QA Lead, Desarrollador Senior .NET

**Historia Técnica:** Necesidad de verificar que invariantes de lógica de negocio se mantienen para todas las entradas posibles, no solo casos de ejemplo

---

## Contexto

El testing tradicional basado en ejemplos (unit tests con entradas específicas) tiene limitaciones:

**Problemas con Tests Basados en Ejemplos:**

- Solo testean casos que el desarrollador piensa (sesgo de confirmación)
- Pierden casos extremos y condiciones de frontera
- No verifican que propiedades se mantienen para TODAS las entradas
- Requieren muchos tests para cubrir amplio espacio de entrada
- Falsa sensación de seguridad ("todos los tests pasan" no significa "todas las entradas funcionan")

**Lógica de Negocio con Propiedades Universales:**

- "Asignar una semana siempre retorna exactamente 7 días consecutivos"
- "Total de slots asignados nunca excede capacidad del departamento"
- "Lookup de idempotency key es conmutativo (el orden no importa)"
- "Cálculos de fecha son asociativos"
- "Transiciones de estado siguen reglas de máquina de estados"

Estas propiedades deben mantenerse para **CUALQUIER** entrada válida, no solo nuestros ejemplos de test.

Fuerzas en juego:

- **Requisitos de negocio**: Garantías críticas de corrección (sin overbooking, sin asignaciones duplicadas)
- **Restricciones técnicas**: Necesidad de verificar propiedades a través de amplio espacio de entrada
- **Efectividad de tests**: Tests tradicionales encontraron 80% de bugs, pero casos extremos aún se escapan
- **Capacidades del equipo**: Equipo tiene experiencia con xUnit, listo para aprender property-based testing
- **Gestión de riesgo**: Bugs en producción son costosos, mejor encontrarlos en tests

---

## Decisión

Adoptar librería **FsCheck** para property-based testing en piloto-Net con enfoque en:

**Tests Basados en Propiedades:**

- Generar miles de entradas válidas aleatorias automáticamente
- Verificar que propiedades de lógica de negocio se mantienen para todas las entradas generadas
- Reducir casos fallidos a ejemplos mínimos reproducibles
- Complementar (no reemplazar) unit tests basados en ejemplos

**Propiedades Clave para Testear:**

1. **Propiedades de Cálculo de Semana**:
   - `CalculateWeekDays(startDay)` siempre retorna 7 días consecutivos
   - Primer día es siempre `startDay`
   - Último día es siempre `startDay + 6 días`

2. **Propiedades de Capacidad**:
   - Total de asignaciones nunca excede capacidad de departamento
   - Conteo de slots por día nunca excede 3

3. **Propiedades de Idempotencia**:
   - Mismo command + misma key = mismo resultado (independiente del timing)
   - Lookup de idempotency es determinístico

4. **Propiedades de Fecha**:
   - Cálculos de fecha son asociativos y conmutativos donde aplica
   - No se generan fechas inválidas

5. **Propiedades de Máquina de Estados**:
   - Transiciones de estado siguen caminos permitidos
   - Sin combinaciones de estado inválidas

**Implementación:**

```csharp
[Property]
public Property CalculateWeekDays_Always7Days()
{
    return Prop.ForAll(ValidDateOnly(), startDay =>
    {
        var result = AllocationLogic.CalculateWeekDays(startDay);
        return result.Count == 7 &&
               result[0] == startDay &&
               result[6] == startDay.AddDays(6) &&
               result.SequenceEqual(Enumerable.Range(0, 7).Select(i => startDay.AddDays(i)));
    });
}
```

**Generadores:**

- Generadores personalizados para objetos de dominio (`DateOnly`, `DeptId`, `EmpId`)
- Generadores que producen solo entradas válidas (respetan reglas de negocio)
- Shrinking configurado para encontrar ejemplos fallidos mínimos

**Integración con xUnit:**

- Propiedades de FsCheck corren como tests de xUnit (atributo `[Property]`)
- Mismo test runner, mismo pipeline CI/CD
- Propiedades corren junto a unit tests tradicionales

---

## Consecuencias

### Consecuencias Positivas

- **Mejor Detección de Bugs**: Encontrados 3 bugs de casos extremos que unit tests no detectaron (condiciones de frontera de fechas)
- **Mayor Confianza**: Propiedades verificadas a través de miles de entradas, no solo unos pocos ejemplos
- **Auto-Documentación**: Las propiedades describen reglas de negocio claramente
- **Shrinking**: Cuando propiedad falla, FsCheck encuentra caso reproducible mínimo automáticamente
- **Menos Código de Test**: Un property test reemplaza docenas de example tests
- **Prevención de Regresiones**: La propiedad continúa verificando invariantes mientras código evoluciona

### Consecuencias Negativas

- **Curva de Aprendizaje**: Equipo necesita pensar en términos de propiedades, no ejemplos (mitigado por capacitación y documentación)
- **Tests Más Lentos**: Generar miles de entradas toma más tiempo que example tests (mitigado corriendo en paralelo)
- **Más Difícil de Debugear**: Entrada aleatoria fallida puede ser más difícil de entender (mitigado por shrinking de FsCheck)

### Consecuencias Neutrales

- **Complementario**: Tests basados en propiedades complementan, no reemplazan, tests basados en ejemplos
- **Conteo de Tests**: ~20 property-based tests añadidos (de 258 tests totales)

---

## Alternativas Consideradas

### Alternativa 1: Más Unit Tests Basados en Ejemplos

**Pros:**

- Familiar para todos los desarrolladores
- Fácil de escribir y entender
- Ejecución rápida
- Debugging simple

**Cons:**

- Aún solo testean casos que pensamos
- Requieren exponencialmente más tests para cobertura comprehensiva
- No verifican propiedades universales
- Pierden casos extremos

**Por qué se rechazó:** Retornos decrecientes - necesitaríamos cientos de tests para lograr misma cobertura que un property test

### Alternativa 2: Bogus (Generador de Datos Falsos) + Verificación Manual

**Pros:**

- Genera datos de test realistas
- Fácil de usar
- Bueno para tests de integración

**Cons:**

- Aún requiere escritura manual de aserciones
- No verifica propiedades automáticamente
- Sin shrinking en fallo
- No diseñado para property-based testing

**Por qué se rechazó:** Resuelve problema diferente (generación de datos de test vs verificación de propiedades)

### Alternativa 3: Solo Mutation Testing (Stryker.NET)

**Pros:**

- Verifica efectividad de tests
- Encuentra tests débiles
- No requiere escritura de nuevos tests

**Cons:**

- No verifica que propiedades se mantienen para todas las entradas
- Complementa, no reemplaza property-based testing
- Dominio de problema diferente

**Por qué se rechazó:** Mutation testing responde "¿son mis tests efectivos?", property-based testing responde "¿se mantienen mis propiedades?"

### Alternativa 4: Hypothesis (Python) o QuickCheck (Haskell)

**Pros:**

- Ecosistemas más maduros
- Comunidades más grandes

**Cons:**

- Lenguajes diferentes - no pueden testear código C# directamente
- Requerirían infraestructura de test separada
- No integrados con xUnit

**Por qué se rechazó:** FsCheck es port de QuickCheck para .NET, nos da mismos beneficios en C#

---

## Notas de Implementación

- Instalado paquete NuGet `FsCheck.Xunit` (se integra con xUnit)
- Creado directorio `PropertyBasedTests/` para property tests
- Propiedades corren vía atributo `[Property]` (proporcionado por FsCheck)
- Generadores personalizados en subdirectorio `Generators/`
- Propiedades corren 100 veces por defecto (configurable vía `[Property(MaxTest=1000)]`)

**Generadores Personalizados:**

```csharp
public static Arbitrary<DateOnly> ValidDateOnly() =>
    Arb.From(Gen.Choose(2024, 2026)
        .SelectMany(year => Gen.Choose(1, 12)
            .SelectMany(month => Gen.Choose(1, DateTime.DaysInMonth(year, month))
                .Select(day => new DateOnly(year, month, day)))));
```

**Propiedades Implementadas:**

1. Propiedades de cálculo de semana (3 propiedades)
2. Propiedades de restricción de capacidad (2 propiedades)
3. Propiedades de idempotencia (4 propiedades)
4. Propiedades de aritmética de fechas (3 propiedades)
5. Propiedades de máquina de estados (2 propiedades)
6. Propiedades de validación (3 propiedades)
7. Propiedades de audit trail (2 propiedades)

**Ejecución de Tests:**

- Propiedades corren en paralelo con unit tests
- ~5 segundos total para todos los property tests (100 iteraciones cada uno)
- CI/CD configurado para fallar build si propiedades fallan

**Timeline:**

- Día 1: Investigar FsCheck y property-based testing
- Día 2: Instalar FsCheck y crear primer property test
- Día 3-4: Identificar propiedades de lógica de negocio e implementar tests
- Día 5: Crear generadores personalizados para objetos de dominio
- Día 6: Debugear y corregir 3 bugs encontrados por property tests
- Día 7: Documentar propiedades y capacitar equipo

**Dependencias:**

- Framework de test xUnit (ya en uso)
- Paquete NuGet FsCheck.Xunit

---

## Decisiones Relacionadas

- [ADR-015](015-adopt-cqrs-pattern.md) - Commands/queries de CQRS tienen propiedades testeables
- [ADR-014](014-adopt-languageext-functional-programming.md) - Funciones puras facilitan property testing
- [ADR-018](018-stryker-mutation-testing.md) - Mutation testing verifica que property tests son efectivos

---

## Referencias

- [Documentación de FsCheck](https://fscheck.github.io/FsCheck/)
- [Guía de Property-Based Testing](../guides/TESTING.md#property-based-testing)
- [Paper de QuickCheck (original)](https://www.cs.tufts.edu/~nr/cs257/archive/john-hughes/quick.pdf)
- [Eligiendo Propiedades para Property-Based Testing](https://fsharpforfunandprofit.com/posts/property-based-testing-2/)
- [Guía de Testing de Código Funcional](../architecture/TESTING_FUNCIONAL_AVANZADO.md)
