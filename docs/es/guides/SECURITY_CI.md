# Guía de Seguridad en CI: CodeQL, Dependabot y SBOM

Esta guía explica cómo se han configurado los chequeos de seguridad y cómo interpretarlos.

> **Nota añadida al congelar el proyecto (diciembre de 2026):** esta guía describe los chequeos tal como funcionaban mientras el proyecto estuvo activo. Desde entonces Dependabot está desactivado, CodeQL ya no se ejecuta cada semana y deja fuera `piloto-0`, y las herramientas de SBOM tienen la versión fijada. Ver [SECURITY.md](../../../SECURITY.md).

## 1) Dependabot

- Ubicación: `.github/dependabot.yml`
- Cobertura: npm (piloto-NodeJs), NuGet (piloto-Net), Docker (raíz y pilotos), GitHub Actions.
- Frecuencia: semanal.
- Uso: Dependabot abrirá PRs con actualizaciones de seguridad o versión. Revísalas, ejecuta pruebas y fusiona cuando sea seguro.

## 2) CodeQL

- Workflow: `.github/workflows/codeql.yml`
- Lenguajes: JavaScript/TypeScript y C#.
- Disparadores: push/PR a main/master y ejecución semanal.
- Dónde ver resultados: pestaña "Security" → "Code scanning alerts" en GitHub.
- Acciones recomendadas: triage de findings, asignación de responsables, correcciones con PRs.

## 3) SBOM (CycloneDX)

- Workflow: `.github/workflows/sbom.yml` (se ejecuta en push o manualmente desde Actions).
- Artefactos generados:
  - `piloto-NodeJs/sbom-node.json`
  - `piloto-Net/sbom-dotnet/*.json`
- Uso: descargar desde la ejecución del workflow (Actions → run → Artifacts). Útil para auditorías de licencias y vulnerabilidades.

## 4) Buenas prácticas operativas

- Exigir revisiones de PR para cambios de dependencias.
- Mantener las suites de pruebas verdes antes de fusionar PRs de seguridad.
- Etiquetar findings críticos y definir SLO de resolución.
- Registrar en ADRs decisiones significativas relacionadas con dependencia o seguridad.

## 5) Troubleshooting rápido

- CodeQL falla al construir: valida que los proyectos .NET tengan solución (`.sln`) y que Node no requiera pasos extra.
- SBOM vacío: verifica que existan `package.json`/`*.csproj` y dependencias instaladas.
- Dependabot sin PRs: confirma que la rama por defecto sea `main` o `master` y que existan manifests en las rutas configuradas.
