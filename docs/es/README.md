# Sistema de Asignación de Vacaciones - Comparativa de Pilotos

[![CodeQL](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/codeql.yml/badge.svg)](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/codeql.yml)
[![SBOM](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/sbom.yml/badge.svg)](https://github.com/dlrivada/workforce-vacation-manager/actions/workflows/sbom.yml)
[![Dependabot](https://img.shields.io/badge/Dependabot-Enabled-025E8C?logo=dependabot&logoColor=white)](https://docs.github.com/code-security/dependabot)

**Versión:** 1.0
**Fecha:** Octubre 2025
**Estado:** Evaluación Lista para Producción

---

## Resumen Ejecutivo

Este proyecto piloto evalúa dos stacks tecnológicos modernos para implementar un sistema de asignación de vacaciones con alta concurrencia. Ambas implementaciones demuestran calidad de código lista para producción y resuelven el desafío complejo de reserva concurrente de slots de vacaciones sin conflictos.

### Contexto de Negocio

La gestión de vacaciones de empleados requiere:

- **Alta Disponibilidad:** El sistema debe manejar solicitudes concurrentes de múltiples empleados
- **Integridad de Datos:** Prevenir reservas duplicadas de slots de vacaciones
- **Escalabilidad:** Soportar un número creciente de empleados y períodos
- **Rendimiento:** Tiempos de respuesta rápidos incluso bajo carga

### Implementaciones Piloto

| Piloto | Stack Tecnológico | Estado |
|--------|-------------------|---------|
| **Node.js** | Node.js + TypeScript + MySQL | ✅ Listo para Producción |
| **.NET** | .NET 9 + C# + PostgreSQL | ✅ Listo para Producción |

Ambas implementaciones resuelven exitosamente el problema de negocio core con diferentes enfoques arquitectónicos.

---

## Hallazgos Clave

### Requisitos Funcionales: ✅ Ambos Pasan

Ambos pilotos implementan correctamente:

- ✅ Asignación de slots de vacaciones (día y semana)
- ✅ Control de concurrencia (previene reservas duplicadas)
- ✅ Idempotencia (solicitudes duplicadas manejadas de forma segura)
- ✅ Integridad de datos (no se detectaron condiciones de carrera)
- ✅ Registro de auditoría (trazabilidad completa)

### Evaluación de Rendimiento

**Resultados de Pruebas de Carga (200 req/s sostenidos):**

| Métrica | Piloto Node.js | Piloto .NET |
|---------|----------------|-------------|
| Latencia Media | ~22ms | ~5.5ms |
| Latencia P99 | ~51ms | ~14ms |
| Tasa de Éxito | 100% | 100% |
| Errores | 0 | 0 |

**Observaciones Clave:**

- Ambas implementaciones mantienen 100% de tasa de éxito bajo carga
- No se detectó corrupción de datos ni condiciones de carrera en ninguna implementación
- Ambas demuestran estabilidad lista para producción

### Arquitectura Técnica

**Piloto Node.js:**

- Arquitectura asíncrona, basada en eventos
- MySQL con TypeORM para acceso a datos
- Express.js para manejo de HTTP

**Piloto .NET:**

- Arquitectura multi-hilo, compilada
- PostgreSQL con Dapper para acceso a datos
- ASP.NET Core para manejo de HTTP

Ambas arquitecturas son soluciones probadas de nivel empresarial.

---

## Recomendaciones

### Para Equipos Técnicos

Ambos códigos base demuestran:

- Clara separación de responsabilidades
- Manejo apropiado de errores
- Logging comprehensivo
- Buena cobertura de tests
- Calidad de código lista para producción

### Para Tomadores de Decisiones

**Los criterios de selección deben considerar:**

1. **Experiencia del Equipo:** ¿Qué stack conoce mejor su equipo?
2. **Infraestructura Existente:** ¿Qué sistemas de base de datos ya están en uso?
3. **Necesidades de Integración:** ¿Qué sistemas necesitan integrarse con este servicio?
4. **Mantenimiento a Largo Plazo:** ¿Quién mantendrá este código?

**Ambas soluciones son técnicamente sólidas.** La elección depende del contexto organizacional más que de limitaciones técnicas.

---

## Estructura de Documentación

### Para Audiencias Técnicas

- `/en/architecture/` - Diseño del sistema y patrones
- `/en/guides/` - Guías de implementación
- `/en/benchmarks/` - Análisis de rendimiento

### Para Lectores en Español

- `/es/` - Documentación completa en español

---

## Próximos Pasos

1. **Revisar** la documentación técnica del stack elegido
2. **Evaluar** contra la experiencia de su equipo
3. **Considerar** la integración con sistemas existentes
4. **Planificar** la estrategia de migración desde Pilot-0

---

## Política de cobertura de tests

- La cobertura mide la lógica core (asignación de días/semana, idempotencia, locking, validaciones).
- No se contabiliza boilerplate: Program/Startup, Endpoints/Controllers, Middleware, Observabilidad/Telemetry, Configuration, Data (bootstrap), Models (POCOs) y utilidades de arranque.
- Node: el badge usa solo pruebas unitarias de servicios; controladores/infra están excluidos.
- .NET: el badge usa Coverlet + ReportGenerator filtrando `VacationApi.Services.*`.

## Seguridad y Cumplimiento

- Análisis de seguridad de código: CodeQL (ver badges del repo)
- Actualizaciones de dependencias: Dependabot
- Generación de SBOM: CycloneDX (ver badge del workflow)
- Cómo está configurada la seguridad en CI: [Guía de Seguridad CI](./guides/SECURITY_CI.md)

---

## Contacto Técnico

Para preguntas técnicas detalladas, consulte:

- Carpeta `architecture/` para diseño del sistema
- Carpeta `guides/` para detalles de implementación
- Comentarios en el código para funcionalidad específica

Ambas implementaciones están extensamente documentadas con comentarios inline que explican el "porqué" detrás de las decisiones clave.
