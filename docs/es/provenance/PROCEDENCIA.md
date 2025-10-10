# Procedencia (Clean-room) — Registro

Última actualización: 2025-10-08  
Responsable: Autor del repositorio

## 0) Propósito y alcance

- Propósito: demostrar que el diseño e implementación de este repositorio se basan en principios públicos, especificación neutral y trabajo original, sin incorporar materiales de terceros.
- Alcance del repo: pilotos comparativos (.NET y Node.js) para un sistema de asignación de vacaciones con control de concurrencia, idempotencia, observabilidad y auditoría; incluye front-ends de ejemplo y stack de observabilidad compartido.

---

## 1) Especificación neutral (base de trabajo)

Descripción del problema (abstracta, sin detalles de terceros):

- Dominio: asignación de recursos escasos (vacaciones) por día/departamento/periodo.
- Invariantes principales:
  - Máximo 3 cupos por día/periodo/departamento.
  - Idempotencia por cabecera Idempotency-Key en reservas.
  - Consistencia y aislamiento transaccional para evitar overbooking.
  - Auditoría de cambios y eventos significativos.
  - Observabilidad con métricas/logs/trazas.
- Reglas de negocio (generales):
  - Rechazar la 4ª solicitud del mismo día (HTTP 409) cuando existan 3 reservas confirmadas.
  - Reintentos del cliente con la misma Idempotency-Key deben devolver el mismo resultado.
  - Ventana de apertura configurable (test de Artillery `tests/artillery/opening-window.yml`).
- Contratos de API:
  - Node.js: `piloto-NodeJs/api-specification.json`
  - .NET: `piloto-Net/api-specification.json`
- Exclusiones: no se replica diseño, nombres o estructuras de ningún sistema tercero.

Fuentes públicas en las que se apoya la especificación (ejemplos):

- ACID y bloqueo pesimista (documentación de MySQL/PostgreSQL/SQLite).
- Patrones de idempotencia HTTP (blogs de vendors, guías de API).
- Observabilidad (Prometheus, Grafana, Loki, Jaeger, OpenTelemetry).
- Documentación oficial de Node.js/.NET y ORMs (TypeORM, Dapper; EF Core solo comparativo en documentación).

Tabla de referencias públicas:

- MySQL InnoDB Locks/Transactions — <https://dev.mysql.com/doc/refman/8.0/en/innodb-transaction-model.html> — Motivo: aislamiento/locks.
- PostgreSQL Concurrency/Transactions — <https://www.postgresql.org/docs/current/mvcc.html> — Motivo: aislamiento/locks.
- HTTP Idempotency Keys (Stripe) — <https://stripe.com/docs/idempotency> — Motivo: contrato de idempotencia.
- HTTP Idempotent Methods (MDN) — <https://developer.mozilla.org/en-US/docs/Glossary/Idempotent> — Motivo: contexto general.
- OpenTelemetry — <https://opentelemetry.io/docs/> — Motivo: trazas/métricas.
- Prometheus — <https://prometheus.io/docs/introduction/overview/> — Motivo: métricas.
- Grafana — <https://grafana.com/docs/> — Motivo: dashboards.

---

## 2) Trazabilidad de decisiones (ADRs)

ADRs relevantes:

- `docs/es/adr/001-use-pessimistic-locking.md` — Uso de bloqueo pesimista.
- `docs/es/adr/002-implement-idempotency-pattern.md` — Patrón de idempotencia.
- `docs/es/adr/003-two-phase-commit-for-weeks.md` — Orquestación para semanas.
- `docs/es/adr/004-complete-audit-trail.md` — Auditoría integral.
- `docs/es/adr/005-database-selection.md` — Selección de BD (MySQL/PostgreSQL/SQLite).
- `docs/es/adr/006-orm-vs-micro-orm.md` — Elección de ORM.
- `docs/es/adr/007-http3-support-dotnet.md` — Soporte HTTP/3 en .NET.
- `docs/es/adr/008-observability-stack.md` — Stack de observabilidad.
- `docs/es/adr/009-api-contract-design.md` — Diseño del contrato de API.
- `docs/es/adr/010-docker-deployment.md` — Despliegue Docker.
- `docs/es/adr/011-3-tier-monolithic-architecture.md` — 3 capas monolíticas.

Cada ADR incluye contexto, alternativas, decisión y referencias.

---

## 3) Contribuciones asistidas por IA

- Herramienta(s): asistente de IA para soporte de codificación.
- Modo de uso: generación a partir de especificación neutral del repo + revisión humana, sin aportar código de terceros ni materiales confidenciales.
- Evidencias: prompts disponibles bajo solicitud; commits con mensajes descriptivos; documentación de diseño (ADRs y guías) en `docs/es`.
- Proceso de revisión humana (aplicado):
  - Validación de que no se introduzcan nombres/estructuras únicas de terceros.
  - Ajuste a estándares del repo (`docs/es/standards/CODE_DOCUMENTATION_STANDARDS.md`).
  - Pruebas y documentación (`docs/es/guides/TESTING.md`).

---

## 4) Dependencias y licencias

- Licencia del repo: MIT (ver `LICENSE`).
- Dependencias principales y SBOM (pendiente inventario exacto):

| Componente | Gestor | Inventario sugerido | SBOM (opcional) |
|---|---|---|---|
| Node (piloto-NodeJs) | npm | `npm ls --json` | `npx @cyclonedx/cyclonedx-npm --json` |
| .NET (piloto-Net) | dotnet | `dotnet list package --include-transitive` | `dotnet CycloneDX` |

- Estado (pendiente de CI):
  - [ ] Dependencias auditadas.
  - [ ] Licencias compatibles verificadas.
  - [ ] SBOM generado.

---

## 5) Escaneos automáticos y seguridad

- Recomendado en CI:
  - CodeQL (código .NET y Node).
  - Secret scanning (evitar llaves/credenciales accidentales).
  - Dependabot (npm, NuGet, imágenes Docker).
- Estado (pendiente configuración CI pública):
  - [ ] CodeQL activado.
  - [ ] Secret scanning activado.
  - [ ] Dependabot activado.

---

## 6) Controles de nomenclatura y datos

- Nombres/esquemas: se usan identificadores genéricos del dominio (p. ej., `day_slots`, `audit_event`, `idempotency_key`), no nombres únicos de terceros.
- Datos: no se incorporan datos reales ni ejemplos propietarios; datos de prueba sintéticos (`tests/`, `scripts/`).

---

## 7) Declaraciones del autor

Declaro que:

- No he usado, copiado, transcrito ni adaptado código, documentación o datos de empleadores anteriores o terceros.
- No dispongo de artefactos del sistema que inspira el problema; el trabajo se basa en prácticas públicas y experiencia general.
- Puedo justificar cada decisión con fuentes públicas y razonamiento técnico.

Firma: ____________________  
Nombre: __________________  
Fecha: ____________________

---

## 8) Revisión externa (opcional)

Revisor/a sin exposición al sistema original:

- Nombre/Rol: __________________
- Alcance de la revisión: [docs, contratos, código, licencias]
- Hallazgos:
  - [ ] Sin referencias a materiales de terceros.
  - [ ] Especificación neutral consistente.
  - [ ] Licencias y dependencias en orden.
- Fecha y resultado: __________________

---

## 9) Evidencias adjuntas (índice)

- `docs/es/adr/` — ADRs de decisiones de arquitectura.
- `docs/es/` — Especificaciones, guías y comparativas.
- `piloto-NodeJs/api-specification.json` — Contrato API Node.
- `piloto-Net/api-specification.json` — Contrato API .NET.
- `tests/` — Pruebas y escenarios (incluye Artillery: `tests/artillery/opening-window.yml`).
- CI/Reportes — (pendiente) enlaces a CodeQL/Dependabot si se configuran.

### Cómo ver los SBOMs (cuando el repo esté en GitHub)

1. Ir a la pestaña "Actions" del repositorio.
2. Abrir la última ejecución del workflow "Generate SBOMs".
3. Descargar el artifact "sboms" que contiene:

- `piloto-NodeJs/sbom-node.json`
- `piloto-Net/sbom-dotnet/*.json`

---

## 10) Mantenimiento y cambios

- Frecuencia de revisión: al cerrar features importantes o mensualmente.
- Changelog de procedencia:
  - 2025-10-08 — Primera versión del registro de procedencia.
