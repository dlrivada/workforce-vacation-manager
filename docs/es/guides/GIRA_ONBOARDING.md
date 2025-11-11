# Gira de Onboarding de los Pilotos de Vacaciones

> Este recorrido guiado está pensado para la nueva persona ingeniera que se incorpora al análisis comparativo de pilotos de gestión de vacaciones. Sigue cada paso en orden; todas las secciones terminan indicando la siguiente actividad para que nunca pierdas el hilo.

## Tabla de Intenciones

1. [Entender Audiencia y Objetivos](#1-entender-audiencia-y-objetivos)
2. [Preparativos Antes de Clonar](#2-preparativos-antes-de-clonar)
3. [Clonado y Orientación del Workspace](#3-clonado-y-orientación-del-workspace)
4. [Instalar y Verificar Herramientas](#4-instalar-y-verificar-herramientas)
5. [Introducción a los Scripts de Automatización](#5-introducción-a-los-scripts-de-automatización)
6. [Levantar el Piloto Base](#6-levantar-el-piloto-base)
7. [Investigar Debilidades del Piloto Base](#7-investigar-debilidades-del-piloto-base)
8. [Desplegar el Piloto Nodejs](#8-desplegar-el-piloto-nodejs)
9. [Ejecutar los Quality Gates de Nodejs](#9-ejecutar-los-quality-gates-de-nodejs)
10. [Desplegar el Piloto NET](#10-desplegar-el-piloto-net)
11. [Ejecutar los Quality Gates de NET](#11-ejecutar-los-quality-gates-de-net)
12. [Ejercicios de Estrés y Rendimiento](#12-ejercicios-de-estrés-y-rendimiento)
13. [Inmersión en Observabilidad](#13-inmersión-en-observabilidad)
14. [Ruta de Documentación y ADR](#14-ruta-de-documentación-y-adr)
15. [Revisiones de Seguridad y Gobernanza](#15-revisiones-de-seguridad-y-gobernanza)
16. [Planificar tus Próximas Contribuciones](#16-planificar-tus-próximas-contribuciones)

---

## 1. Entender Audiencia y Objetivos

**Eres** una persona ingeniera que debe evaluar, operar y ampliar los tres pilotos que implementan el sistema de asignación de vacaciones. Al finalizar la gira serás capaz de:

- Levantar cada piloto y alternar entre ellos con seguridad.
- Ejecutar la automatización para sembrado de datos, pruebas, benchmarks y escenarios de estrés.
- Inspeccionar tableros de observabilidad y correlacionar métricas con el comportamiento de cada piloto.
- Navegar la documentación (guías, ADR, arquitectura) sin conjeturas.

**Próxima parada:** reunir los prerrequisitos para preparar tu equipo.

---

## 2. Preparativos Antes de Clonar

Revisa el contexto de alto nivel para entender la estructura del repositorio:

- `README.md` — visión general comparativa en inglés y español.
- `docs/es/maps/MAPA_DOCUMENTACION.md` — índice maestro del conocimiento disponible.
- `docs/es/executive/RESUMEN_EJECUTIVO.md` — motivo de los pilotos y conclusiones clave.

Confirma que tienes acceso al repositorio privado (`dlrivada/workforce-vacation-manager`). Si faltan permisos, coordina con la persona mantenedora antes de continuar.

**Próxima parada:** clonar el código en tu máquina.

---

## 3. Clonado y Orientación del Workspace

```bash
# Elige primero tu carpeta de trabajo
cd ~/dev

git clone git@github.com:dlrivada/workforce-vacation-manager.git vacations-pilot
cd vacations-pilot
```

Haz un repaso rápido de la estructura raíz para situarte:

```
vacations-pilot/
├── scripts/                     # Automatización multi-piloto (dotnet run --file ...)
│   ├── Shared/ScriptSupport/    # Utilidades compartidas para scripts C# de archivo único
│   └── *.cs                     # Benchmarks, pruebas de carga, monitorización, datos
├── piloto-0/                    # Implementación base (MongoDB) con fallos intencionales
├── piloto-NodeJs/               # Piloto Node.js + TypeScript con MySQL
├── piloto-Net/                  # Piloto .NET 10 + C# 14 con PostgreSQL (recomendado)
├── observability/               # Configuraciones de Prometheus, Grafana, Loki y Promtail
├── docs/                        # Documentación bilingüe (espejos EN/ES)
├── tests/                       # Escenarios compartidos de carga (Artillery)
├── badges/                      # Insignias de cobertura y calidad
└── .backup/                     # Scripts PowerShell históricos (solo referencia)
```

**Próxima parada:** comprobar que tienes instalada (o actualizada) la herramienta necesaria.

---

## 4. Instalar y Verificar Herramientas

Sigue las indicaciones de `README.md` > Requisitos. Lista rápida:

| Herramienta | Versión mínima | Comando de verificación |
|-------------|----------------|-------------------------|
| Docker Desktop (o Engine + compose) | Última estable | `docker compose version` |
| .NET SDK | 10.0.100 | `dotnet --info` |
| Node.js | 20.x | `node --version` |
| npm | 10.x | `npm --version` |
| PowerShell 7+ (opcional) | 7.3+ | `pwsh --version` |

Si falta algo, instala según tu sistema operativo:

- **Windows**: usa *winget* o instaladores oficiales.
- **macOS**: paquetes Homebrew (`brew install --cask powershell`, `brew install --cask docker`).
- **Linux**: gestores nativos; Docker Engine más plugin compose es suficiente.

**Próxima parada:** entender cómo los scripts de automatización unifican los flujos.

---

## 5. Introducción a los Scripts de Automatización

Todas las operaciones se implementan como scripts C# de archivo único ejecutados con la CLI de .NET. Familiarízate con los principales:

| Script | Propósito |
|--------|-----------|
| `scripts/initialize-test-data.cs` | Siembra las bases de datos de todos los pilotos. |
| `scripts/reset-test-data.cs` | Regresa las bases a un estado limpio. |
| `scripts/start-benchmarks.cs` | Lanza la orquestación de benchmarks. |
| `scripts/EXTREME-load-test.cs` | Ejecuta escenarios de estrés multi-piloto. |
| `scripts/monitor-system.cs` | Sigue métricas/logs durante las cargas. |

Haz una ejecución en seco para confirmar la compilación:

```bash
dotnet run --file scripts/initialize-test-data.cs -- --help
```

Cada script admite argumentos; revisa el contenido del archivo para documentación inline o los helpers de `scripts/Shared/ScriptSupport` para patrones reutilizables.

**Próxima parada:** levantar el piloto base y observar los comportamientos "rotos" que debemos corregir.

---

## 6. Levantar el Piloto Base

```bash
cd piloto-0
docker-compose up -d
```

Endpoints:

- API: `http://localhost:3000`
- Web UI: `http://localhost:3000/app`
- Swagger UI: `http://localhost:3000/api-docs`

Valida la salud:

```bash
curl http://localhost:3000/health
```

Si necesitas datos de prueba:

```bash
cd ..
dotnet run --file scripts/initialize-test-data.cs -- --pilot baseline
```

**Próxima parada:** analizar por qué este piloto falla para que los siguientes pasos tengan sentido.

---

## 7. Investigar Debilidades del Piloto Base

Lee `docs/en/architecture/PILOT0_PROBLEMS.md` mientras haces comprobaciones prácticas:

1. Ejecuta Artillery para provocar sobreasignaciones:
   ```bash
   cd tests/artillery
   docker compose run --rm artillery run opening-window.yml
   ```
2. Examina condiciones de carrera desde el audit trail (`GET /admin/audit-trail`).
3. Confirma la falta de idempotencia repitiendo la misma petición.

Documenta tus hallazgos; la expectativa es que puedas explicar por qué `piloto-0` no sirve para producción.

**Próxima parada:** experimentar el primer piloto preparado para producción en Node.js.

---

## 8. Desplegar el Piloto Nodejs

```bash
cd piloto-NodeJs
docker-compose up -d
```

Endpoints principales:

- API: `http://localhost:3000`
- Frontend (React con Vite): `http://localhost:5173`
- Swagger UI: `http://localhost:3000/api-docs`
- Métricas: `http://localhost:3000/metrics`

Utiliza el archivo `.http` para ejercitar endpoints (`piloto-NodeJs/api-requests.http`).

**Próxima parada:** ejecutar los quality gates que validan las mejoras de este piloto.

---

## 9. Ejecutar los Quality Gates de Nodejs

Pruebas backend (Jest):

```bash
cd piloto-NodeJs/api
npm install
npm test                     # Suite completa (unitarias + integración)
npm run test:unit
npm run test:integration
npm run test:coverage
```

Escenario de carga:

```bash
cd ../tests/artillery
npx artillery run stress-controlled.yml
```

Análisis estático:

```bash
cd ../../api
npm run lint
npm run format:check
```

Consulta `docs/en/guides/TESTING.md` > sección Node.js para más contexto. Cuando estés satisfecho, pasa al piloto .NET.

**Próxima parada:** levantar el piloto .NET y observar los patrones que habilitan mayor concurrencia.

---

## 10. Desplegar el Piloto NET

```bash
cd piloto-Net
docker-compose up -d
```

Endpoints principales:

- API: `https://localhost:5000` (HTTP/3, HTTP/2, HTTP/1.1)
- Swagger: `https://localhost:5000/swagger`
- Frontend React: `http://localhost:5174`
- Frontend Blazor: `http://localhost:5173`
- Métricas: `http://localhost:5000/metrics`

Acepta el certificado de desarrollo la primera vez (emitido por ASP.NET). Revisa `docs/en/guides/DEPLOYMENT.md` para detalles TLS.

**Próxima parada:** ejecutar la batería de pruebas que avala este piloto.

---

## 11. Ejecutar los Quality Gates de NET

Pruebas backend:

```bash
cd piloto-Net
dotnet test
dotnet test --collect:"XPlat Code Coverage"
dotnet test --filter "Category=Integration"
dotnet test --filter "Category=Property"
```

Mutation testing:

```bash
cd tests
dotnet stryker
```

Micro-benchmarks de rendimiento:

```bash
cd ../Benchmarks
dotnet run -c Release
```

Pruebas frontend:

```bash
cd ../blazor-front.Tests
dotnet test
cd ../front
npm install
npm test
```

Revisa las insignias de `/badges` tras actualizar los reportes locales. Profundiza en `docs/en/architecture/FUNCTIONAL_TESTING_ADVANCED.md` para entender la estrategia.

**Próxima parada:** someter todos los pilotos a estrés coordinado y comparar su comportamiento.

---

## 12. Ejercicios de Estrés y Rendimiento

Usa el script de estrés multi-piloto:

```bash
cd ../..
dotnet run --file scripts/EXTREME-load-test.cs
```

Mientras se ejecuta, sigue logs y métricas (`dotnet run --file scripts/monitor-system.cs`). Al finalizar, contrasta los resultados con `docs/en/benchmarks/PERFORMANCE_RESULTS.md` y el Resumen Ejecutivo. Anota diferencias de latencia (p95) y utilización de CPU.

**Próxima parada:** visualizar la telemetría mediante el stack de observabilidad.

---

## 13. Inmersión en Observabilidad

Levanta el stack definido en `docker-compose.observability.yml` (ver `docs/en/observability/overview.md` para prerequisitos).

```bash
docker compose -f docker-compose.observability.yml up -d
```

Dashboards clave:

- Grafana: `http://localhost:3002`
  - Dashboard: **Node.js vs .NET Comparative Analysis**.
- Logs de Loki accesibles desde Grafana Explore.
- Prometheus directo: `http://localhost:9090` (si está expuesto).

Correlaciona las métricas con el estrés que acabas de ejecutar. Captura pantallazos o notas para validar tu onboarding.

**Próxima parada:** consultar el rastro documental para justificar decisiones de diseño.

---

## 14. Ruta de Documentación y ADR

Apóyate en el mapa de documentación para profundizar:

- `docs/es/maps/MAPA_DOCUMENTACION.md` — navegación por temas.
- Arquitectura (`docs/en/architecture/*.md`):
  - `OVERVIEW.md`
  - `CQRS_PATTERN.md`
  - `DECORATOR_PATTERN.md`
  - `PURE_FUNCTIONAL_ARCHITECTURE.md`
- Registros de decisión (`docs/en/adr`) — comienza por `016-testing-strategy-all-pilots.md`.
- Estándares y guías (`docs/en/standards`, `docs/en/guides`).

Anota al menos dos ADR que hayas leído; el equipo espera que conozcas el porqué, no solo el cómo.

**Próxima parada:** validar la postura de seguridad y la automatización de gobernanza.

---

## 15. Revisiones de Seguridad y Gobernanza

Revisa los workflows de GitHub Actions en `.github/workflows` (CodeQL, generación de SBOM, cobertura). Asegúrate de poder descargar artefactos recientes:

1. Abre el repo en GitHub > Actions.
2. Examina ejecuciones de `codeql.yml` y `sbom.yml`.
3. Descarga los artefactos SARIF y SBOM.

Consulta `docs/en/guides/SECURITY_CI.md` para endurecimiento del pipeline y `docs/en/provenance/PROVENANCE.md` para entender la postura de procedencia.

**Próxima parada:** alinear tus siguientes pasos o contribuciones.

---

## 16. Planificar tus Próximas Contribuciones

Acciones sugeridas tras completar la gira:

- Añadir un nuevo benchmark o ampliar escenarios de Artillery (`tests/artillery`).
- Mejorar documentación, especialmente la versión española de esta guía si detectas huecos.
- Proponer un nuevo ADR (sigue las pautas en `docs/en/adr/README.md` si está disponible).
- Coordinar con el equipo sobre tareas del backlog; conocer ambos pilotos te permite aportar en decisiones.

Por último, valida la finalización con tu mentor/a compartiendo:

1. Resumen de fortalezas/debilidades de cada piloto.
2. Pantallazos o notas de Grafana.
3. Resultados de pruebas (al menos una vez por piloto).
4. Páginas de documentación revisadas (arquitectura, ADR, estándares).

¡Enhorabuena! Tu entorno, conocimiento y herramientas ya cubren el 100% del proyecto.
