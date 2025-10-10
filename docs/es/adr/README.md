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

## Índice de ADR

| ADR | Título | Estado | Fecha |
|-----|--------|--------|-------|
| [ADR-001](001-use-pessimistic-locking.md) | Usar Bloqueo Pesimista para Control de Concurrencia | ✅ Aceptado | 2025-10-01 |
| [ADR-002](002-implement-idempotency-pattern.md) | Implementar Patrón de Idempotencia para Reintentos Seguros | ✅ Aceptado | 2025-10-01 |
| [ADR-003](003-two-phase-commit-for-weeks.md) | Usar Confirmación de Dos Fases para Asignaciones de Semana | ✅ Aceptado | 2025-10-01 |
| [ADR-004](004-complete-audit-trail.md) | Implementar Pista de Auditoría Completa | ✅ Aceptado | 2025-10-01 |
| [ADR-005](005-database-selection.md) | Selección de Base de Datos: MySQL vs PostgreSQL | ✅ Aceptado | 2025-10-01 |
| [ADR-006](006-orm-vs-micro-orm.md) | Estrategia de ORM: TypeORM vs Dapper | ✅ Aceptado | 2025-10-01 |
| [ADR-007](007-http3-support-dotnet.md) | Habilitar Soporte HTTP/3 (QUIC) en Piloto .NET | ✅ Aceptado | 2025-10-01 |
| [ADR-008](008-observability-stack.md) | Selección de Stack de Observabilidad | ✅ Aceptado | 2025-10-01 |
| [ADR-009](009-api-contract-design.md) | Diseño de Contrato de API RESTful | ✅ Aceptado | 2025-10-01 |
| [ADR-010](010-docker-deployment.md) | Usar Docker para Despliegue Consistente | ✅ Aceptado | 2025-10-01 |
| [ADR-011](011-3-tier-monolithic-architecture.md) | Adoptar Arquitectura Monolítica de 3 Capas | ✅ Aceptado | 2025-10-06 |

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
- [Requisitos Funcionales](../Functional%20Requirements/REQUIREMENTS.md)
