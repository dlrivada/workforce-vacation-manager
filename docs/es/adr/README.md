# Registros de Decisiones Arquitectónicas (ADR)

Este directorio contiene los Registros de Decisiones Arquitectónicas (ADR) para el Proyecto Piloto de Asignación de Vacaciones.

## ¿Qué es un ADR?

Un Registro de Decisión Arquitectónica (ADR) captura una decisión arquitectónica importante tomada junto con su contexto y consecuencias.

## Formato de ADR

Cada ADR sigue esta estructura:

- **Título**: Frase corta imperativa en tiempo presente
- **Estado**: Propuesto, Aceptado, Obsoleto, Reemplazado
- **Contexto**: ¿Cuál es el problema que estamos viendo que motiva esta decisión?
- **Decisión**: ¿Cuál es el cambio que estamos proponiendo y/o haciendo?
- **Consecuencias**: ¿Qué se vuelve más fácil o más difícil de hacer debido a este cambio?

## Índice de ADR (Orden Cronológico)

> **Nota**: Los ADRs están numerados cronológicamente según la línea temporal de decisiones, no el orden de descubrimiento.

### Fase 1: Fundamentos de Infraestructura (Septiembre 2024)

| ADR | Título | Estado | Fecha | Alcance |
|-----|--------|--------|-------|---------|
| [ADR-001](001-docker-deployment.md) | Usar Docker para Despliegue Consistente | ✅ Aceptado | 2024-09-10 | Todos los Pilotos |
| [ADR-002](002-observability-stack.md) | Selección de Stack de Observabilidad | ✅ Aceptado | 2024-09-15 | Todos los Pilotos |
| [ADR-003](003-api-contract-design.md) | Diseño de Contrato de API RESTful | ✅ Aceptado | 2024-09-20 | Todos los Pilotos |
| [ADR-004](004-3-tier-monolithic-architecture.md) | Adoptar Arquitectura Monolítica de 3 Capas | ✅ Aceptado | 2024-09-25 | Todos los Pilotos |

### Fase 2: Patrones Core (Septiembre-Octubre 2024)

| ADR | Título | Estado | Fecha | Alcance |
|-----|--------|--------|-------|---------|
| [ADR-005](005-use-pessimistic-locking.md) | Usar Bloqueo Pesimista para Control de Concurrencia | ✅ Aceptado | 2024-10-01 | NodeJs, .NET |
| [ADR-006](006-implement-idempotency-pattern.md) | Implementar Patrón de Idempotencia para Reintentos Seguros | ✅ Aceptado | 2024-10-05 | NodeJs, .NET |
| [ADR-007](007-two-phase-commit-for-weeks.md) | Usar Confirmación de Dos Fases para Asignaciones de Semana | ✅ Aceptado | 2024-10-10 | NodeJs, .NET |
| [ADR-008](008-complete-audit-trail.md) | Implementar Pista de Auditoría Completa | ✅ Aceptado | 2024-10-15 | NodeJs, .NET |

### Fase 3: Implementación Base Pilot-0 (Septiembre 2024)

| ADR | Título | Estado | Fecha | Enfoque |
|-----|--------|--------|-------|---------|
| [ADR-009](009-mongodb-for-pilot0.md) | Selección de MongoDB para Pilot-0 | ✅ Aceptado | 2024-09-01 | Base de Datos |
| [ADR-010](010-nodejs-platform-pilot0.md) | Plataforma Node.js 18 para Pilot-0 | ✅ Aceptado | 2024-09-01 | Plataforma |
| [ADR-011](011-express-framework-nodejs.md) | Framework Express para Pilotos Node.js | ✅ Aceptado | 2024-09-05 | Framework Web |

### Fase 4: Modernización Pilot-NodeJs (Noviembre-Diciembre 2024)

| ADR | Título | Estado | Fecha | Enfoque |
|-----|--------|--------|-------|---------|
| [ADR-012](012-split-mysql-for-nodejs.md) | Selección de MySQL para piloto-NodeJs | ✅ Aceptado | 2024-11-10 | Base de Datos |
| [ADR-013](013-split-typeorm-for-nodejs.md) | Selección de TypeORM para piloto-NodeJs | ✅ Aceptado | 2024-12-05 | ORM |
| [ADR-014](014-react-frontend-shared.md) | Framework Frontend React + Vite | ✅ Aceptado | 2024-11-25 | Frontend |
| [ADR-015](015-jest-testing-framework.md) | Framework de Testing Jest para piloto-NodeJs | ✅ Aceptado | 2024-12-01 | Testing |
| [ADR-016](016-testing-strategy-all-pilots.md) | Estrategia de Testing Comprehensiva | ✅ Aceptado | 2024-11-20 | Testing |

### Fase 5: Implementación Avanzada Pilot-.NET (Enero-Febrero 2025)

| ADR | Título | Estado | Fecha | Enfoque |
|-----|--------|--------|-------|---------|
| [ADR-017](017-dotnet10-csharp13-platform.md) | Plataforma .NET 10 Preview + C# 13 | ✅ Aceptado | 2025-01-05 | Plataforma |
| [ADR-018](018-split-postgresql-for-dotnet.md) | Selección de PostgreSQL para piloto-Net | ✅ Aceptado | 2025-01-08 | Base de Datos |
| [ADR-019](019-minimal-apis-dotnet.md) | Minimal APIs para ASP.NET Core | ✅ Aceptado | 2025-01-08 | Framework Web |
| [ADR-020](020-split-dapper-for-dotnet.md) | Micro-ORM Dapper para piloto-Net | ✅ Aceptado | 2025-01-12 | ORM |
| [ADR-021](021-xunit-testing-framework-dotnet.md) | Framework de Testing xUnit para piloto-Net | ✅ Aceptado | 2025-01-15 | Testing |
| [ADR-022](022-http-files-api-testing.md) | Archivos .http para Testing Manual de API | ✅ Aceptado | 2025-01-20 | Herramientas de Desarrollo |
| [ADR-023](023-adopt-cqrs-pattern.md) | Patrón CQRS para Separación Command/Query | ✅ Aceptado | 2025-01-22 | Arquitectura |
| [ADR-024](024-decorator-pattern-cross-cutting.md) | Patrón Decorator para Concerns Transversales | ✅ Aceptado | 2025-01-25 | Arquitectura |
| [ADR-025](025-blazor-wasm-dotnet.md) | Frontend Blazor WebAssembly para piloto-Net | ✅ Aceptado | 2025-01-25 | Frontend |
| [ADR-026](026-scrutor-decorator-pattern.md) | Scrutor para Registro Automático de Decoradores | ✅ Aceptado | 2025-01-28 | Arquitectura |
| [ADR-027](027-fscheck-property-based-testing.md) | FsCheck para Property-Based Testing | ✅ Aceptado | 2025-01-30 | Testing |
| [ADR-028](028-stryker-mutation-testing.md) | Stryker.NET para Mutation Testing | ✅ Aceptado | 2025-02-01 | Testing |
| [ADR-029](029-http3-support-dotnet.md) | Soporte HTTP/3 (QUIC) en Piloto .NET | ✅ Aceptado | 2025-01-10 | Rendimiento |
| [ADR-030](030-adopt-languageext-functional-programming.md) | LanguageExt para Programación Funcional | ✅ Aceptado | 2025-02-05 | Arquitectura |
| [ADR-035](035-repr-pattern-strong-typing.md) | Patrón REPR - Tipado Fuerte para Requests/Responses | ✅ Aceptado | 2025-01-09 | Arquitectura |
| [ADR-036](036-functional-mappers.md) | Mappers Funcionales para Conversiones de Tipos | ✅ Aceptado | 2025-01-09 | Arquitectura |
| [ADR-037](037-csharp-scripts-migration.md) | Migración de Scripts PowerShell a Scripts C# | ✅ Aceptado | 2025-01-09 | Herramientas de Desarrollo |

### Fase 6: Migración a TypeScript (Noviembre 2024)

| ADR | Título | Estado | Fecha | Enfoque |
|-----|--------|--------|-------|---------|
| [ADR-031](031-typescript-nodejs-pilot.md) | Migración a TypeScript para piloto-NodeJs | ✅ Aceptado | 2024-11-08 | Seguridad de Tipos |

### Fase 7: Implementación de HATEOAS (Noviembre 2025)

| ADR | Título | Estado | Fecha | Enfoque |
|-----|--------|--------|-------|---------|
| [ADR-032](032-adopt-hateoas-pattern.md) | Adoptar Patrón HATEOAS para Madurez RESTful | 📋 Propuesto | 2025-11-07 | REST Nivel 3 |
| [ADR-033](033-vitest-react-frontend-testing.md) | Vitest para Testing del Frontend React | ✅ Aceptado | 2025-11-08 | Testing |
| [ADR-034](034-bunit-blazor-component-testing.md) | bUnit para Testing de Componentes Blazor WebAssembly | ✅ Aceptado | 2025-11-08 | Testing |

## Cómo Crear un Nuevo ADR

1. Copiar la [plantilla](000-template.md)
2. Renombrar a `NNN-titulo-corto.md` donde NNN es el siguiente número
3. Completar todas las secciones
4. Enviar para revisión
5. Actualizar este índice

## Ciclo de Vida de ADR

```mermaid
stateDiagram-v2
    [*] --> Propuesto: Nuevo ADR
    Propuesto --> Aceptado: El equipo está de acuerdo
    Propuesto --> Rechazado: El equipo no está de acuerdo
    Aceptado --> Obsoleto: Ya no es relevante
    Aceptado --> Reemplazado: Reemplazado por nuevo ADR
    Rechazado --> [*]
    Obsoleto --> [*]
    Reemplazado --> [*]
```

## Documentación Relacionada

- [Resumen de Arquitectura](../architecture/OVERVIEW.md)
- [Análisis de Problemas del Piloto-0](../architecture/PILOT0_PROBLEMS.md)
- [Requisitos Funcionales](../requirements/REQUISITOS.md)
