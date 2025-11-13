# Mapa de Documentación - Proyecto Piloto de Asignación de Vacaciones

**Última Actualización:** 12 de noviembre de 2025
**Idioma:** Español
**Versión:** 2.3

Este documento proporciona un mapa completo de toda la documentación disponible para el Proyecto Piloto de Asignación de Vacaciones.

---

## Navegación Rápida

```mermaid
mindmap
  root((Documentación))
    Primeros Pasos
      README
      Resumen Ejecutivo
      Inicio Rápido
    Arquitectura
      Visión General del Sistema
      Problemas Pilot-0
      Patrones de Diseño
    Guías de Implementación
      Despliegue
      Pruebas
      Pruebas de Rendimiento
      Configuración HTTP/3
    Resultados y Benchmarks
      Resultados de Rendimiento
      Reportes de Pruebas
    Estándares
      Documentación de Código
      Observabilidad
```

---

## 📚 Estructura de la Documentación

### Nivel Raíz

| Documento | Descripción | Audiencia |
|----------|-------------|----------|
| [README.md](../README.md) | Visión general e introducción al proyecto | Todos |
| [RESUMEN_EJECUTIVO.md](../executive/RESUMEN_EJECUTIVO.md) | Resumen de alto nivel para tomadores de decisiones | Ejecutivos, Gerentes |
| [GUION_LIDERAZGO.md](../executive/GUION_LIDERAZGO.md) | **Metodología completa del proyecto desde análisis del problema hasta solución lista para producción** | Líderes de Ingeniería, Gerentes de Proyecto, Desarrolladores Senior en transición a liderazgo |

---

## 🏗️ Documentación de Arquitectura

**Ubicación:** `/docs/es/architecture/`

| Documento | Descripción | Temas Clave |
|----------|-------------|------------|
| [OVERVIEW.md](../architecture/OVERVIEW.md) | Arquitectura completa del sistema | Control de concurrencia, Estrategia de bloqueo, Modelo de datos, Patrones de diseño |
| [STACK_EVOLUTION.md](../architecture/STACK_EVOLUTION.md) | Evolución del stack tecnológico y toma de decisiones del Tech Lead | Progresión MEAN→TypeScript→.NET, Maduración del equipo, Análisis ROI |
| [PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md) | Problemas encontrados en Pilot-0 y soluciones | Condiciones de carrera, Idempotencia, Atomicidad, Registro de auditoría |
| [PARALELISMO_VS_CONCURRENCIA.md](../architecture/PARALELISMO_VS_CONCURRENCIA.md) | Aclara paralelismo en .NET vs concurrencia en Node | ThreadPool, Event loop, Uso de hardware |
| [ARQUITECTURA_FUNCIONAL_PURA.md](../architecture/ARQUITECTURA_FUNCIONAL_PURA.md) | Arquitectura funcional pura con LanguageExt (.NET) | Functional Core/Imperative Shell, Railway-oriented programming, Patrón decorador |
| [TESTING_FUNCIONAL_AVANZADO.md](../architecture/TESTING_FUNCIONAL_AVANZADO.md) | Técnicas avanzadas de testing funcional (.NET) | Mutation testing, Snapshot testing, Integration benchmarks, Property-based testing |
| [PATRON_DECORADOR.md](../architecture/PATRON_DECORADOR.md) | Implementación del patrón decorador (.NET) | 11 decoradores para cross-cutting concerns, Inyección de dependencias con Scrutor |
| [PATRON_CQRS.md](../architecture/PATRON_CQRS.md) | Implementación del patrón CQRS (.NET) | Separación Command/Query, Handlers, Pipeline de validación |

**Lo que Aprenderás:**

- Cómo el bloqueo pesimista previene las condiciones de carrera
- Por qué la idempotencia es crítica para la confiabilidad de la red
- Patrón de confirmación de dos fases para asignaciones de semanas
- Modelo de datos completo y máquinas de estado

**Diagramas Incluidos:**

- Arquitectura de componentes del sistema
- Diagramas de secuencia para flujos de asignación
- Máquinas de estado para estados de slots
- Arquitectura de despliegue
- Flujos de manejo de errores

---

## 🚀 Guías de Implementación

**Ubicación:** `/docs/es/guides/`

### Guía de Despliegue

**Archivo:** [../guides/DEPLOYMENT.md](../guides/DEPLOYMENT.md)

### Guía de Pruebas

**Archivo:** [../guides/TESTING.md](../guides/TESTING.md)

**Cubre metodologías comprehensivas de testing:**

- **Tests Unitarios** - 55 tests cubriendo lógica de negocio core
- **Tests de Integración** - 30 tests para endpoints API y operaciones de base de datos
- **Tests de Decoradores** - 55 tests para cross-cutting concerns
- **Tests de Contrato** - 8 tests asegurando cumplimiento de interfaces
- **Property-Based Testing** - FsCheck para validación de propiedades universales
- **Snapshot Testing** - Verify para detección de regresiones
- **Mutation Testing** - Stryker.NET para efectividad de tests (90%+ mutation score)
- **Benchmarking de Rendimiento** - BenchmarkDotNet para micro-benchmarks
- **Tests de Carga** - Artillery para stress testing

**Total: 258 tests pasando con 84.1% de cobertura de código en piloto-Net**

### Guía de Pruebas de Rendimiento

**Archivo:** [../guides/performance-testing.md](../guides/performance-testing.md)

### Guía de Implementación HTTP/3

**Archivo:** [../guides/HTTP3_IMPLEMENTATION.md](../guides/HTTP3_IMPLEMENTATION.md)

### Gira de Onboarding

**Archivo:** [../guides/GIRA_ONBOARDING.md](../guides/GIRA_ONBOARDING.md)

### Guía de Seguridad en CI

**Archivo:** [../guides/SECURITY_CI.md](../guides/SECURITY_CI.md)

### Guía Avanzada de LanguageExt

**Archivo:** [../guides/LANGUAGEEXT_AVANZADO.md](../guides/LANGUAGEEXT_AVANZADO.md)

**Cubre:** Either, Option, Try, Validation, Railway-oriented programming, TryAsync, Eff, Reader monad, Memoization

### Inyección de Dependencias con Scrutor

**Archivo:** [../guides/INYECCION_DEPENDENCIAS_SCRUTOR.md](../guides/INYECCION_DEPENDENCIAS_SCRUTOR.md)

**Cubre:** Registro automático de decoradores, Escaneo de ensamblados, Orden de decoradores, Migración desde DI manual

---

## 📊 Benchmarks y Resultados

**Ubicación:** `/docs/es/benchmarks/`

### Resultados de Rendimiento

**Archivo:** [../benchmarks/RESULTADOS_RENDIMIENTO.md](../benchmarks/RESULTADOS_RENDIMIENTO.md)

---

## 📖 Estándares y Mejores Prácticas

### Estándares de Documentación de Código

**Archivo:** [../standards/CODE_DOCUMENTATION_STANDARDS.md](../standards/CODE_DOCUMENTATION_STANDARDS.md)

### Guía de Observabilidad

**Archivo:** [../observability/overview.md](../observability/overview.md)

---

## 🗂️ Por Rol de Usuario

### Para Desarrolladores

1. [../README.md](../README.md) - Visión general del proyecto
2. [../architecture/OVERVIEW.md](../architecture/OVERVIEW.md) - Diseño del sistema
3. [../standards/CODE_DOCUMENTATION_STANDARDS.md](../standards/CODE_DOCUMENTATION_STANDARDS.md) - Estándares de codificación
4. [../guides/DEPLOYMENT.md](../guides/DEPLOYMENT.md) - Configuración local
5. [../guides/TESTING.md](../guides/TESTING.md) - Ejecutar pruebas

### Para DevOps/SRE

1. [../guides/DEPLOYMENT.md](../guides/DEPLOYMENT.md) - Procedimientos de despliegue
2. [../observability/overview.md](../observability/overview.md) - Configuración de monitoreo
3. [../guides/performance-testing.md](../guides/performance-testing.md) - Líneas base de rendimiento

### Para Arquitectos y Tech Leads

1. [../executive/GUION_LIDERAZGO.md](../executive/GUION_LIDERAZGO.md) - **Metodología completa del proyecto, proceso de toma de decisiones y gobierno técnico** (50+ páginas)
2. [../executive/RESUMEN_EJECUTIVO.md](../executive/RESUMEN_EJECUTIVO.md) - Visión general de alto nivel
3. [../architecture/STACK_EVOLUTION.md](../architecture/STACK_EVOLUTION.md) - Evolución del stack tecnológico y toma de decisiones del Tech Lead
4. [../architecture/OVERVIEW.md](../architecture/OVERVIEW.md) - Arquitectura completa
5. [../architecture/PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md) - Decisiones de diseño
6. [../architecture/PARALELISMO_VS_CONCURRENCIA.md](../architecture/PARALELISMO_VS_CONCURRENCIA.md) - Paralelismo vs Concurrencia
7. [../benchmarks/RESULTADOS_RENDIMIENTO.md](../benchmarks/RESULTADOS_RENDIMIENTO.md) - Análisis de rendimiento

### Para Tomadores de Decisiones

1. [../executive/RESUMEN_EJECUTIVO.md](../executive/RESUMEN_EJECUTIVO.md) - Contexto de negocio
2. [../benchmarks/PERFORMANCE_RESULTS.md](../benchmarks/PERFORMANCE_RESULTS.md) - Resultados de pruebas
3. [../README.md](../README.md) - Comparación de tecnologías

---

## 🎯 Temas de Arquitectura Avanzada (Piloto .NET)

El piloto .NET demuestra patrones arquitectónicos de nivel empresarial:

### CQRS (Command Query Responsibility Segregation)

- Primario: [../architecture/PATRON_CQRS.md](../architecture/PATRON_CQRS.md)
- Implementación: Separación clara de operaciones de lectura/escritura
- Beneficios: Mejor mantenibilidad, escalabilidad, facilidad de testing

### Programación Funcional con LanguageExt

- Primario: [../architecture/ARQUITECTURA_FUNCIONAL_PURA.md](../architecture/ARQUITECTURA_FUNCIONAL_PURA.md)
- Guía: [../guides/LANGUAGEEXT_AVANZADO.md](../guides/LANGUAGEEXT_AVANZADO.md)
- Patrones: Railway-oriented programming, Either<Error, T>, funciones puras
- Beneficios: Manejo explícito de errores, razonamiento más fácil, sin efectos secundarios

### Patrón Decorator con Scrutor

- Primario: [../architecture/PATRON_DECORADOR.md](../architecture/PATRON_DECORADOR.md)
- Guía: [../guides/INYECCION_DEPENDENCIAS_SCRUTOR.md](../guides/INYECCION_DEPENDENCIAS_SCRUTOR.md)
- Implementación: 11 decoradores para cross-cutting concerns
- Beneficios: Mínima duplicación de código, fácil añadir/remover comportamientos

### Metodologías de Testing Avanzadas

- Primario: [../architecture/TESTING_FUNCIONAL_AVANZADO.md](../architecture/TESTING_FUNCIONAL_AVANZADO.md)
- Guía: [../guides/TESTING.md](../guides/TESTING.md)
- Técnicas: Property-based (FsCheck), Mutation (Stryker.NET), Snapshot (Verify)
- Métricas: 258 tests, 84.1% cobertura, 90%+ mutation score

---

## 🔎 Por Tema

### Control de Concurrencia

- Primario: [../architecture/OVERVIEW.md](../architecture/OVERVIEW.md)
- Profundización: [../architecture/PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md)
- Validación: [../benchmarks/RESULTADOS_RENDIMIENTO.md](../benchmarks/RESULTADOS_RENDIMIENTO.md)

### Paralelismo vs Concurrencia

- Comparativa: [../architecture/PARALELISMO_VS_CONCURRENCIA.md](../architecture/PARALELISMO_VS_CONCURRENCIA.md)
- Observabilidad: [../observability/overview.md](../observability/overview.md)

### Idempotencia

- Primario: [../architecture/OVERVIEW.md](../architecture/OVERVIEW.md)
- Profundización: [../architecture/PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md)
- Validación: [../benchmarks/RESULTADOS_RENDIMIENTO.md](../benchmarks/RESULTADOS_RENDIMIENTO.md)

### Asignaciones de Semanas

- Primario: [../architecture/OVERVIEW.md](../architecture/OVERVIEW.md)
- Profundización: [../architecture/PILOT0_PROBLEMS.md](../architecture/PILOT0_PROBLEMS.md)
- Validación: [../benchmarks/RESULTADOS_RENDIMIENTO.md](../benchmarks/RESULTADOS_RENDIMIENTO.md)

### Optimización de Rendimiento

- Primario: [../guides/performance-testing.md](../guides/performance-testing.md)
- HTTP/3: [../guides/HTTP3_IMPLEMENTATION.md](../guides/HTTP3_IMPLEMENTATION.md)
- Resultados: [../benchmarks/RESULTADOS_RENDIMIENTO.md](../benchmarks/RESULTADOS_RENDIMIENTO.md)

---

## 🌐 Versiones de Idioma

| Inglés | Español |
|--------|---------|
| `/docs/en/` | `/docs/es/` |

---

## 🧾 Cumplimiento y Procedencia

- [../provenance/PROCEDENCIA.md](../provenance/PROCEDENCIA.md) — Registro de procedencia (clean-room).
- [../guides/SECURITY_CI.md](../guides/SECURITY_CI.md) — Guía de seguridad en CI: CodeQL, Dependabot y SBOM.

---

**Para la versión en inglés de este mapa, ver:** [../../en/maps/DOCUMENTATION_MAP.md](../../en/maps/DOCUMENTATION_MAP.md)
