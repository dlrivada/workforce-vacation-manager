# ADR-033: Vitest para Testing del Frontend React

**Estado:** Aceptado

**Fecha:** 2025-11-08

**Decisores:** Equipo Frontend, Equipo de Testing

**Historia Técnica:** Establecer infraestructura integral de testing para frontend React (piloto-Net) con enfoque en funcionalidad HATEOAS

---

## Contexto

El frontend React del piloto-Net (construido con Vite + TypeScript) **no tenía tests automatizados**, a pesar de implementar funcionalidad crítica:

- Navegación y parsing de links HATEOAS
- Renderizado dinámico de UI basado en links hypermedia del servidor
- Comportamiento de componentes dirigido por estado

### Puntos de Dolor Actuales

**Problema 1: Cobertura de Tests Cero**

No existían tests automatizados para:

- Funciones utilitarias HATEOAS (`findLink`, `hasLink`, `getLinksByMethod`)
- Componentes React (`HateoasActions`)
- Comportamiento UI dirigido por links

**Impacto:** Riesgo de refactoring, bugs de regresión, sin confianza en implementación HATEOAS.

**Problema 2: Solo Testing Manual**

Los cambios requerían pruebas manuales en navegador:

```
1. Iniciar API
2. Iniciar frontend
3. Navegar UI manualmente
4. Verificar que links aparecen correctamente
5. Repetir para cada navegador
```

**Impacto:** Ciclo de feedback lento, cobertura inconsistente.

**Problema 3: Desalineación con Ecosistema Vite**

Proyectos Vite tienen necesidades específicas de testing:

- Soporte de módulos ES (no CommonJS)
- HMR (Hot Module Replacement) rápido para desarrollo de tests
- Soporte TypeScript sin configuración compleja

Configuración tradicional de Jest es compleja con Vite + módulos ES.

### Fuerzas en Juego

- **Ecosistema Vite**: Frontend construido con Vite, necesita testing compatible
- **TypeScript**: Seguridad de tipos completa requerida en tests
- **Criticidad HATEOAS**: Lógica de parsing de links es funcionalidad core
- **Experiencia de Desarrollador**: Ejecución de tests rápida, configuración mínima
- **Integración CI/CD**: Tests deben ejecutarse en GitHub Actions
- **React Testing Library**: Equipo familiarizado con este enfoque

---

## Decisión

Adoptar **Vitest** como framework de testing para el frontend React (piloto-Net), con la siguiente configuración:

### 1. Vitest como Test Runner

Usar Vitest (framework nativo de Vite):

```typescript
// vitest.config.ts
import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  test: {
    globals: true,
    environment: 'jsdom',
    setupFiles: './src/test/setup.ts',
    coverage: {
      provider: 'v8',
      reporter: ['text', 'json', 'html'],
      exclude: ['node_modules/', 'src/test/']
    }
  }
});
```

**Por qué Vitest:**

- Integración nativa con Vite (sin necesidad de config de bundler)
- API compatible con Jest (migración fácil si necesario)
- 10x más rápido que Jest para proyectos Vite
- Soporte TypeScript integrado

### 2. Integración React Testing Library

Usar `@testing-library/react` para testing de componentes:

```typescript
import { render, screen } from '@testing-library/react';
import { HateoasActions } from './HateoasActions';

test('renderiza botón cancelar cuando link cancel presente', () => {
  const links = [{ href: '/cancel', rel: 'cancel', method: 'DELETE' }];
  render(<HateoasActions links={links} />);

  expect(screen.getByText(/cancel/i)).toBeInTheDocument();
});
```

**Por qué Testing Library:**

- Testea comportamiento de usuario, no detalles de implementación
- Queries accesibles (compatibilidad lectores de pantalla)
- Equipo ya familiarizado con este enfoque

### 3. Estructura de Tests

Organizar tests junto al código fuente:

```
piloto-Net/front/src/
├── components/
│   ├── HateoasActions.tsx
│   └── HateoasActions.test.tsx      ← Tests de componentes
├── types/
│   ├── hateoas.ts
│   └── hateoas.test.ts              ← Tests de utilidades
└── test/
    └── setup.ts                      ← Config global de tests
```

**Justificación:** Co-localización mejora descubribilidad y mantenimiento.

### 4. Categorías de Tests

**Tests Unitarios (18 tests):**

- `hateoas.test.ts`: Test de funciones utilitarias
  - `findLink`: Encontrar link por rel
  - `hasLink`: Verificar existencia de link
  - `getLinksByMethod`: Filtrar por método HTTP
  - `hasActions`: Determinar si hay links accionables

**Tests de Componentes (12 tests):**

- `HateoasActions.test.tsx`: Test de componente React
  - Renderizado condicional basado en links
  - Visibilidad de botones para diferentes tipos de links
  - Mensaje "No actions available"
  - Test de filosofía: UI dirigida por estado del servidor

**Cobertura Total:** 30 tests

### 5. Patrón de Tests de Filosofía

Incluir "tests de filosofía" que demuestran principios HATEOAS:

```typescript
test('Filosofía HATEOAS: UI renderiza basada en links del servidor', () => {
  // Demuestra: Cliente no conoce lógica de negocio,
  // servidor dice al cliente qué es posible vía links

  const serverResponse = {
    status: 'SUCCESS',
    links: [
      { rel: 'self', href: '/requests/day', method: 'POST' },
      { rel: 'cancel', href: '/cancel/123', method: 'DELETE' }
    ]
  };

  render(<HateoasActions links={serverResponse.links} />);

  // Cliente muestra botón cancelar SOLO porque servidor proveyó el link
  expect(screen.getByText(/cancel/i)).toBeInTheDocument();
});
```

**Propósito:** Tests educacionales que explican decisiones de diseño.

---

## Consecuencias

### Consecuencias Positivas

✅ **Ciclo de Feedback Rápido**

- Tests se ejecutan en <1 segundo para 30 tests
- HMR habilita desarrollo dirigido por tests
- CI/CD: suite de tests de 5 segundos

✅ **Confianza en Refactoring**

- Utilidades HATEOAS completamente cubiertas
- Seguro refactorizar lógica de parsing de links
- Prevención de regresiones en rutas críticas

✅ **Alineación con Ecosistema Vite**

- Sin problemas de transformación ESM/CommonJS
- Mismas herramientas que desarrollo (sin cambio de contexto)
- Configuración mínima (~20 líneas)

✅ **Valor Educacional**

- Tests documentan patrones HATEOAS
- Nuevos desarrolladores entienden UI dirigida por links
- Tests de filosofía explican "por qué" no solo "qué"

✅ **Seguridad de Tipos**

- TypeScript en tests detecta cambios en contratos API
- Auto-completado en aserciones de tests
- Errores de compilación previenen tests rotos

### Consecuencias Negativas

❌ **Curva de Aprendizaje para Vitest**

- Equipo familiarizado con Jest, no Vitest
- API es 95% compatible pero existen diferencias sutiles
- Mitigación: Docs de Vitest excelentes, mayor parte conocimiento Jest se transfiere

❌ **Ecosistema Menor que Jest**

- Menos plugins/extensiones disponibles
- Menos respuestas en Stack Overflow
- Mitigación: Vitest creciendo rápidamente, funcionalidades core suficientes

❌ **Sin Snapshot Testing (aún)**

- Snapshot testing de Vitest menos maduro que Jest
- Impacto: Bajo (no usamos snapshots extensivamente)
- Mitigación: Usar aserciones explícitas en su lugar

### Consecuencias Neutrales

⚪ **Herramienta de Cobertura: V8 vs Istanbul**

- Vitest usa cobertura V8 (Chrome DevTools)
- Jest usa Istanbul (basado en babel)
- Trade-off: V8 más rápido pero menos configurable

⚪ **Co-localización de Tests**

- Tests junto a código fuente (no carpeta `__tests__` separada)
- Algunos equipos prefieren separación
- Aceptable: Sigue convenciones comunidad Vite

---

## Alternativas Consideradas

### Alternativa 1: Jest + ts-jest

**Pros:**

- Estándar de industria (más popular)
- Ecosistema enorme
- Familiaridad del equipo

**Contras:**

- Lento con Vite (requiere transformación)
- Configuración ESM compleja
- ~200 líneas de config para Vite + React

**Por qué rechazada:** Pobre integración Vite, rendimiento lento.

### Alternativa 2: Playwright Component Testing

**Pros:**

- Testing en navegador real
- Tests E2E y componentes en una herramienta
- Soporte multi-navegador

**Contras:**

- Más lento (lanza navegador)
- Overkill para tests unitarios
- Curva de aprendizaje más pronunciada

**Por qué rechazada:** Muy pesado para tests unitarios/componentes (mejor para E2E).

### Alternativa 3: Sin Testing (Status Quo)

**Pros:**

- Sin esfuerzo de implementación
- Sin curva de aprendizaje

**Contras:**

- Cero confianza en refactoring
- Solo testing manual
- Alto riesgo de regresión

**Por qué rechazada:** Inaceptable para funcionalidad HATEOAS crítica.

---

## Notas de Implementación

### Scripts de Test (package.json)

```json
{
  "scripts": {
    "test": "vitest",
    "test:ui": "vitest --ui",
    "test:coverage": "vitest --coverage"
  }
}
```

### Dependencias Añadidas

```json
{
  "devDependencies": {
    "vitest": "^4.0.8",
    "@vitest/ui": "^4.0.8",
    "@testing-library/react": "^16.3.0",
    "@testing-library/jest-dom": "^6.9.1",
    "jsdom": "^27.1.0"
  }
}
```

### Resultados de Ejecución de Tests

**Implementación inicial (2025-11-08):**

```
✓ src/types/hateoas.test.ts (18 tests) 45ms
  ✓ findLink (3 tests)
  ✓ hasLink (3 tests)
  ✓ getLinksByMethod (2 tests)
  ✓ hasActions (3 tests)
  ✓ LinkRelationship constants (1 test)
  ✓ Philosophy (1 test)

✓ src/components/HateoasActions.test.tsx (12 tests) 156ms
  ✓ Component rendering (10 tests)
  ✓ Philosophy (1 test)

Test Files: 2 passed (2)
Tests: 30 passed (30)
Duration: 1.2s
```

### Exclusiones de Cobertura

Excluir de cobertura:

- `node_modules/`
- `src/test/` (utilidades de test)
- `*.test.ts`, `*.test.tsx` (archivos de test mismos)

**Justificación:** Solo medir cobertura de código de producción.

---

## Decisiones Relacionadas

- [ADR-014](014-react-frontend-shared.md) - Elección frontend React (base para este testing)
- [ADR-015](015-jest-testing-framework.md) - Jest para backend Node.js (contexto diferente)
- [ADR-016](016-testing-strategy-all-pilots.md) - Estrategia general de testing
- [ADR-032](032-adopt-hateoas-pattern.md) - Patrón HATEOAS (qué estamos testeando)

---

## Referencias

- [Vitest Official Docs](https://vitest.dev/) - Documentación del framework
- [Testing Library React](https://testing-library.com/react) - Guía testing componentes
- [Vite Testing Guide](https://vitejs.dev/guide/features.html#testing) - Integración Vite + testing
- [Vitest vs Jest](https://vitest.dev/guide/comparisons.html#jest) - Guía comparativa
- [Why Vitest](https://vitest.dev/guide/why.html) - Justificación de creadores

---

## Actualizaciones de Estado

**2025-11-08:** ADR creado, implementación completada (30/30 tests pasando)
