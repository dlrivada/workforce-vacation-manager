# Inventario de Archivos - Piloto-Net

**Fecha**: 2025-11-17
**Propósito**: Catalogar todos los archivos del piloto-Net para migración selectiva

---

## Estructura de Directorios Piloto-Net

```
piloto-Net/
├── api-requests.http                   ✅ MIGRAR (actualizar URLs)
├── api-specification.json              ✅ MIGRAR (actualizar)
├── Benchmarks/                         ⚠️  EVALUAR (¿necesario en producción?)
│   ├── Benchmarks.csproj
│   └── ...
├── blazor-front/                       ✅ MIGRAR → src/Blazor/
│   ├── blazor-front.csproj
│   ├── Dockerfile
│   ├── Pages/
│   ├── Shared/
│   ├── wwwroot/
│   └── Program.cs
├── blazor-front.Tests/                 ✅ MIGRAR → tests/Blazor.Tests/
│   ├── blazor-front.Tests.csproj
│   └── ...
├── data/                               ❌ NO MIGRAR (datos de desarrollo)
├── docker-compose.yml                  ✅ MIGRAR (renombrar servicios)
├── front/                              ❌ NO MIGRAR (React - no queremos)
├── https/                              ✅ MIGRAR (certificados)
│   ├── aspnetapp.pfx
│   └── generate-cert.sh
├── README.md                           🔄 CREAR NUEVO (contexto diferente)
├── scripts/                            ✅ MIGRAR (actualizar nombres)
│   ├── test-api.cs
│   ├── test-api-extended.cs
│   ├── benchmark-simple.cs
│   ├── benchmark-optimized.cs
│   ├── reset-test-data.cs
│   ├── initialize-test-data.cs
│   ├── generate-dev-cert.cs
│   ├── run-benchmarks.cs
│   └── Shared/ScriptSupport/
│       ├── ScriptSupport.csproj
│       ├── ScriptGlobals.cs
│       ├── DockerHelpers.cs
│       └── TestRunner.cs
├── src/                                ✅ MIGRAR → src/
│   └── Api/
│       ├── Api.csproj
│       ├── Dockerfile
│       ├── Program.cs
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       ├── Controllers/
│       ├── Services/
│       ├── Data/
│       ├── Domain/
│       ├── Decorators/
│       ├── Hypermedia/
│       └── Infrastructure/
└── tests/                              ✅ MIGRAR → tests/Api.Tests/
    ├── Tests.csproj
    ├── IntegrationTests.cs
    ├── VacationServiceTests.cs
    ├── AdminEndpointsTests.cs
    ├── HateoasIntegrationTests.cs
    ├── Domain/
    ├── Decorators/
    ├── Contracts/
    ├── Snapshots/
    └── Hypermedia/
```

---

## Archivos de Configuración Raíz

| Archivo | Acción | Notas |
|---------|--------|-------|
| `.gitignore` | ✅ COPIAR | Verificar si falta algo |
| `.editorconfig` | ✅ COPIAR | Estándares de código |
| `api-requests.http` | ✅ MIGRAR | Actualizar URLs base |
| `api-specification.json` | ✅ MIGRAR | Actualizar info del servicio |
| `docker-compose.yml` | ✅ MIGRAR | Renombrar servicios dotnet-*→ vacation-* |
| `README.md` | 🔄 CREAR NUEVO | Contexto de microservicio, no piloto |

---

## Código Fuente (.NET)

### src/Api/ → src/Api/

| Componente | Archivos | Acción |
|------------|----------|--------|
| **Proyecto** | Api.csproj | ✅ Renombrar namespace |
| **Entry Point** | Program.cs | ✅ Migrar (revisar configuración) |
| **Configuración** | appsettings*.json | ✅ Migrar (actualizar strings de conexión) |
| **Docker** | Dockerfile | ✅ Migrar |
| **Controllers** | Controllers/*.cs | ✅ Migrar |
| **Servicios** | Services/*.cs | ✅ Migrar (core business logic) |
| **Datos** | Data/*.cs | ✅ Migrar (repositories, DB init) |
| **Dominio** | Domain/*.cs | ✅ Migrar (entities, value objects) |
| **Decoradores** | Decorators/*.cs | ✅ Migrar (11 decorators) |
| **Hypermedia** | Hypermedia/*.cs | ✅ Migrar (HATEOAS) |
| **Infraestructura** | Infrastructure/*.cs | ✅ Migrar |

**Namespaces a Renombrar**:

- `VacationApi` → `GestionVacaciones.Api`
- `VacationApi.Services` → `GestionVacaciones.Api.Services`
- `VacationApi.Domain` → `GestionVacaciones.Api.Domain`
- etc.

---

## Frontend Blazor

### blazor-front/ → src/Blazor/

| Componente | Archivos | Acción |
|------------|----------|--------|
| **Proyecto** | blazor-front.csproj | ✅ Renombrar a Blazor.csproj |
| **Entry Point** | Program.cs | ✅ Migrar |
| **Dockerfile** | Dockerfile | ✅ Migrar (multi-stage build) |
| **Páginas** | Pages/*.razor | ✅ Migrar todas |
| **Componentes** | Shared/*.razor | ✅ Migrar todos |
| **Configuración** | wwwroot/appsettings.json | ✅ Migrar (actualizar API URL) |
| **Assets** | wwwroot/* | ✅ Migrar |

**Namespaces a Renombrar**:

- `blazor_front` → `GestionVacaciones.Blazor`

---

## Tests

### tests/ → tests/Api.Tests/

| Tipo de Test | Archivos | Acción |
|--------------|----------|--------|
| **Proyecto** | Tests.csproj | ✅ Renombrar a Api.Tests.csproj |
| **Integración** | IntegrationTests.cs | ✅ Migrar |
| **Servicios** | VacationServiceTests.cs | ✅ Migrar |
| **Endpoints** | AdminEndpointsTests.cs | ✅ Migrar |
| **HATEOAS** | HateoasIntegrationTests.cs | ✅ Migrar |
| **Dominio** | Domain/*.cs | ✅ Migrar |
| **Decoradores** | Decorators/*.cs | ✅ Migrar (55 tests) |
| **Contratos** | Contracts/*.cs | ✅ Migrar |
| **Snapshots** | Snapshots/*.cs | ✅ Migrar |
| **Hypermedia** | Hypermedia/*.cs | ✅ Migrar |

**Total Tests**: ~290 tests (todos migrar)

### blazor-front.Tests/ → tests/Blazor.Tests/

| Componente | Archivos | Acción |
|------------|----------|--------|
| **Proyecto** | blazor-front.Tests.csproj | ✅ Renombrar a Blazor.Tests.csproj |
| **Tests bUnit** | *.cs | ✅ Migrar todos (~24 tests) |

---

## Scripts de Automatización

### scripts/ → scripts/

| Script | Propósito | Acción |
|--------|-----------|--------|
| `test-api.cs` | Smoke tests de API | ✅ Migrar (actualizar URLs) |
| `test-api-extended.cs` | Tests de concurrencia | ✅ Migrar |
| `benchmark-simple.cs` | Benchmark ligero | ⚠️ EVALUAR (¿necesario?) |
| `benchmark-optimized.cs` | Benchmark completo | ⚠️ EVALUAR |
| `run-benchmarks.cs` | Orquestador benchmarks | ⚠️ EVALUAR |
| `reset-test-data.cs` | Reset DB test | ✅ MIGRAR |
| `initialize-test-data.cs` | Seed DB test | ✅ MIGRAR |
| `generate-dev-cert.cs` | Generar certificado | ✅ MIGRAR |
| `Shared/ScriptSupport/` | Librería compartida | ✅ MIGRAR completa |

**Actualizaciones necesarias**:

- URLs: `https://localhost:5000` → nueva URL
- Nombres de contenedores: `dotnet-*` → `vacation-*`
- Nombres de DB: ajustar si cambian

---

## Benchmarks

### Benchmarks/ → ⚠️ EVALUAR

| Componente | Acción | Razón |
|------------|--------|-------|
| Benchmarks.csproj | ⚠️ EVALUAR | ¿Necesario en producción? |
| Micro-benchmarks | ⚠️ EVALUAR | Útil para optimización, pero no crítico |

**Decisión**: Probablemente NO migrar inicialmente. Útil para desarrollo, no para cliente.

---

## Certificados HTTPS

### https/ → https/

| Archivo | Acción |
|---------|--------|
| `aspnetapp.pfx` | ✅ MIGRAR (o regenerar) |
| `generate-cert.sh` | ✅ MIGRAR (script de generación) |

---

## Datos de Desarrollo

### data/ → ❌ NO MIGRAR

Contiene datos de desarrollo/testing. No migrar. Cliente tendrá sus propios datos.

---

## Frontend React

### front/ → ❌ NO MIGRAR

Frontend React alternativo. No queremos, solo Blazor.

---

## Resumen de Acciones

| Categoría | Acción |
|-----------|--------|
| ✅ **MIGRAR** (esencial) | src/Api/, blazor-front/, tests/, blazor-front.Tests/, scripts/, https/ |
| ✅ **MIGRAR** (configuración) | docker-compose.yml, api-requests.http, api-specification.json |
| ⚠️ **EVALUAR** | Benchmarks/ (probablemente no) |
| 🔄 **CREAR NUEVO** | README.md, LICENSE, .gitignore adaptado |
| ❌ **NO MIGRAR** | front/ (React), data/, Benchmarks/ (inicial) |

---

---

## Observabilidad

### observability/ → observability/

**Ubicación Origen**: `vacations-pilot/observability/`
**Acción**: ✅ MIGRAR COMPLETO (con adaptaciones)

| Componente | Archivos/Dirs | Acción |
|------------|---------------|--------|
| **Prometheus** | prometheus/ | ✅ MIGRAR completo |
| - Configuración | prometheus/prometheus.yml | ✅ Migrar (actualizar targets) |
| **Grafana** | grafana/ | ✅ MIGRAR completo |
| - Dashboards | grafana/dashboards/*.json | ✅ Migrar (actualizar variables) |
| - Provisioning | grafana/provisioning/ | ✅ Migrar |
| **Loki** | loki/ | ✅ MIGRAR completo |
| - Configuración | loki/loki-config.yml | ✅ Migrar |
| **Promtail** | promtail/ | ✅ MIGRAR completo |
| - Configuración | promtail/promtail-config.yml | ✅ Migrar |
| **README** | README.md | 🔄 ADAPTAR (quitar menciones a pilotos múltiples) |

**Actualizaciones necesarias en prometheus.yml**:

- Targets de piloto-0 → ELIMINAR
- Targets de piloto-NodeJs → ELIMINAR
- Targets de piloto-Net → RENOMBRAR a `vacation-api`, `vacation-postgres`, `vacation-redis`

**Actualizaciones en Grafana dashboards**:

- Variables con nombres de pilotos → RENOMBRAR o ELIMINAR
- Paneles comparativos → SIMPLIFICAR (solo .NET)
- Títulos "Node.js vs .NET" → Solo métricas del servicio

### docker-compose.observability.yml

**Ubicación**: `vacations-pilot/docker-compose.observability.yml`
**Acción**: ✅ MIGRAR (con adaptaciones)

**Cambios necesarios**:

- Red `observability` → mantener nombre
- Servicios: shared-prometheus, shared-grafana, shared-jaeger, shared-loki, shared-promtail
- Volúmenes: ajustar paths si es necesario

---

## ADRs (Architecture Decision Records)

**Total**: 39 ADRs EN + 39 ADRs ES = 78 archivos

### Análisis de Relevancia para Migración

#### ✅ MIGRAR (Relevantes a .NET + Observabilidad + Arquitectura Core)

**Infraestructura y Deployment**:

- [ ] 001-docker-deployment.md
- [ ] 002-observability-stack.md

**Arquitectura Core** (no específicos de comparación):

- [ ] 003-api-contract-design.md
- [ ] 004-3-tier-monolithic-architecture.md
- [ ] 005-use-pessimistic-locking.md (⚠️ ADAPTAR - quitar comparaciones con piloto-0)
- [ ] 006-implement-idempotency-pattern.md (⚠️ ADAPTAR - quitar comparaciones)
- [ ] 007-two-phase-commit-for-weeks.md
- [ ] 008-complete-audit-trail.md

**Específicos de .NET**:

- [ ] 017-dotnet10-csharp13-platform.md
- [ ] 018-split-postgresql-for-dotnet.md
- [ ] 019-minimal-apis-dotnet.md
- [ ] 020-split-dapper-for-dotnet.md
- [ ] 021-xunit-testing-framework-dotnet.md
- [ ] 022-http-files-api-testing.md
- [ ] 023-adopt-cqrs-pattern.md
- [ ] 024-decorator-pattern-cross-cutting.md
- [ ] 025-blazor-wasm-dotnet.md
- [ ] 026-scrutor-decorator-pattern.md
- [ ] 027-fscheck-property-based-testing.md
- [ ] 028-stryker-mutation-testing.md
- [ ] 029-http3-support-dotnet.md
- [ ] 030-adopt-languageext-functional-programming.md
- [ ] 032-adopt-hateoas-pattern.md
- [ ] 034-bunit-blazor-component-testing.md
- [ ] 035-repr-pattern-strong-typing.md
- [ ] 036-functional-mappers.md
- [ ] 037-csharp-scripts-migration.md

**Total a Migrar**: ~27 ADRs (EN + ES = 54 archivos)

#### ❌ NO MIGRAR (Específicos de otros pilotos)

**Piloto-0**:

- [ ] ❌ 009-mongodb-for-pilot0.md
- [ ] ❌ 010-nodejs-platform-pilot0.md

**Piloto-NodeJs**:

- [ ] ❌ 011-express-framework-nodejs.md
- [ ] ❌ 012-split-mysql-for-nodejs.md
- [ ] ❌ 013-split-typeorm-for-nodejs.md
- [ ] ❌ 015-jest-testing-framework.md
- [ ] ❌ 031-typescript-nodejs-pilot.md

**React (no usamos)**:

- [ ] ❌ 014-react-frontend-shared.md
- [ ] ❌ 033-vitest-react-frontend-testing.md

**Comparaciones entre pilotos**:

- [ ] ❌ 016-testing-strategy-all-pilots.md (comparativo)

**Total a Descartar**: ~12 ADRs

#### ⚠️ ADAPTAR (Contienen comparaciones pero tienen valor)

Estos ADRs tienen secciones comparativas que hay que eliminar, pero el contenido .NET es valioso:

- [ ] 005-use-pessimistic-locking.md (quitar "Problems in Pilot-0")
- [ ] 006-implement-idempotency-pattern.md (quitar "Pilot-0 Failure")

---

## Documentación (docs/)

### docs/en/architecture/

| Documento | Acción | Razón |
|-----------|--------|-------|
| OVERVIEW.md | 🔄 ADAPTAR | Quitar secciones comparativas, mantener arquitectura .NET |
| PURE_FUNCTIONAL_ARCHITECTURE.md | ✅ MIGRAR | Específico de .NET + LanguageExt |
| DECORATOR_PATTERN.md | ✅ MIGRAR | Específico de .NET |
| CQRS_PATTERN.md | ✅ MIGRAR | Específico de .NET |
| FUNCTIONAL_TESTING_ADVANCED.md | ✅ MIGRAR | Específico de .NET |
| STACK_EVOLUTION.md | ❌ NO MIGRAR | Todo sobre comparación de pilotos |
| PILOT0_PROBLEMS.md | ❌ NO MIGRAR | Específico de piloto-0 |
| PARALLELISM_VS_CONCURRENCY.md | ❌ NO MIGRAR | Comparación Node vs .NET |

### docs/en/guides/

| Documento | Acción | Razón |
|-----------|--------|-------|
| TESTING.md | 🔄 ADAPTAR | Quitar secciones de piloto-0 y Node.js |
| DEPLOYMENT.md | 🔄 ADAPTAR | Simplificar a un solo servicio |
| HTTP3_IMPLEMENTATION.md | ✅ MIGRAR | Específico de .NET |
| SECURITY_CI.md | ✅ MIGRAR | General, aplica al proyecto |
| LANGUAGEEXT_ADVANCED.md | ✅ MIGRAR | Específico de .NET |
| DEPENDENCY_INJECTION_SCRUTOR.md | ✅ MIGRAR | Específico de .NET |
| performance-testing.md | ❌ NO MIGRAR | Comparaciones de rendimiento entre pilotos |
| ONBOARDING_TOUR.md | ❌ NO MIGRAR | Menciona los 3 pilotos |

### docs/en/executive/

| Documento | Acción | Razón |
|-----------|--------|-------|
| EXECUTIVE_SUMMARY.md | ❌ NO MIGRAR | Todo sobre comparación de pilotos |
| LEADERSHIP_PLAYBOOK.md | ❌ NO MIGRAR | Metodología de evaluación de pilotos |

### docs/en/benchmarks/

| Documento | Acción | Razón |
|-----------|--------|-------|
| PERFORMANCE_RESULTS.md | ❌ NO MIGRAR | Comparaciones entre pilotos |

### docs/en/standards/

| Documento | Acción | Razón |
|-----------|--------|-------|
| CODE_DOCUMENTATION_STANDARDS.md | ✅ MIGRAR | Estándares generales de código |

### docs/en/observability/

| Documento | Acción | Razón |
|-----------|--------|-------|
| overview.md | 🔄 ADAPTAR | Quitar menciones a múltiples pilotos |

### docs/en/maps/

| Documento | Acción | Razón |
|-----------|--------|-------|
| DOCUMENTATION_MAP.md | 🔄 CREAR NUEVO | Nuevo índice solo para docs migrados |

**Nota**: La documentación en español (docs/es/) sigue las mismas reglas de migración.

---

## Resumen Cuantitativo

| Categoría | Total Origen | A Migrar | A Adaptar | A Crear Nuevo | A Descartar |
|-----------|--------------|----------|-----------|---------------|-------------|
| **Código .NET** | ~200 archivos | ~200 | 0 | 0 | 0 |
| **Tests** | ~290 tests | ~290 | 0 | 0 | 0 |
| **Scripts** | 9 scripts | 7 | 0 | 0 | 2 (benchmarks comparativos) |
| **Observabilidad** | 1 stack completo | 1 | Configs | 0 | 0 |
| **ADRs** | 78 (39×2 idiomas) | 54 (27×2) | 4 (2×2) | 0 | 20 (10×2) |
| **Docs Architecture** | 16 (8×2) | 8 (4×2) | 2 (1×2) | 0 | 6 (3×2) |
| **Docs Guides** | 14 (7×2) | 8 (4×2) | 6 (3×2) | 0 | 0 |
| **Docs Executive** | 4 (2×2) | 0 | 0 | 0 | 4 (2×2) |
| **Docs Standards** | 2 (1×2) | 2 (1×2) | 0 | 0 | 0 |
| **Infraestructura** | 3 archivos | 3 | 0 | 0 | 0 |
| **Configuración** | 5 archivos | 2 | 2 | 2 (README, LICENSE) | 1 (data/) |

**Total Estimado**:

- ✅ **Migrar sin cambios**: ~60% del contenido
- 🔄 **Adaptar/Modificar**: ~25% del contenido
- 🆕 **Crear nuevo**: ~5% del contenido
- ❌ **Descartar**: ~10% del contenido

---

**Última Actualización**: 2025-11-17
**Estado**: ✅ Inventario completo realizado
**Próxima Acción**: Iniciar Fase 2 - Crear estructura base del proyecto
