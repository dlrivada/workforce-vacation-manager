# Procedencia (Clean-room) — Registro y Plantilla

Este documento sirve como registro de procedencia (origen) y evidencia de desarrollo independiente compatible con prácticas de “sala limpia”.

Última actualización: [AAAA-MM-DD]  
Responsable: [Nombre y rol]

## 0) Propósito y alcance

- Propósito: demostrar que el diseño e implementación de este repositorio se basan en principios públicos, especificación neutral y trabajo original, sin incorporar materiales de terceros.
- Alcance del repo: [breve descripción del problema, servicios y componentes incluidos].

---

## 1) Especificación neutral (base de trabajo)

Descripción del problema (abstracta, sin detalles de terceros):
- Dominio: asignación de recursos escasos (vacaciones).
- Invariantes principales: [ej. “máx. 3 cupos por día/periodo/departamento”, “idempotencia por Idempotency-Key”, etc.].
- Reglas de negocio: [listar reglas de forma general].
- Contratos de API: [enlaces a los archivos de especificación dentro del repo, p. ej. `piloto-NodeJs/api-specification.json`, `piloto-Net/api-specification.json` si aplican].
- Exclusiones: no se replica diseño, nombres o estructuras de ningún sistema tercero.

Fuentes públicas en las que se apoya la especificación:
- Principios de concurrencia y transacciones (ACID, bloqueo pesimista/aislamiento).
- Patrones de idempotencia HTTP.
- Observabilidad (métricas/logs/trazas).
- Documentación de tecnologías usadas (Node.js/.NET, DB, Prometheus/Grafana).

Tabla de referencias públicas:
- Título: [Doc/Artículo/Guía]
- URL: [https://...]
- Motivo de uso: [breve justificación]

Ejemplo:
- Título: “HTTP Idempotency Keys” — IETF Draft/Blog vendor
- URL: https://[...]
- Motivo: Definir contrato seguro de idempotencia

---

## 2) Trazabilidad de decisiones (ADRs)

Listado de ADRs relevantes y relación con la especificación:
- [ADR-0001] Título — Decisión: [resumen] — Enlace: `docs/es/adr/0001-*.md`
- [ADR-0002] Título — Decisión: [resumen] — Enlace: `docs/es/adr/0002-*.md`

Plantilla breve de ADR (si se necesita):
- Contexto:
- Decisión:
- Alternativas consideradas:
- Consecuencias (positivas/negativas):
- Referencias públicas:

---

## 3) Contribuciones asistidas por IA

- Herramienta(s): [ej. “Asistente de IA”]
- Modo de uso: generación a partir de especificación neutral + revisión humana.
- Evidencias:
  - Prompts y resúmenes: guardar en `docs/procedencia/prompts/` (si procede).
  - Diffs clave: guardar en `docs/procedencia/diffs/` (opcional).
- Proceso de revisión humana:
  - [ ] El autor valida que no se introduzcan nombres/estructuras únicas de terceros.
  - [ ] Se ajusta estilo y calidad a estándares del repo.
  - [ ] Se añaden pruebas y documentación.

---

## 4) Dependencias y licencias

- Licencia del repo: [MIT | Apache-2.0 | otra], archivo `LICENSE`.
- Tabla de dependencias principales (rellenar por cada subproyecto):

| Componente | Gestor | Comando inventario | SBOM (opcional) | Notas |
|---|---|---|---|---|
| Node (piloto-NodeJs) | npm | `npm ls --json` | CycloneDX (`npx @cyclonedx/cyclonedx-npm --json`) | |
| .NET (piloto-Net) | dotnet | `dotnet list package --include-transitive` | CycloneDX (`dotnet CycloneDX`) | |

- Estado:
  - [ ] Dependencias auditadas.
  - [ ] Licencias compatibles verificadas.
  - [ ] SBOM generado (opcional).

---

## 5) Escaneos automáticos y seguridad

- Escaneos recomendados:
  - CodeQL
  - Secret scanning
  - Dependabot (ecosistemas: npm, NuGet, Docker)
- Estado:
  - [ ] Activado CodeQL.
  - [ ] Activado Secret scanning.
  - [ ] Activado Dependabot security updates.
- Evidencias (enlaces a acciones de CI o reportes): [URL o ruta]

---

## 6) Controles de nomenclatura y datos

- Nombres y esquemas:
  - [ ] Evitar identificadores únicos de terceros (tablas, columnas, endpoints).
  - [ ] Usar nombres genéricos coherentes con el dominio.
- Datos:
  - [ ] No se incorporan datos reales ni ejemplos propietarios.
  - [ ] Datos de prueba generados sintéticamente.

---

## 7) Declaraciones del autor

Declaro que:
- [ ] No he usado, copiado, transcrito ni adaptado código, documentación o datos de empleadores anteriores o terceros.
- [ ] No dispongo de artefactos del sistema que inspira el problema; el trabajo se basa en prácticas públicas y experiencia general.
- [ ] Puedo justificar cada decisión con fuentes públicas y razonamiento técnico.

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

- `docs/procedencia/prompts/` — Prompts o resúmenes de interacción con IA (si aplica).
- `docs/procedencia/diffs/` — Diffs/justificaciones de cambios clave (opcional).
- `docs/es/adr/` — ADRs.
- `docs/es/` — Especificaciones, guías, comparativas.
- CI/Reportes — Enlaces a pipelines de CodeQL/Dependabot.

---

## 10) Mantenimiento y cambios

- Frecuencia de revisión: [ej. “al cerrar features importantes o mensualmente”].
- Changelog de procedencia:
  - [AAAA-MM-DD] — [Cambio realizado, p. ej., “Activado CodeQL, añadidas referencias de idempotencia HTTP a la especificación neutral”].