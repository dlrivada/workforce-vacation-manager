# ADR-031: Migración a TypeScript para piloto-NodeJs

**Estado:** Aceptado

**Fecha:** 2024-11-08

**Decisores:** Tech Lead, Equipo Node.js

**Historia Técnica:** Mejorar calidad de código, mantenibilidad y detectar errores en tiempo de compilación en piloto-NodeJs

---

## Contexto

El piloto-NodeJs fue inicialmente prototipado en JavaScript plano para desarrollo rápido. A medida que la base de código creció, surgieron varios puntos de dolor:

**Problemas con JavaScript Plano:**

- **Sin Type Safety**: Errores en runtime por typos, tipos incorrectos, propiedades undefined
- **Soporte IDE Pobre**: Autocompletado limitado, refactorización y navegación
- **Carga de Documentación**: Comentarios JSDoc inconsistentes y a menudo desincronizados
- **Riesgo de Refactorización**: Sin compilador para detectar cambios que rompen código
- **Problemas de Integración**: Difícil verificar contratos entre módulos

**Ejemplo de Bug de JavaScript:**

```javascript
// Bug: dept_id es string, pero código espera número
function allocateDay(empId, deptId, day) {
  if (deptId > 100) {  // ¡Siempre true si deptId es "042"!
    // ...
  }
}
```

Este bug compila bien pero falla en runtime.

Fuerzas en juego:

- **Requisitos de negocio**: Sistema debe ser confiable y mantenible
- **Capacidades del equipo**: Equipo familiarizado con JavaScript, aprender TypeScript es incremental
- **Restricciones técnicas**: Necesidad de mejores herramientas para refactorización y navegación de código
- **Objetivo de comparación**: Piloto-Net usa C# (fuertemente tipado), comparación justa requiere TypeScript
- **Mantenibilidad**: Base de código creciendo, type safety reduce bugs

---

## Decisión

Migrar piloto-NodeJs de JavaScript a TypeScript con configuración estricta:

**Configuración de TypeScript:**

```json
{
  "compilerOptions": {
    "target": "ES2022",
    "module": "commonjs",
    "lib": ["ES2022"],
    "strict": true,
    "esModuleInterop": true,
    "skipLibCheck": true,
    "forceConsistentCasingInFileNames": true,
    "resolveJsonModule": true,
    "noImplicitAny": true,
    "strictNullChecks": true,
    "strictFunctionTypes": true,
    "strictPropertyInitialization": true,
    "noUnusedLocals": true,
    "noUnusedParameters": true,
    "noImplicitReturns": true,
    "noFallthroughCasesInSwitch": true
  }
}
```

**Estrategia de Migración:**

1. Instalar TypeScript y definiciones de tipos (`@types/node`, `@types/express`)
2. Renombrar archivos `.js` a `.ts` progresivamente (no todos a la vez)
3. Corregir errores de tipo incrementalmente
4. Habilitar opciones de compilador más estrictas a medida que código mejora
5. Añadir definiciones de tipos para modelos de dominio
6. Configurar pipeline de build para compilar TypeScript → JavaScript

**Definiciones de Tipos para Dominio:**

```typescript
// src/models/types.ts
export interface Employee {
  id: string;
  name: string;
  dept_id: string;
  email: string;
}

export interface DaySlot {
  id: number;
  day: Date;
  dept_id: string;
  allocated_count: number;
  capacity: number;
}

export interface AllocationRequest {
  emp_id: string;
  dept_id: string;
  day: Date;
  correlation_id: string;
  idempotency_key: string;
}
```

**Beneficios:**

- Detección de errores en tiempo de compilación
- Mejor autocompletado IDE y refactorización
- Código auto-documentado (tipos como documentación)
- Onboarding más fácil para nuevos miembros del equipo
- Detectar problemas de integración tempranamente

---

## Consecuencias

### Consecuencias Positivas

- **Detectados 12 Bugs Durante Migración**: Errores de tipo revelaron bugs ocultos antes de llegar a producción
- **Mejor Soporte IDE**: Autocompletado de VSCode, go-to-definition, herramientas de refactorización funcionan perfectamente
- **Desarrollo Más Rápido**: Menos tiempo debugeando errores de tipo en runtime
- **Auto-Documentado**: Firmas de función muestran tipos esperados claramente
- **Confianza en Refactorización**: Compilador detecta cambios que rompen código inmediatamente
- **Satisfacción del Equipo**: Desarrolladores prefieren TypeScript después de curva de aprendizaje

**Bugs Encontrados:**

1. ID de departamento a veces string, a veces número (inconsistente)
2. Parámetro de fecha tipado como string pero usado como objeto Date
3. Checks de null faltantes causaron errores "Cannot read property of undefined"
4. Función callback tenía firma incorrecta
5. Objeto de configuración tenía typo en nombre de propiedad
6. Método de array retornaba tipo incorrecto
7-12. Varios desajustes de tipo similares

### Consecuencias Negativas

- **Paso de Build Requerido**: Necesidad de compilar TypeScript → JavaScript (mitigado por build automatizado)
- **Curva de Aprendizaje**: 1-2 semanas para que equipo aprenda básicos de TypeScript (mitigado por adopción incremental)
- **Tiempo de Migración Inicial**: 3-4 días para migrar base de código (costo único)
- **Definiciones de Tipos**: Algunos paquetes npm carecen de definiciones de tipos (mitigado por paquetes @types de comunidad)

### Consecuencias Neutrales

- **Boilerplate**: Algunas anotaciones de tipo se sienten verbosas (pero proporcionan valor)
- **Tiempo de Build**: ~2 segundos de compilación (negligible)

---

## Alternativas Consideradas

### Alternativa 1: Quedarse con JavaScript + JSDoc

**Pros:**

- Sin migración requerida
- Sin paso de build
- Familiar para todos los desarrolladores
- Bundle size más pequeño

**Cons:**

- JSDoc es opcional y a menudo se desincroniza
- Sin verificación en tiempo de compilación
- Soporte IDE pobre comparado con TypeScript
- Errores en runtime siguen siendo problema
- Verificación manual de tipos es propensa a errores

**Por qué se rechazó:** TypeScript proporciona mucho mejor type safety y herramientas

### Alternativa 2: Flow (Sistema de Tipos de Facebook)

**Pros:**

- Similar a TypeScript
- Tipado gradual como TypeScript
- Buen soporte IDE

**Cons:**

- Comunidad más pequeña que TypeScript
- Menos soporte de herramientas
- Menos definiciones de tipos disponibles
- Facebook está eliminando Flow a favor de TypeScript

**Por qué se rechazó:** TypeScript tiene mejor ecosistema y soporte de comunidad

### Alternativa 3: ReasonML/ReScript

**Pros:**

- Sistema de tipos incluso más fuerte que TypeScript
- Basado en OCaml (programación funcional)
- Excelente inferencia de tipos

**Cons:**

- Sintaxis diferente de JavaScript (curva de aprendizaje pronunciada)
- Ecosistema mucho más pequeño
- Más difícil contratar desarrolladores
- Excesivo para este proyecto

**Por qué se rechazó:** Demasiado diferente de JavaScript, equipo necesitaría meses para aprender

### Alternativa 4: Mantener JavaScript, Añadir Validación en Runtime

**Pros:**

- Sin migración
- Validación en runtime detecta errores
- Librerías como Joi, Yup, Zod disponibles

**Cons:**

- Solo detecta errores en runtime (demasiado tarde)
- Overhead de rendimiento de validación
- Aún sin soporte IDE
- Código de validación es boilerplate extra

**Por qué se rechazó:** Verificación en tiempo de compilación es mucho mejor que validación en runtime

---

## Notas de Implementación

- Instalado TypeScript: `npm install --save-dev typescript @types/node @types/express`
- Creado `tsconfig.json` con configuración estricta
- Archivos migrados incrementalmente en 4 días:
  - Día 1: Modelos y tipos
  - Día 2: Controllers
  - Día 3: Services
  - Día 4: Tests y utilidades
- Scripts de `package.json` actualizados:

  ```json
  {
    "scripts": {
      "build": "tsc",
      "dev": "ts-node-dev src/index.ts",
      "start": "node dist/index.js"
    }
  }
  ```

- Docker configurado para buildear TypeScript durante creación de imagen
- Todos los 32 tests actualizados a TypeScript

**Timeline:**

- Día 1: Instalar TypeScript, configurar tsconfig.json
- Día 2-3: Migrar código existente a TypeScript
- Día 4: Corregir errores de tipo y bugs encontrados
- Día 5: Actualizar tests y CI/CD

**Dependencias:**

- Node.js 20+
- TypeScript 5.0+
- ts-node-dev para desarrollo

---

## Decisiones Relacionadas

- [ADR-015](015-jest-testing-framework.md) - Jest funciona perfectamente con TypeScript
- [ADR-013](013-split-typeorm-for-nodejs.md) - TypeORM proporciona excelente soporte TypeScript
- [ADR-012](012-split-mysql-for-nodejs.md) - Integración MySQL + TypeScript

---

## Referencias

- [Documentación de TypeScript](https://www.typescriptlang.org/docs/)
- [Manual de TypeScript](https://www.typescriptlang.org/docs/handbook/intro.html)
- [ts-node-dev para Desarrollo](https://github.com/wclr/ts-node-dev)
- [DefinitelyTyped (paquetes @types)](https://github.com/DefinitelyTyped/DefinitelyTyped)
