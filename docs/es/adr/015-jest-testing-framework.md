# ADR-015: Framework de Testing Jest para piloto-NodeJs

**Estado:** Aceptado

**Fecha:** 2024-12-01

**Decisores:** Tech Lead, Equipo Node.js, QA Lead

**Historia Técnica:** Necesidad de framework de testing robusto con soporte TypeScript, mocking y reportes de cobertura

---

## Contexto

El piloto-NodeJs necesitaba un framework de testing comprehensivo para asegurar calidad de código y corrección:

**Requisitos de Testing:**

- **Tests Unitarios**: Testear lógica de negocio de forma aislada
- **Tests de Integración**: Testear endpoints de API con base de datos real
- **Soporte TypeScript**: Integración perfecta con nuestra base de código TypeScript
- **Mocking**: Capacidad de mockear dependencias (base de datos, servicios externos)
- **Cobertura**: Generar reportes de cobertura de código
- **Watch Mode**: Re-ejecutar tests al cambiar archivos durante desarrollo
- **Ejecución Rápida**: Ciclo de feedback rápido para desarrolladores
- **Aserciones**: Librería rica de aserciones
- **Soporte Async**: Manejar promesas y async/await

Fuerzas en juego:

- **Requisitos de negocio**: Alta calidad de código, prevenir regresiones
- **Capacidades del equipo**: Equipo familiarizado con testing de JavaScript, aprendiendo nuevo framework
- **Objetivo de comparación**: Piloto-Net usa xUnit, necesitamos capacidades comparables de testing
- **Integración CI/CD**: Debe integrarse con GitHub Actions
- **Experiencia del Desarrollador**: Rápido, confiable, fácil de usar

---

## Decisión

Adoptar **Jest** como framework de testing primario para piloto-NodeJs:

**Configuración de Jest:**

```javascript
// jest.config.js
module.exports = {
  preset: 'ts-jest',
  testEnvironment: 'node',
  roots: ['<rootDir>/src', '<rootDir>/test'],
  testMatch: ['**/__tests__/**/*.ts', '**/?(*.)+(spec|test).ts'],
  collectCoverageFrom: [
    'src/**/*.ts',
    '!src/**/*.d.ts',
    '!src/index.ts',
    '!src/models/**',  // Excluir POCOs
  ],
  coverageThreshold: {
    global: {
      branches: 40,
      functions: 45,
      lines: 48,
      statements: 48
    }
  },
  coverageReporters: ['text', 'lcov', 'json-summary'],
  setupFilesAfterEnv: ['<rootDir>/test/setup.ts']
};
```

**Enfoque de Testing:**

1. **Tests Unitarios** (15 tests): Testear servicios y lógica de negocio con dependencias mockeadas
2. **Tests de Integración** (17 tests): Testear controllers y endpoints con base de datos real
3. **Estructura de Tests**:

   ```
   test/
   ├── unit/
   │   ├── services/
   │   │   ├── allocationService.test.ts
   │   │   ├── auditService.test.ts
   │   │   └── adminService.test.ts
   │   └── repositories/
   │       └── daySlotRepository.test.ts
   ├── integration/
   │   ├── controllers/
   │   │   ├── dayController.test.ts
   │   │   ├── weekController.test.ts
   │   │   └── adminController.test.ts
   │   └── health.test.ts
   └── setup.ts
   ```

**Características Clave Usadas:**

- **Mocking**: `jest.mock()` para dependencias
- **Spies**: `jest.spyOn()` para verificación de comportamiento
- **Testing Async**: `async/await` con Jest
- **Cobertura**: `jest --coverage`
- **Watch Mode**: `jest --watch`
- **TypeScript**: preset `ts-jest`

**Ejemplo de Test:**

```typescript
describe('AllocationService', () => {
  let service: AllocationService;
  let mockRepo: jest.Mocked<DaySlotRepository>;

  beforeEach(() => {
    mockRepo = {
      findAvailableSlots: jest.fn(),
      allocateSlot: jest.fn(),
      // ...
    } as any;
    service = new AllocationService(mockRepo);
  });

  it('should allocate day when slots available', async () => {
    mockRepo.findAvailableSlots.mockResolvedValue([{ id: 1, /* ... */ }]);
    mockRepo.allocateSlot.mockResolvedValue({ success: true });

    const result = await service.allocateDay(request);

    expect(result.success).toBe(true);
    expect(mockRepo.allocateSlot).toHaveBeenCalledWith(
      expect.objectContaining({ emp_id: request.emp_id })
    );
  });

  it('should reject when no slots available', async () => {
    mockRepo.findAvailableSlots.mockResolvedValue([]);

    const result = await service.allocateDay(request);

    expect(result.success).toBe(false);
    expect(result.error).toBe('No slots available');
  });
});
```

---

## Consecuencias

### Consecuencias Positivas

- **Excelente Soporte TypeScript**: `ts-jest` proporciona integración perfecta con TypeScript
- **Ejecución Rápida de Tests**: 32 tests corren en ~3 segundos
- **Excelente Experiencia del Desarrollador**: Watch mode, mensajes de error claros, diffs útiles
- **Cobertura Incorporada**: No se necesitan herramientas adicionales para reportes de cobertura
- **Mocking Rico**: Fácil mockear dependencias y verificar interacciones
- **Ejecución Paralela**: Tests corren en paralelo por defecto (CI/CD más rápido)
- **Snapshot Testing**: Snapshot testing incorporado para respuestas de API (aún no usado, pero disponible)
- **Comunidad Activa**: Ecosistema grande, muchos plugins, buena documentación
- **Integración CI/CD**: Funciona perfectamente con GitHub Actions

**Resultados Actuales de Tests:**

- **32 tests pasando** (15 unitarios, 17 integración)
- **~48% cobertura de código** (líneas)
- **Cero tests flaky** (determinísticos)
- **~3 segundos tiempo de ejecución**

### Consecuencias Negativas

- **Complejidad de Configuración**: Setup inicial requiere entender configuración de Jest (mitigado por buenos defaults)
- **Curva de Aprendizaje**: Equipo necesita aprender sintaxis de Jest (mitigado por buena documentación)
- **Reset de Mocks**: Necesidad de recordar resetear mocks entre tests (mitigado por `beforeEach`)

### Consecuencias Neutrales

- **Opinado**: Jest tiene opiniones fuertes sobre estructura (generalmente algo bueno)
- **Globales**: Usa funciones globales (`describe`, `it`, `expect`) - algunos equipos prefieren imports

---

## Alternativas Consideradas

### Alternativa 1: Mocha + Chai + Sinon

**Pros:**

- Más modular (librerías separadas de aserción y mocking)
- Configuración más flexible
- Historia más larga, muy estable
- Librería core más pequeña

**Cons:**

- Requiere 3+ librerías (Mocha, Chai, Sinon, Istanbul para cobertura)
- Más configuración requerida
- Sin soporte TypeScript incorporado (necesita setup ts-node)
- Ejecución de tests más lenta
- Sintaxis más verbosa

**Por qué se rechazó:** Jest es más batteries-included, más rápido y tiene mejor soporte TypeScript

### Alternativa 2: Vitest

**Pros:**

- Extremadamente rápido (basado en Vite)
- API compatible con Jest
- Arquitectura moderna
- Mejor soporte ESM

**Cons:**

- Relativamente nuevo (menos maduro)
- Comunidad más pequeña
- Diseñado para proyectos Vite (nosotros usamos Express/Node)
- Menos documentación para APIs de Node.js

**Por qué se rechazó:** Demasiado nuevo, Jest es más estable y maduro para backend Node.js

### Alternativa 3: AVA

**Pros:**

- Ejecución concurrente de tests
- Mínimo y rápido
- Soporte TypeScript

**Cons:**

- Sintaxis diferente de Jest
- Comunidad más pequeña
- Menos soporte de mocking
- Sin cobertura incorporada
- Más difícil de debugear

**Por qué se rechazó:** Jest tiene mejor ecosistema y experiencia del desarrollador

### Alternativa 4: Tap/Tape

**Pros:**

- Dependencias mínimas
- Output TAP (formato estándar)
- API simple

**Cons:**

- Sin mocking incorporado
- Sin reporte de cobertura
- Sin soporte TypeScript
- Librería de aserciones mínima
- Características muy básicas

**Por qué se rechazó:** Demasiado mínimo, necesitaríamos muchas librerías adicionales

---

## Notas de Implementación

- Instalado Jest: `npm install --save-dev jest ts-jest @types/jest`
- Creado `jest.config.js` con preset TypeScript
- Creado `test/setup.ts` para configuración global de tests
- Tests estructurados en directorios `test/unit/` y `test/integration/`
- Scripts de package.json configurados:

  ```json
  {
    "scripts": {
      "test": "jest",
      "test:watch": "jest --watch",
      "test:coverage": "jest --coverage",
      "test:ci": "jest --ci --coverage --maxWorkers=2"
    }
  }
  ```

- CI/CD configurado para correr tests y subir reportes de cobertura
- Badge de cobertura añadido a README

**Objetivos de Cobertura de Tests:**

- **Líneas**: 48% (enfocado en lógica de negocio)
- **Ramas**: 40%
- **Funciones**: 45%
- **Statements**: 48%

**Exclusiones** (no contadas en cobertura):

- `src/index.ts` (punto de entrada de aplicación)
- `src/models/**` (POCOs, sin lógica)
- Archivos de definición de tipos (`*.d.ts`)

**Timeline:**

- Día 1: Investigar Jest y configurar
- Día 2: Escribir primeros unit tests (services)
- Día 3: Escribir integration tests (controllers)
- Día 4: Añadir mocking para base de datos
- Día 5: Configurar umbrales de cobertura
- Día 6: Integrar con CI/CD
- Día 7: Documentar convenciones de testing

**Dependencias:**

- TypeScript (ADR-017)
- ts-jest para soporte TypeScript
- Node.js 20+

---

## Decisiones Relacionadas

- [ADR-011](011-typescript-nodejs-pilot.md) - TypeScript habilita tests type-safe
- [ADR-010](010-orm-vs-micro-orm.md) - Repositorios TypeORM son fáciles de mockear
- [ADR-009](009-database-selection.md) - Tests de integración usan MySQL

---

## Referencias

- [Documentación de Jest](https://jestjs.io/docs/getting-started)
- [Guía de Testing](../guides/TESTING.md)
- [Documentación de ts-jest](https://kulshekhar.github.io/ts-jest/)
- [GitHub de Jest](https://github.com/facebook/jest)
