# Guion de Liderazgo del Proyecto

> Audiencia: responsables de proyecto o líderes de ingeniería que necesitan una orientación rápida y completa sobre la comparación de pilotos de Gestión de Vacaciones. Lee el documento en orden; cada sección termina con acciones sugeridas para guiar al equipo con seguridad.

## 1. Enmarcar la Misión

- **Detonante de negocio**: varias unidades detectaron colisiones de solicitudes de vacaciones en momentos de alta demanda; la herramienta vigente no garantizaba equidad ni consistencia.
- **Objetivo**: estudiar el problema end-to-end, proponer acciones correctivas y documentar el recorrido para que la organización reutilice el aprendizaje.
- **Mensaje clave**: este repositorio es un *laboratorio de investigación*; las decisiones se sustentan en evidencia, no en suposiciones.

**Siguiente:** comunica la misión a tus interlocutores usando el [Resumen Ejecutivo](RESUMEN_EJECUTIVO.md).

## 2. Reproducir el Incidente de Forma Segura

- Construimos `piloto-0`, una **implementación base** dockerizada (Node.js + MongoDB) que aísla el comportamiento original.
- Propósito: demostrar que las condiciones de carrera, la ausencia de transacciones y la falta de idempotencia son reales y medibles.
- Pasos de validación:
  1. Desplegar con `docker-compose up -d`.
  2. Sembrar datos de ejemplo con `scripts/initialize-test-data.cs` (opción baseline).
  3. Ejecutar carga (`tests/artillery/opening-window.yml`) para observar sobreasignación.
- Valor para liderazgo: dispones de un caso reproducible para debatir con Ops, QA o dirección sin tocar producción.

**Siguiente:** registra hallazgos en un memo o ADR (`docs/en/adr` ofrece la plantilla) antes de discutir soluciones.

## 3. Prototipar la Solución con el Stack Vigente

- `piloto-NodeJs` replica la tecnología actual de la empresa (Node.js 20, TypeScript, MySQL).
- Objetivos:
  - Introducir bloqueo pesimista, claves de idempotencia y auditoría manteniendo el stack conocido.
  - Dar seguridad a Operaciones con herramientas familiares.
- Quality gates:
  - Tests Jest unitarios e integración: `npm test`, `npm run test:integration`.
  - Escenarios Artillery: `stress-controlled.yml`, `opening-window.yml`.
  - Linting/formateo: `npm run lint`, `npm run format:check`.
- Nota de liderazgo: este piloto demuestra cómo parchearíamos producción hoy y ofrece confianza de que el problema es abordable sin migraciones inmediatas.

**Siguiente:** revisa métricas en Grafana para confirmar la mejora frente a `piloto-0`.

## 4. Diseñar una Evolución Estratégica

- `piloto-Net` explora un stack modernizado (ASP.NET Core 10, PostgreSQL, Redis) optimizado para concurrencia.
- Razón: tras validar la corrección, liderazgo evaluó la escalabilidad y detectó límites en el stack actual más allá de ~50 usuarios concurrentes.
- Mejoras: CQRS, micro-ORM Dapper, patrones funcionales con LanguageExt, locks asesorados, frontends Blazor y React.
- Estrategia de calidad:
  - 290+ tests xUnit, pruebas basadas en propiedades, mutation testing (Stryker.NET), snapshots Verify.
  - Suites BenchmarkDotNet para medir overhead y latencia de servicios.
  - Script `scripts/EXTREME-load-test.cs` para comparar Node.js vs .NET bajo estrés.
- Insight: invertir en un segundo piloto fue una apuesta deliberada para blindar la plataforma a futuro y obtener datos comparativos antes de decidir una migración.

**Siguiente:** presenta las métricas comparativas usando [Resultados de Rendimiento](../benchmarks/RESULTADOS_RENDIMIENTO.md).

## 5. Institucionalizar Testing y Validación

- Los tests del piloto base documentan lo que *nunca debe regresar*, aunque el comportamiento sea defectuoso.
  - Los tests de Node.js garantizan la solidez del parche de corto plazo.
  - Los tests de .NET marcan la barra del estado futuro.
- Scripts cruzados (`scripts/test-api.cs`, `test-api-extended.cs`) ofrecen suites reproducibles de smoke tests.
- Tarea de liderazgo: exige la ejecución de estos paquetes antes de cualquier aprobación o demostración.

**Siguiente:** integra los scripts clave en el onboarding de tu equipo mediante la [Gira de Onboarding](../guides/GIRA_ONBOARDING.md).

## 6. Operar con Observabilidad desde el Día Cero

- Stack compartido (`docker-compose.observability.yml`) con Prometheus, Grafana, Loki, Jaeger.
- Las APIs exponen métricas (`/metrics`), los logs llegan a Loki y las trazas a Jaeger.
- Grafana dispone del dashboard **“Node.js vs .NET Comparative Analysis”** para revisiones ejecutivas.
- Buenas prácticas: mantén el dashboard visible durante las pruebas; invita a Operaciones para validar las señales.

**Siguiente:** define runbooks o alertas tras revisar `docs/es/observability/overview.md`.

## 7. Gobernar con Documentación

- La documentación es bilingüe y estructurada: arquitectura, guías, ADR, estándares, benchmarks, observabilidad, procedencia.
- Responsabilidad de liderazgo: asegurar que cada decisión relevante quede en un ADR (`docs/en/adr`).
- Referencias clave:
  - [Arquitectura General](../architecture/OVERVIEW.md)
  - [Problemas del Piloto-0](../architecture/PILOT0_PROBLEMS.md)
  - [Patrón CQRS](../architecture/PATRON_CQRS.md)
  - [Guía de Pruebas](../guides/TESTING.md)
  - [Seguridad en CI](../guides/SECURITY_CI.md)
  - [Mapa de Documentación](../maps/MAPA_DOCUMENTACION.md)
- Consejo: durante comités o seguimientos, mantén el mapa abierto para saltar a la sección adecuada en segundos.

**Siguiente:** asigna secciones de documentación a responsables para evitar cuellos de botella.

## 8. Imponer Estándares de Calidad y Flujo

- Plantillas y automatización activas:
  - Formato ADR (`docs/en/adr`) para decisiones.
  - `CLAUDE.md` con reglas de contribución (paridad EN/ES, lint obligatorio).
  - Configuración de estilo (ESLint, Prettier, .editorconfig).
  - Badges de cobertura, CodeQL, SBOM, Conventional Commits, repositorio privado.
  - GitHub Actions: cobertura, CodeQL, generación de SBOM con artefactos públicos para auditoría.
- Checklist antes de aprobar cambios:
  1. Lint/tests OK en local y CI.
  2. Mapas de documentación actualizados (EN + ES).
  3. ADR registrado si afecta arquitectura o proceso.
  4. Artefactos de seguridad (CodeQL, SBOM) descargados y archivados.

**Siguiente:** programa revisiones periódicas de `.github/workflows` para mantener la política vigente.

## 9. Contar la Historia con Claridad

1. Entender el problema de negocio.
2. Reproducirlo con seguridad (`piloto-0`).
3. Arreglarlo con el stack actual (`piloto-NodeJs`).
4. Optimizar para el futuro (`piloto-Net`).
5. Validar sin descanso (tests, benchmarks, observabilidad).
6. Capturar el conocimiento (docs, ADR, plantillas).

- Acción de liderazgo: usa esta narrativa en onboardings, retrospectivas y reportes ejecutivos para alinear a todos en el porqué, el qué y el cómo.

**Siguiente:** adapta este guion a tu wiki o sesiones internas de liderazgo.

## 10. Lista Inmediata para el Nuevo Responsable

1. **Leer** el Resumen Ejecutivo y este guion completo.
2. **Levantar** los tres pilotos en secuencia, ejecutando los smoke tests de cada uno.
3. **Observar** Grafana durante `scripts/EXTREME-load-test.cs` y guardar pantallazos.
4. **Revisar** al menos dos ADR y planificar los próximos.
5. **Coordinarse** con QA y Ops sobre observabilidad y cadencia de pruebas.
6. **Evaluar** los workflows de CI existentes; anotar gates adicionales si los necesitas para tus proyectos.
7. **Compartir** un briefing de una página con liderazgo citando la evidencia recabada.

> Tras completar estos pasos, no solo comprenderás la solución técnica; también dominarás el modelo de gobierno y documentación que se espera de un líder de proyecto en esta organización.
