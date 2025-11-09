# ADR-016: Estrategia de Testing Integral

**Estado:** Aceptado

**Fecha:** 2024-11-20

**Decisores:** Tech Lead, QA Lead

**Historia Técnica:** Establecer estándares de calidad consistentes en tres stacks tecnológicos diferentes

---

## Contexto

El proyecto implementa el mismo sistema de gestión de vacaciones en tres stacks tecnológicos diferentes (Pilot-0, piloto-NodeJs, piloto-Net). Cada piloto necesita testing integral para asegurar:

- Corrección de la lógica de negocio (idempotencia, restricciones de capacidad, equidad)
- Rendimiento bajo carga (escenario de ventana de apertura, peticiones concurrentes)
- Prevención de regresiones a medida que el código evoluciona
- Documentación del comportamiento esperado

Fuerzas en juego:

- **Entorno multi-stack**: Tres frameworks de testing diferentes (Mocha, Jest, xUnit)
- **Criticidad del negocio**: Errores en asignación de vacaciones afectan satisfacción del empleado
- **Requisitos de rendimiento**: Debe manejar ventana de apertura (cientos de peticiones concurrentes)
- **Capacidades del equipo**: Diferentes niveles de experiencia en JavaScript, TypeScript y C#
- **Mantenibilidad**: Los tests deben ser claros, deterministas y rápidos

Conteo actual de tests:

- **Pilot-0**: 14 tests (Mocha + Chai) - documenta problemas legacy
- **piloto-NodeJs**: 32 tests (Jest) - tests unitarios + integración
- **piloto-Net**: 30 tests (xUnit) + basados en propiedades (FsCheck) + mutación (Stryker)

---

## Decisión

Adoptar una estrategia de testing por capas con principios consistentes en todos los pilotos pero implementaciones idiomáticas por stack:

**Capa 1: Tests Unitarios**

- **Pilot-0**: Mocha + Chai (tests estilo integración con MongoDB real)
- **piloto-NodeJs**: Jest con dependencias mockeadas
- **piloto-Net**: xUnit con dependencias mockeadas
- **Ámbito**: Lógica de negocio aislada (servicios, handlers, validadores)
- **Objetivo**: 80%+ cobertura de lógica de negocio (NO infraestructura)

**Capa 2: Tests de Integración**

- **Todos los pilotos**: Mismos frameworks que tests unitarios, pero con bases de datos y servicios reales
- **Ámbito**: Flujos de peticiones end-to-end, transacciones de BD, comportamiento de bloqueo
- **Ejemplos**: Solicitar asignación de día, verificar idempotencia, comprobar violaciones de restricciones

**Capa 3: Tests de Carga/Estrés**

- **Todos los pilotos**: Configuraciones YAML de Artillery
- **Escenarios**:
  - `opening-window.yml` - Peticiones concurrentes por últimos slots disponibles
  - `stress-controlled.yml` - Incremento gradual de carga
  - `sustained-load.yml` - Tests de duración extendida
- **Métricas**: Tasa de peticiones, percentiles de latencia (p50, p95, p99), tasa de errores

**Capa 4: Testing Avanzado (solo .NET)**

- **Testing basado en propiedades**: FsCheck (ver [ADR-017](017-fscheck-property-based-testing.md))
  - Testea invariantes en combinaciones aleatorias de entrada
  - Ejemplo: "Asignar un día nunca excede 3 slots por departamento"
- **Testing de mutación**: Stryker.NET (ver [ADR-018](018-stryker-mutation-testing.md))
  - Verifica calidad de tests mutando código y comprobando si los tests lo detectan

**Política de Cobertura**

- **Incluir en cobertura**: Lógica de negocio (servicios, handlers, validadores)
- **Excluir de cobertura**:
  - Infraestructura (Program.cs, Startup, middleware)
  - Models/DTOs (POCOs sin lógica)
  - Wiring de observabilidad/telemetría
  - Scripts de inicialización de base de datos

**Organización de Tests**

- Tests unitarios: `tests/unit/` o `api/test/` (NodeJs) o `tests/` (.NET)
- Tests de integración: Mismos directorios, claramente etiquetados
- Tests de carga: `tests/artillery/*.yml`
- Inicialización de datos de prueba: `tests/scripts/initialize-test-data.ps1`

---

## Consecuencias

### Consecuencias Positivas

- **Barra de calidad consistente**: Todos los pilotos cumplen 80%+ cobertura de lógica de negocio
- **Prevención de regresiones**: Cambios que rompen comportamiento existente se detectan inmediatamente
- **Documentación**: Los tests documentan comportamiento esperado mejor que comentarios
- **Confianza**: El refactoring es seguro con cobertura de tests integral
- **Visibilidad de rendimiento**: Tests de carga exponen cuellos de botella temprano
- **Aprendizaje cross-piloto**: Estrategias de testing desarrolladas en un piloto informan a otros

### Consecuencias Negativas

- **Overhead de mantenimiento**: 3 frameworks de testing diferentes que mantener
- **Tiempo de ejecución**: Suites de tests completas toman tiempo (mitigado con ejecución paralela)
- **Curva de aprendizaje**: El equipo debe aprender Jest, xUnit y Mocha + Artillery
- **Dependencias de infraestructura**: Tests de integración requieren bases de datos corriendo

### Consecuencias Neutrales

- **Gestión de datos de prueba**: Cada piloto necesita scripts de reset/inicialización
- **Integración con CI**: Todos los tests se ejecutan en cada commit (tiempos de CI más largos)

---

## Alternativas Consideradas

### Alternativa 1: Framework de Testing Único (ej. Jest para todos los pilotos)

**Pros:**

- Sintaxis de tests consistente en todos los pilotos
- Curva de aprendizaje única para el equipo
- Utilidades de testing compartidas posibles

**Contras:**

- Jest no óptimo para .NET (xUnit es el estándar)
- Fuerza testing no idiomático en algunos stacks
- Añade dependencias innecesarias

**Por qué se rechazó:** Testing idiomático es más importante que uniformidad

### Alternativa 2: Solo Tests de Integración (Sin Tests Unitarios)

**Pros:**

- Testea comportamiento real end-to-end
- Menos mocks que mantener
- Captura problemas de integración

**Contras:**

- Ejecución de tests más lenta (overhead de base de datos)
- Más difícil testear casos extremos (necesita configurar estado complejo de BD)
- Debugear fallos es más difícil (más partes en movimiento)

**Por qué se rechazó:** Tests unitarios proporcionan feedback más rápido y mejor aislamiento

### Alternativa 3: Objetivo de 100% Cobertura de Código

**Pros:**

- Sin rutas de código no testeadas
- Máxima confianza en cambios

**Contras:**

- Retornos decrecientes (testear getters/setters proporciona poco valor)
- Fomenta testear detalles de implementación en lugar de comportamiento
- Ralentiza desarrollo significativamente

**Por qué se rechazó:** 80% cobertura de lógica de negocio es el punto óptimo (excluye boilerplate)

---

## Notas de Implementación

**Pilot-0 (Mocha + Chai):**

```bash
cd piloto-0
npm test  # Ejecuta 14 tests (requiere MongoDB corriendo)
```

Los tests documentan problemas legacy (sin idempotencia, sin verificación de capacidad, semanas no atómicas).

**piloto-NodeJs (Jest):**

```bash
cd piloto-NodeJs/api
npm test                # Ejecutar todos los 32 tests
npm run test:watch      # Modo watch
npm run test:coverage   # Generar reporte de cobertura
```

Los tests cubren controladores, servicios, repositorios con TypeORM mockeado.

**piloto-Net (xUnit + FsCheck + Stryker):**

```bash
cd piloto-Net/tests
dotnet test                                    # Ejecutar todos los 30 tests
dotnet test --collect:"XPlat Code Coverage"   # Cobertura
dotnet stryker                                 # Testing de mutación
```

Los tests cubren handlers CQRS, servicios, flujos de integración.

**Tests de Carga (Artillery):**

```bash
cd piloto-{X}
docker-compose run --rm artillery run opening-window.yml
docker-compose run --rm artillery run stress-controlled.yml
```

**Generación de Badge de Cobertura:**

- **NodeJs**: Usa salida JSON de cobertura de Jest
- **.NET**: Usa Coverlet + ReportGenerator con filtro `+[VacationApi.Services.*]**`

**Cronograma:**

- Día 1-2: Establecer estructura de tests unitarios para cada piloto
- Día 3-4: Implementar tests de integración con bases de datos reales
- Día 5-6: Crear escenarios de tests de carga con Artillery
- Día 7-8: Configurar reportes de cobertura e integración con CI
- Día 9: Añadir testing basado en propiedades y de mutación al piloto .NET

**Dependencias:**

- [ADR-017](017-fscheck-property-based-testing.md) - FsCheck para testing basado en propiedades (.NET)
- [ADR-018](018-stryker-mutation-testing.md) - Stryker para testing de mutación (.NET)

---

## Decisiones Relacionadas

- [ADR-012](012-jest-testing-framework.md) - Jest como framework de testing para piloto-NodeJs
- [ADR-017](017-fscheck-property-based-testing.md) - Testing basado en propiedades con FsCheck
- [ADR-018](018-stryker-mutation-testing.md) - Testing de mutación con Stryker.NET
- [ADR-015](015-adopt-cqrs-pattern.md) - Los handlers CQRS se testean unitariamente de forma aislada

---

## Referencias

- [Documentación de Testing](../guides/TESTING.md)
- [Guía de Testing de Rendimiento](../guides/performance-testing.md)
- [Artillery Load Testing](https://www.artillery.io/docs)
- [Documentación de Jest](https://jestjs.io/)
- [Documentación de xUnit](https://xunit.net/)
