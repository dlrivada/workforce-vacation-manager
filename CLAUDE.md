# CLAUDE — Guía de colaboración para IA (estilo Claude)

Última actualización: 2025-11-09
Ámbito: Documentación, programación, testing, observabilidad y mantenimiento del proyecto

## Objetivo

Establecer reglas claras y verificables para que una IA contribuya a la documentación del repositorio sin romper la estructura bilingüe, manteniendo la coherencia, evitando duplicados y pasando los linters.

## Principios clave

- Separación estricta de idiomas: cada archivo en un solo idioma (EN o ES), nunca mixto.
- Un único README por raíz de idioma: `docs/en/README.md` y `docs/es/README.md`.
- Todo el contenido real vive en subcarpetas espejo: `architecture/`, `guides/`, `benchmarks/`, `executive/`, `observability/`, `http/`, `standards/`, `provenance/`, `maps/`.
- Los mapas de documentación son canónicos y deben mantenerse siempre actualizados y cruzados EN/ES.
- Usar diagramas Mermaid de forma consistente donde aporten claridad (arquitectura, flujos, estados).
- Mantener formato, fechas “Last Updated” y enlaces relativos correctos tras cada cambio.

## Estructura y ubicaciones canónicas

- Inglés (`docs/en/`):
  - Executive summary: `executive/EXECUTIVE_SUMMARY.md`
  - Map: `maps/DOCUMENTATION_MAP.md`
  - Guías: `guides/*.md` (p.ej., `DEPLOYMENT.md`, `TESTING.md`, `HTTP3_IMPLEMENTATION.md`, `performance-testing.md`, `SECURITY_CI.md`)
  - Arquitectura: `architecture/*.md` (p.ej., `OVERVIEW.md`, `PILOT0_PROBLEMS.md`)
  - Estándares: `standards/CODE_DOCUMENTATION_STANDARDS.md`
  - Observabilidad: `observability/overview.md`
  - Benchmarks: `benchmarks/PERFORMANCE_RESULTS.md`
  - Sobre el proyecto: `about/` (contexto), no en la raíz
- Español (`docs/es/`) con espejos 1:1:
  - Resumen ejecutivo: `executive/RESUMEN_EJECUTIVO.md`
  - Mapa: `maps/MAPA_DOCUMENTACION.md`
  - Guías: `guides/*.md` (p.ej., `DEPLOYMENT.md`, `TESTING.md`, `HTTP3_IMPLEMENTATION.md`, `performance-testing.md`, `SECURITY_CI.md`)
  - Arquitectura: `architecture/*.md` (p.ej., `OVERVIEW.md`, `PILOT0_PROBLEMS.md`)
  - Estándares: `standards/CODE_DOCUMENTATION_STANDARDS.md`
  - Observabilidad: `observability/overview.md`
  - Benchmarks: `benchmarks/PERFORMANCE_RESULTS.md`
  - Procedencia: `provenance/PROCEDENCIA.md` (ES es la versión canónica de procedencia)
  - Sobre el proyecto: `about/` (contexto), no en la raíz

## Mapa de documentación (reglas)

- EN: `docs/en/maps/DOCUMENTATION_MAP.md`
  - Debe enlazar con rutas relativas con prefijo `../` hacia subcarpetas, nunca a la raíz duplicada.
  - Debe enlazar a ES con: `../../es/maps/MAPA_DOCUMENTACION.md`.
- ES: `docs/es/maps/MAPA_DOCUMENTACION.md`
  - Debe enlazar con `../` hacia subcarpetas.
  - En “Cumplimiento y Procedencia”: usar `../provenance/PROCEDENCIA.md` y `../guides/SECURITY_CI.md`.
  - Debe enlazar a EN con: `../../en/maps/DOCUMENTATION_MAP.md`.
- Incluir fecha de última actualización y mantener consistencia de secciones/emoji.

## Linting de documentación

- Usar markdownlint.
- En documentos reales, respetar reglas comunes:
  - Espacios y líneas en blanco alrededor de bloques de código (MD031).
  - Listas rodeadas de líneas en blanco (MD032).
  - Jerarquía de encabezados coherente (MD001/MD003).
- Al terminar cambios estructurales, revisar que no queden restos de contenido viejo que disparen lint.

## Checklist de cambios en documentación

Antes de cerrar un PR:

1. Estructura y paridad
   - [ ] El contenido nuevo existe en EN y ES (cuando aplique) en rutas espejo
   - [ ] No hay archivos con idiomas mezclados
   - [ ] Solo hay un README en cada raíz de idioma
2. Mapas
   - [ ] EN map y ES map actualizados y cruzados correctamente
   - [ ] Enlaces relativos apuntan a subcarpetas canónicas
3. Lint y estilo
   - [ ] markdownlint sin errores en archivos tocados
   - [ ] Fechas “Last Updated” actualizadas donde proceda
4. Proveniencia y seguridad
   - [ ] En ES, `provenance/PROCEDENCIA.md` enlazado desde el mapa
   - [ ] Guía `guides/SECURITY_CI.md` enlazada desde ambos mapas

## Notas de contexto del repositorio (referencias)

- Políticas de bootstrap (contexto del proyecto): ambos pilotos deben generar 3 slots por día para el año actual y el siguiente en el arranque; los tests pueden usar rangos más cortos.
- CI/Seguridad (objetivo): Dependabot, CodeQL, SBOM (CycloneDX), MIT license; enlazar desde los mapas.
- Procedencia (clean-room): documento canónico en `docs/es/provenance/PROCEDENCIA.md`.

## Estilo y tono

- Claro, conciso y profesional.
- Incluir diagramas Mermaid cuando aporten.
- Evitar jergas internas o datos sensibles.

## Glosario rápido

- Stub: archivo mínimo que solo redirige a la ubicación canónica.
- Canónica: ubicación oficial del documento (no-duplicada).
- Paridad EN/ES: contenido equivalente en ambos idiomas y rutas espejo.

## Estructura del proyecto: Los tres pilotos

El proyecto implementa el mismo sistema de gestión de vacaciones en tres tecnologías diferentes:

### piloto-0 (Implementación base)

- **Tecnología**: Node.js + MongoDB
- **Puerto API**: 3001 (HTTP)
- **Base de datos**: MongoDB en puerto 27017
- **Características**: Implementación base (código original con patrones pre-modernos), sistema sin slots explícitos
- **Frontend**: No tiene (solo API)
- **Observabilidad**: MongoDB exporter para Prometheus

### piloto-NodeJs

- **Tecnología**: Node.js 20 + TypeScript + MySQL
- **Puerto API**: 3000 (HTTP)
- **Puerto Frontend**: 5173 (React + Vite)
- **Base de datos**: MySQL 8.0.22 en puerto 3306
- **Características**: Implementación moderna con TypeORM, sistema de slots
- **Frontend**: React con interfaces Worker, HR y Admin
- **Observabilidad**: MySQL exporter, métricas Prometheus, trazas OTLP a Jaeger
- **Tests**: Jest unitarios, Artillery para carga

### piloto-Net

- **Tecnología**: .NET 9 + C# 13 + PostgreSQL + Redis
- **Puerto API**: 5000 (HTTPS con HTTP/3)
- **Puerto Frontend**: 5174 (Blazor WebAssembly)
- **Bases de datos**:
  - PostgreSQL 16 en puerto 5432
  - Redis 7 en puerto 6379 (caché)
- **Características**: Implementación de alto rendimiento con Dapper (micro-ORM)
- **Frontends**:
  - Blazor WebAssembly (C#) - preferido por el equipo .NET
  - React (JavaScript) - implementación alternativa
- **Observabilidad**: PostgreSQL exporter, Redis exporter, métricas Prometheus, trazas OTLP
- **Tests**: xUnit unitarios, Artillery para carga
- **Certificados**: Usa certificados auto-firmados en `https/aspnetapp.pfx`

## Reglas de programación y arquitectura

### Principios generales

1. **Paridad funcional**: Los tres pilotos deben implementar las mismas funcionalidades
2. **Idiosincrasia tecnológica**: Cada piloto usa las mejores prácticas de su stack
3. **Clean room**: El código debe ser original, no copiado de fuentes externas
4. **Slots por día**: Máximo 3 slots por departamento y día (regla de negocio crítica)

### Estructura de endpoints comunes

Todos los pilotos deben implementar estos endpoints:

#### Worker endpoints

- `POST /requests/day` - Solicitar un día de vacaciones
- `POST /requests/week` - Solicitar una semana completa

#### HR endpoints

- `GET /admin/day-allocations` - Ver asignaciones de un día específico
  - Query params: `day` (YYYY-MM-DD), `deptIdHex` (string)

#### Admin endpoints

- `GET /admin/stats` - Estadísticas del sistema
- `GET /admin/check-duplicates` - Detectar duplicados (empleado con múltiples slots mismo día)
- `GET /admin/check-constraints` - Detectar violaciones del límite de 3 slots/día
- `GET /admin/audit-trail` - Consultar eventos de auditoría
  - Query params opcionales: `correlationId`, `day`, `limit`
- `POST /admin/bootstrap` - Inicializar base de datos (solo piloto-Net por ahora)

#### Monitoring endpoints

- `GET /health` - Health check
- `GET /metrics` - Métricas Prometheus

### Reglas de base de datos

#### Bootstrap de datos

- **Política**: Generar 3 slots por día para el año actual y el siguiente
- **Tests**: Pueden usar rangos más cortos para agilizar
- **Comandos**:
  - piloto-Net: `curl -sk -X POST https://localhost:5000/admin/bootstrap`
  - piloto-NodeJs: No implementado aún
  - piloto-0: No implementado aún

#### Migraciones y esquema de base de datos

- **piloto-NodeJs**: TypeORM migrations en `api/src/migrations/`
  - Ejecutar: `npm run typeorm:migration:run`
  - Generar: `npm run typeorm:migration:generate -- -n NombreMigracion`
- **piloto-Net**: Usa Dapper (micro-ORM sin migraciones)
  - Schema SQL embebido en `src/Api/Data/DatabaseInitializer.cs`
  - Crea tablas e índices automáticamente al iniciar la aplicación
  - Usa `CREATE TABLE IF NOT EXISTS` y `CREATE INDEX IF NOT EXISTS`
  - Tablas: `day_slots`, `audit_events`, `idempotency_keys`
  - Para modificar schema: editar DatabaseInitializer.cs y reiniciar

### Frontends

#### React (piloto-NodeJs, piloto-Net alternativo)

- **Framework**: React 18 + Vite
- **Estructura**: Componentes funcionales con hooks
- **Páginas requeridas**:
  - Home: Landing page con descripción de características
  - Worker: Formularios para solicitar día individual o semana completa
  - HR: Consultar asignaciones de un día específico
  - Admin: Estadísticas, duplicados, violaciones de constraints

#### Blazor WebAssembly (piloto-Net, preferido)

- **Framework**: Blazor WebAssembly + .NET 9
- **Deployment**: Multi-stage Docker (build con SDK, serve con nginx)
- **Configuración API**: Via `wwwroot/appsettings.json`
- **Binding de fechas**: Usar `DateTime` (no string) para `<input type="date">`
- **Páginas requeridas**: Las mismas que React (Home, Worker, HR, Admin)
- **nginx**: Configurar MIME types para `.wasm`, cache inmutable para `_framework/`

### Reglas de Docker

#### Estructura docker-compose

Cada piloto tiene su propio `docker-compose.yml` con:

- Base(s) de datos con healthcheck
- API con depends_on esperando DB healthy
- Frontend(s) (si aplica)
- Artillery para pruebas de carga
- Exporters para observabilidad (Prometheus)
- Dos redes: `{piloto}-internal` y `observability` (externa)

#### Puertos reservados

- 3001: piloto-0 API
- 3000: piloto-NodeJs API
- 5000: piloto-Net API (HTTPS)
- 5173: piloto-NodeJs React frontend
- 5174: piloto-Net Blazor frontend
- 3002: Grafana
- 9090: Prometheus
- 16686: Jaeger UI
- 3100: Loki
- 27017: MongoDB (piloto-0)
- 3306: MySQL (piloto-NodeJs)
- 5432: PostgreSQL (piloto-Net)
- 6379: Redis (piloto-Net)

#### Comandos Docker comunes

```bash
# Iniciar piloto con observabilidad
cd {piloto} && docker-compose up -d

# Ver logs
docker logs {container-name} --tail 50 -f

# Reiniciar servicio
docker-compose restart {service-name}

# Reconstruir tras cambios
docker-compose build {service-name}
docker-compose up -d {service-name}

# Limpiar todo
docker-compose down -v
```

## Testing y calidad

> 📊 **Cobertura Total de Tests**: 398 tests a través de todos los pilotos
>
> - **Backend**: 336 tests (Mocha, Jest, xUnit)
> - **Frontend**: 62 tests (Vitest, bUnit)
> - **Load Tests**: 9 configuraciones Artillery
> - **Benchmarks**: BenchmarkDotNet (.NET)
> - **Tests Avanzados**: Property-based (FsCheck), Mutation (Stryker), Snapshot (Verify)
>
> **Documentación completa**: [Test Catalog](./docs/en/guides/TEST_CATALOG.md)

### Tests unitarios e integración

#### piloto-0 (Mocha + Chai)

- **Ubicación**: `tests/unit/api.test.js`, `tests/unit/health.test.js`
- **Ejecutar**: `cd piloto-0 && npm test`
- **Requisito**: MongoDB corriendo (`docker-compose up -d mongo`)
- **Total**: 14 tests (12 pasando, 2 pending)
- **Tipo**: Tests de integración con MongoDB real
- **Propósito**: **Documentan problemas de patrones pre-modernos**:
  - ❌ Sin idempotencia (duplicados al reintentar)
  - ❌ Sin verificación de capacidad (sobrecupo posible)
  - ❌ Semanas no atómicas (fallos parciales)
  - ❌ Sin transacciones (condiciones de carrera)

#### piloto-NodeJs (Jest + Vitest)

**Backend (Jest)**:

- **Ubicación**: `api/tests/`
- **Ejecutar**: `cd piloto-NodeJs/api && npm test`
- **Cobertura**: `npm run test:coverage` (~48% lógica de negocio)
- **Total**: 32 tests
  - `allocation.service.test.ts` (8 tests)
  - `allocation.week.service.test.ts` (6 tests)
  - `audit.service.test.ts` (4 tests)
  - `integration/` (14 tests)
- **Características**: Servicios de negocio, repositorios, mocks TypeORM

**Frontend (Vitest)**:

- **Ubicación**: `front/src/types/hateoas.test.ts`, `front/src/components/HateoasActions.test.tsx`
- **Ejecutar**: `cd piloto-NodeJs/front && npm test`
- **Total**: 30 tests
  - 18 tests de utilidades HATEOAS
  - 12 tests de componentes React
- **Características**: Testing de componentes, helpers HATEOAS

**Total piloto-NodeJs**: 62 tests (32 backend + 30 frontend)

#### piloto-Net (xUnit + bUnit + FsCheck + Stryker + Verify)

**Backend (xUnit)**:

- **Ubicación**: `tests/`
- **Ejecutar**: `cd piloto-Net && dotnet test`
- **Cobertura**: `dotnet test --collect:"XPlat Code Coverage"` (84.1% lógica de negocio)
- **Total**: 290 tests
  - `IntegrationTests.cs` (8 tests)
  - `AdminEndpointsTests.cs` (12 tests)
  - `VacationServiceTests.cs` (9 tests)
  - `HateoasIntegrationTests.cs` (tests HATEOAS)
  - `Domain/` (tests de lógica pura)
  - `Decorators/` (55+ tests)
  - `Contracts/` (8 tests de contrato)
  - `Snapshots/` (tests de snapshot con Verify)
  - `Hypermedia/` (tests de generación de links)

**Frontend Blazor (bUnit)**:

- **Ubicación**: `blazor-front.Tests/`
- **Ejecutar**: `cd piloto-Net/blazor-front.Tests && dotnet test`
- **Total**: 24 tests
  - `HateoasHelpersTests.cs` (13 tests)
  - `HateoasActionsComponentTests.cs` (11 tests)
- **Framework**: bUnit (DOM in-memory, xUnit runner)

**Frontend React (Vitest)**:

- **Ubicación**: `front/src/types/hateoas.test.ts`, `front/src/components/HateoasActions.test.tsx`
- **Ejecutar**: `cd piloto-Net/front && npm test`
- **Total**: 8 tests
  - Tests de utilidades HATEOAS
  - Tests de componentes React
- **Framework**: Vitest (Vite-native)

**Benchmarks (BenchmarkDotNet)**:

- **Ubicación**: `Benchmarks/`
- **Ejecutar**: `cd piloto-Net/Benchmarks && dotnet run -c Release`
- **Características**: Micro-benchmarks de funciones puras, overhead decorators
- **Nota**: Siempre ejecutar en modo Release

**Testing Avanzado**:

- **Property-based (FsCheck)**: `dotnet test --filter "Category=Property"` - 36+ tests verificando invariantes
- **Mutation (Stryker.NET)**: `cd tests && dotnet stryker` - Verifica calidad de tests (objetivo 90%+)
- **Snapshot (Verify)**: `dotnet test --filter "ResponseSnapshotTests"` - Validación estructura API

**Total piloto-Net**: 322 tests (290 backend + 24 Blazor + 8 React)

### Tests de carga (Artillery)

#### Ubicación

- piloto-0: `tests/artillery/opening-window.yml`
- piloto-NodeJs: `tests/artillery/*.yml` (múltiples escenarios)
- piloto-Net: `tests/artillery/opening-window.yml`

#### Ejecutar tests de carga

```bash
# piloto-NodeJs
cd piloto-NodeJs
docker-compose run --rm artillery run opening-window.yml
docker-compose run --rm artillery run stress-controlled.yml

# piloto-Net
cd piloto-Net
docker-compose run --rm artillery run opening-window.yml

# piloto-0 (diferente sintaxis)
cd piloto-0
docker-compose up artillery
```

#### Escenarios típicos

- `opening-window.yml`: Muchos usuarios solicitando últimos slots del mismo día
- `stress-controlled.yml`: Carga controlada escalando progresivamente
- `sustained-load-test.yml`: Carga sostenida durante tiempo prolongado
- `high-load.yml`: Carga muy alta para probar límites

### Reglas de commits de tests

- NUNCA commitear tests fallando
- Si se añade funcionalidad, añadir tests correspondientes
- Si se modifica API, actualizar tests existentes
- Ejecutar tests antes de cada commit
- Los tests deben ser deterministas (no flaky)

### Política de resolución de fallos en tests (CRÍTICA)

**Principio fundamental**: El código debe hacer aquello para lo que ha sido diseñado, NO pasar tests a toda costa.

**Cuando un test falla, evaluar en este orden**:

1. **¿El test quedó obsoleto?**
   - ✅ CORRECTO: Actualizar el test para reflejar la nueva implementación correcta
   - ✅ CORRECTO: Actualizar mocks para reflejar cambios en dependencias
   - ❌ INCORRECTO: Marcar `.skip`, `.todo`, o comentar el test

2. **¿El código tiene un bug?**
   - ✅ CORRECTO: Arreglar el código para que haga lo que debe hacer según su diseño
   - ✅ CORRECTO: Entender el "espíritu" del código y arreglarlo correctamente
   - ❌ INCORRECTO: Modificar el código solo para pasar el test específico (ej: hardcodear valores)

3. **¿El mock no refleja la realidad?**
   - ✅ CORRECTO: Actualizar el mock para simular correctamente el comportamiento real
   - ✅ CORRECTO: Si el código real hace 2 queries, el mock debe simular 2 queries
   - ❌ INCORRECTO: Simplificar artificialmente el código para que el mock funcione

**ATAJOS PROHIBIDOS**:

- ❌ Marcar tests como `.skip`, `.only`, `.todo` o comentarlos para ocultar fallos
- ❌ Usar `@Ignore`, `[Ignore]`, `xdescribe`, `xit` para esquivar tests
- ❌ Mockear artificialmente para evitar testear lógica real
- ❌ Hardcodear valores de retorno específicos solo para pasar un test (ej: `return 5` en lugar de `return a + b`)
- ❌ Modificar el test para que acepte comportamiento incorrecto
- ❌ Añadir condicionales en el código solo para hacer pasar tests

**SOLUCIONES CORRECTAS**:

- ✅ Si el test espera que `sum(2, 3)` devuelva `5`, implementar la suma correctamente, NO hardcodear `return 5`
- ✅ Si la implementación cambió de 1 query a 2 queries, actualizar los mocks para simular ambas queries
- ✅ Si un test snapshot falló porque la API mejoró su respuesta, actualizar el snapshot Y verificar que la mejora es correcta
- ✅ Si un test de integración falla, investigar si es un problema real de comportamiento

**Ejemplo de análisis correcto (caso real en este proyecto)**:

```typescript
// ❌ INCORRECTO (atajo):
test.skip('allocates successfully when slot available', async () => {
  // Test marcado como .skip para ocultar el problema
});

// ✅ CORRECTO (solución real):
// El código hace 2 queries secuenciales:
// 1. SELECT para encontrar slot
// 2. COUNT para verificar capacidad
// Por lo tanto, el mock debe simular ambas:
const queryMock = jest.fn() as any;
queryMock
  .mockResolvedValueOnce(rows)           // Primera query
  .mockResolvedValueOnce([countResult]); // Segunda query
```

**Justificación de fallos aceptables**:

Solo se acepta que un test falle temporalmente si:

- Se documenta explícitamente el bug conocido en el código
- Se crea un issue/task para arreglarlo
- El fallo es intencionado para documentar un problema (ej: piloto-0 documenta problemas de patrones pre-modernos)

En todos los demás casos, los tests deben pasar al 100% antes de commitear.

## Scripts de automatización y testing

El proyecto incluye scripts para benchmarking, testing y gestión de datos. **Migración PowerShell → C# (2025-11-11)**: El piloto-Net ahora usa aplicaciones C# de archivo único (`.cs`) ejecutadas con `dotnet run --file`, integrando las utilidades compartidas en la librería `Shared/ScriptSupport`. El piloto-NodeJs comenzó la misma transición y ya cuenta con scripts `.cs` canónicos (`test-api.cs`, `test-api-extended.cs`, `initialize-test-data.cs`, `reset-test-data.cs`, `monitor-system.cs`) más una librería compartida análoga bajo `piloto-NodeJs/scripts/Shared/ScriptSupport`.

### Scripts raíz (migración PowerShell → C# en curso)

#### Benchmarking cruzado

- **`scripts/start-benchmarks.cs`**: ⭐ Script principal de inicio de benchmarks y observabilidad
- **`scripts/benchmark-nodejs.cs`**: Benchmark completo piloto Node.js
- **`scripts/benchmark-dotnet.cs`**: Benchmark completo piloto .NET
- **`scripts/run-benchmarks-comparison.cs`**: Comparación automatizada entre pilotos

#### Testing de carga

- **`scripts/EXTREME-load-test.cs`**: ⭐ Prueba de estrés extremo (usado en docs/observability)
- **`scripts/generate-load-all-pilots.cs`**: Generación de carga multi-piloto

#### Análisis y utilidades

- **`scripts/compare-results.cs`**: Comparación y análisis de resultados de benchmarks
- **`scripts/update_dashboards.py`**: Actualización de dashboards Grafana con etiquetas de piloto

### Scripts por piloto

#### piloto-0 (Implementación base) - C# (`dotnet run`)

- **`piloto-0/scripts/test-api.cs`**: Testing de API que documenta fallos conocidos (idempotencia, overbooking)
- **`piloto-0/scripts/Shared/ScriptSupport/`**: Librería compartida con utilidades HTTP y Docker para MongoDB

#### piloto-NodeJs - Migración en curso (C# + PowerShell)

**Infraestructura C# (desde 2025-11-11):**

- **`scripts/test-api.cs`**: ⭐ CANÓNICO - Validación de API (equivalente al flujo de piloto-Net)
- **`scripts/test-api-extended.cs`**: ⭐ CANÓNICO - Pruebas extendidas de concurrencia e idempotencia
- **`scripts/initialize-test-data.cs`**: ⭐ CANÓNICO - Inicializar datos de prueba (MySQL)
- **`scripts/reset-test-data.cs`**: ⭐ CANÓNICO - Resetear datos de prueba (MySQL)
- **`scripts/monitor-system.cs`**: ⭐ CANÓNICO - Monitor en tiempo real durante benchmarks
- **`scripts/Shared/ScriptSupport/`**: Librería compartida (`ScriptGlobals`, `DockerHelpers`, `TestRunner`)

**Benchmarking (scripts/ PowerShell):**

- **`benchmark-performance-v2.ps1`**: ⭐ CANÓNICO - Benchmark comprehensivo (usar este)
- **`benchmark-nodejs-optimized.cs`**: ⭐ CANÓNICO - Benchmark optimizado

**Testing adicional (legado en `.backup/20251111_legacy_scripts`):**

- **`test-api.ps1`**: Copia histórica para comparaciones puntuales (ahora almacenada en backup)
- **`test-api-extended.ps1`**: Stub PowerShell preservado en backup; redirige a `test-api-extended.cs`

**Tests rápidos (tests/scripts/):**

- **`benchmark-simple.ps1`**: ⭐ CANÓNICO - Benchmark rápido para tests (diferente del de `scripts/`)

**Utilidades (scripts/):**

- **`reset-test-data.cs`**: ⭐ Resetear datos de prueba (el stub `reset-test-data.ps1` imprime aviso)
- **`initialize-test-data.cs`**: ⭐ Inicializar datos de prueba (el stub `initialize-test-data.ps1` imprime aviso)
- **`monitor-system.cs`**: ⭐ Monitorización del sistema (el stub `monitor-system.ps1` imprime aviso)
- **`update-observability.cs`**: Actualizar configuración de observabilidad (reinicios, build opcional)

#### piloto-Net - Aplicaciones C# de archivo único (`dotnet run --file`)

**Fecha migración**: 2025-11-11
**PowerShell scripts movidos a**: `.backup/scripts-ps1-20251109/`
**Infraestructura**: Librería compartida `piloto-Net/scripts/Shared/ScriptSupport`
**Beneficios**: Tooling oficial .NET 10 + C# 14, top-level statements, async/await nativo, tipado fuerte, sin dependencia de herramientas externas

**Testing y validación (scripts/):**

- **`test-api.cs`**: ⭐ CANÓNICO - Validación de API (8 tests: health, day, week, idempotency)
- **`test-api-extended.cs`**: ⭐ CANÓNICO - Tests de concurrencia (12 tests: race conditions, límites de slots)
- **`test-api-dotnet.cs`**: Tests de integración específicos piloto-Net

**Utilidades de datos (scripts/):**

- **`reset-test-data.cs`**: ⭐ Resetear datos de prueba (PostgreSQL)
- **`initialize-test-data.cs`**: ⭐ Inicializar datos de prueba
- **`generate-dev-cert.cs`**: ⭐ Generar certificados HTTPS de desarrollo

**Benchmarking (scripts/):**

- **`benchmark-simple.cs`**: Benchmark ligero de smoke testing
- **`benchmark-optimized.cs`**: Benchmark completo optimizado
- **`run-benchmarks.cs`**: Orquestación y comparación .NET vs Node

**Helpers compartidos (`scripts/Shared/ScriptSupport/`):**

- **`ScriptSupport.csproj`**: Librería común (.NET 10)
- **`ScriptGlobals.cs`**: Configuración, DI ligera y helpers de HTTP
- **`DockerHelpers.cs`**: Utilidades Docker/PostgreSQL
- **`TestRunner.cs`** y amigos: Reporting de resultados, auditoría, medición de latencia

**Ejecutar scripts C#:**

```bash
# Desde la raíz del repositorio
dotnet run --file piloto-Net/scripts/test-api.cs -- --base-url https://localhost:5299

# Desde el directorio de scripts
cd piloto-Net/scripts
dotnet run --file test-api.cs -- --base-url https://localhost:5299

# Argumentos adicionales se pasan tras --
dotnet run --file run-benchmarks.cs -- --duration 60s --pilots dotnet,node
```

**Logro importante durante migración (commit 7097099):**

Durante la migración se descubrió y corrigió un **race condition crítico** en la asignación de slots:

- **Problema**: Solicitudes concurrentes podían exceder el límite variable de slots por día
- **Solución**: PostgreSQL advisory locks (`pg_advisory_xact_lock()`) para crear mutex por (period, dept, day)
- **Resultado**: `test-api-extended.cs` ahora pasa 12/12 tests perfectamente
- **Implementado en**: VacationRepository.cs:101-169
- **Verificado también en**: piloto-NodeJs (allocation.service.ts) con estrategia similar
- **Documentado en**: `.backup/scripts-ps1-20251109/README.md`

### Convenciones de uso

**Benchmarking:**

1. **Comparación entre pilotos**: Usar `scripts/run-benchmarks-comparison.cs`
2. **Benchmark individual Node.js**: Usar `piloto-NodeJs/scripts/benchmark-performance-v2.ps1`
3. **Benchmark individual .NET**: Usar `piloto-Net/scripts/benchmark-optimized.cs`
4. **Test rápido**: Usar `piloto-{X}/tests/scripts/benchmark-simple.{ps1|cs}`

**Testing:**

1. **Validación de API Node.js**: `piloto-NodeJs/scripts/test-api.ps1`
2. **Validación de API .NET**: `piloto-Net/scripts/test-api.cs`
3. **Tests extendidos Node.js**: `piloto-NodeJs/scripts/test-api-extended-fixed.ps1`
4. **Tests extendidos .NET**: `piloto-Net/scripts/test-api-extended.cs`

**Datos de prueba:**

1. **Resetear Node.js**: `piloto-NodeJs/scripts/reset-test-data.ps1`
2. **Resetear .NET**: `piloto-Net/scripts/reset-test-data.cs`
3. **Inicializar**: Usar `initialize-test-data.{ps1|cs}` en scripts/ del piloto

### Scripts movidos a backup

**2025-10-12** - Ver `.backup/scripts-20251012/README.md` (PowerShell cleanup):

- Scripts duplicados (benchmark-simple-net.ps1, etc.)
- Scripts supersedidos (-v2, -fixed versions)
- Scripts de debug temporales (debug-*.ps1)
- Scripts con funcionalidad solapada

**2025-11-09** - Ver `.backup/scripts-ps1-20251109/README.md` (Migración PowerShell → C#):

| PowerShell Script | C# Script | Estado |
|---|---|---|
| `test-api.ps1` | `test-api.cs` | ✅ Migrado & Testeado (8/8 passing) |
| `test-api-extended.ps1` | `test-api-extended.cs` | ✅ Migrado & Testeado (12/12 passing) |
| `test-api-dotnet.ps1` | `test-api-dotnet.cs` | ✅ Migrado & Testeado (8/8 passing) |
| `reset-test-data.ps1` | `reset-test-data.cs` | ✅ Migrado & Testeado |
| `initialize-test-data.ps1` | `initialize-test-data.cs` | ✅ Migrado & Testeado |
| `generate-dev-cert.ps1` | `generate-dev-cert.cs` | ✅ Migrado & Testeado |
| `benchmark-simple.ps1` | `benchmark-simple.cs` | ✅ Migrado & Funcionando |
| `benchmark-optimized.ps1` | `benchmark-optimized.cs` | ✅ Migrado & Funcionando |
| `run-benchmarks.ps1` | `run-benchmarks.cs` | ✅ Migrado & Funcionando |

**Migración completada 100% (9/9 scripts funcionales)**

**Cambios clave durante migración:**

**Phase 1:**

1. **PostgreSQL Fixes**: Fixed `decode()` usage - columns are TEXT, not bytea
2. **Container Names**: Updated from `piloto-net-*-1` to `dotnet-*`
3. **JSON Casing**: Fixed property casing (lowercase `status` instead of `Status`)
4. **SQL Syntax**: Fixed HAVING clauses and column names for PostgreSQL
5. **Race Condition Fix**: Implemented PostgreSQL advisory locks in repository (commit 7097099)

**Phase 2:**
6. **Dynamic to Strong Typing**: Replaced `dynamic` with `TestConfig` class in benchmarks
7. **Response Time Tracking**: Added `ResponseTime` property to `ApiResponse` with `Stopwatch`
8. **HTTPS Support**: Updated all URLs from HTTP to HTTPS (port 5000)
9. **Test Fixes**: Fixed test-api-dotnet.cs from SQLite to PostgreSQL (8/8 passing)

### Reglas de mantenimiento de scripts

1. **NO crear versiones (-v2, -v3)**: Usar git branches en su lugar
2. **NO crear scripts -fixed**: Arreglar el original y commitear
3. **NO crear scripts debug-***: Usar debugger del IDE o añadir logging temporal
4. **SÍ documentar propósito**: Añadir comentario al inicio del script
5. **SÍ nombrar claramente**: `{propósito}-{variante}.{ps1|cs}` (ej: `benchmark-optimized.cs`)
6. **SÍ limpiar periódicamente**: Mover scripts obsoletos a `.backup/scripts-{fecha}/`
7. **Para piloto-Net**: Preferir aplicaciones C# de archivo único (.cs) ejecutadas con `dotnet run --file`

## Observabilidad y monitoreo

### Stack de observabilidad

El proyecto usa un stack completo definido en `docker-compose.observability.yml`:

#### Métricas (Prometheus)

- **Puerto**: 9090
- **Configuración**: `observability/prometheus/prometheus.yml`
- **Targets monitorizados**:
  - APIs de los 3 pilotos
  - Bases de datos (MongoDB, MySQL, PostgreSQL, Redis)
  - Sistema (cadvisor para contenedores, node-exporter para host)
- **Scrape interval**: 5 segundos
- **Exporters usados**:
  - percona/mongodb_exporter para MongoDB
  - prom/mysqld-exporter para MySQL
  - prometheuscommunity/postgres-exporter para PostgreSQL
  - oliver006/redis_exporter para Redis

#### Visualización (Grafana)

- **Puerto**: 3002
- **Credenciales**: admin/admin
- **Dashboards**: `observability/grafana/dashboards/`
- **Datasources**: Configurados automáticamente (Prometheus, Loki, Jaeger)
- **Provisioning**: Automático via `observability/grafana/provisioning/`

#### Logs (Loki + Promtail)

- **Loki puerto**: 3100
- **Configuración**: `observability/loki/loki-config.yml`
- **Promtail**: Recolecta logs de contenedores Docker
- **Retention**: Configurado en Loki config

#### Trazas (Jaeger)

- **Puerto UI**: 16686
- **Puerto OTLP**: 4317 (gRPC), 4318 (HTTP)
- **APIs configuradas**: piloto-NodeJs y piloto-Net envían trazas OTLP
- **Variable de entorno**: `OTEL_EXPORTER_OTLP_ENDPOINT=http://shared-jaeger:4317`

### Iniciar observabilidad

```bash
# Iniciar stack de observabilidad
docker-compose -f docker-compose.observability.yml up -d

# Verificar servicios
docker-compose -f docker-compose.observability.yml ps

# Ver logs
docker-compose -f docker-compose.observability.yml logs -f {service}

# Parar todo
docker-compose -f docker-compose.observability.yml down
```

### Métricas custom en APIs

#### piloto-NodeJs (prom-client)

```typescript
// Contador de requests
http_requests_total{method, endpoint, status_code}

// Histograma de duración
http_request_duration_seconds{method, endpoint, status_code}
```

#### piloto-Net (prometheus-net)

```csharp
// Métricas automáticas ASP.NET Core
http_request_duration_seconds{code, method, controller, action, endpoint}

// Métricas custom se añaden según necesidad
```

### Verificar que observabilidad funciona

```bash
# Verificar Prometheus targets
curl -s http://localhost:9090/api/v1/targets | grep '"health":"up"'

# Verificar métricas de un piloto
curl -s http://localhost:3000/metrics | grep http_requests_total
curl -sk https://localhost:5000/metrics | grep http_request_duration

# Verificar Loki
curl -s http://localhost:3100/loki/api/v1/labels

# Verificar Jaeger services
curl -s http://localhost:16686/api/services
```

## Documentación de API

### Especificaciones OpenAPI

Cada piloto mantiene:

- `api-specification.json`: OpenAPI 3.0 spec completa
- `api-requests.http`: Ejemplos de requests para VSCode REST Client / IntelliJ HTTP Client

#### Mantener sincronizadas

Cuando se añade/modifica un endpoint:

1. Actualizar el código del endpoint en los 3 pilotos
2. Actualizar `api-specification.json` en los 3 pilotos:
   - Añadir path y método
   - Definir parámetros (query, path, body)
   - Definir schemas de request/response
   - Añadir ejemplos realistas
3. Actualizar `api-requests.http` en los 3 pilotos:
   - Añadir ejemplo de request
   - Incluir comentarios explicativos
   - Usar variables `{{baseUrl}}` para portabilidad
4. Swagger UI se genera automáticamente desde las anotaciones del código (no requiere actualización manual)

#### Formato de ejemplos en OpenAPI

- Fechas: `2026-12-25` (formato ISO YYYY-MM-DD)
- IDs hexadecimales: 32 caracteres (ej: `aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa`)
- Usar ejemplos realistas y consistentes entre pilotos

## Seguridad y certificados

### Certificados HTTPS (piloto-Net)

El piloto .NET usa HTTPS con HTTP/3 (QUIC):

- **Certificado**: `piloto-Net/https/aspnetapp.pfx`
- **Password**: `YourSecurePassword123`
- **Generación**: Script en `piloto-Net/https/generate-cert.sh`
- **Configuración Docker**: Montado como volumen read-only

```bash
# Regenerar certificado si es necesario
cd piloto-Net/https
./generate-cert.sh
```

### Reglas de seguridad

- NO commitear secretos reales (usar valores de ejemplo para desarrollo)
- NO commitear archivos `.env` con credenciales reales
- Usar certificados auto-firmados solo para desarrollo
- Las contraseñas en docker-compose son para desarrollo local únicamente
- Para producción: usar secrets management (no cubierto en este proyecto)

## Flujo de trabajo con Claude

### Al añadir nueva funcionalidad

1. **Analizar requisito**: Entender qué se pide y en qué pilotos aplica
2. **Verificar paridad**: Si aplica a todos los pilotos, implementar en los 3
3. **Implementar código**:
   - Respetar convenciones de cada stack
   - Añadir manejo de errores apropiado
   - Incluir logging donde corresponda
4. **Añadir tests**:
   - Tests unitarios para nueva lógica
   - Actualizar tests existentes si hay breaking changes
   - Verificar que todos los tests pasen
5. **Actualizar documentación**:
   - OpenAPI specs (`api-specification.json`)
   - HTTP request examples (`api-requests.http`)
   - README del piloto si cambia arquitectura
   - Documentación en `docs/` si es feature mayor
6. **Verificar observabilidad**:
   - Nuevos endpoints exponen métricas
   - Logs apropiados se generan
   - Trazas se propagan correctamente

### Al debugear problemas

1. **Reproducir localmente**:

   ```bash
   docker-compose logs {service} --tail 100
   docker-compose ps
   docker stats
   ```

2. **Verificar bases de datos**:

   ```bash
   # MongoDB (piloto-0)
   docker exec -it {mongo-container} mongosh

   # MySQL (piloto-NodeJs)
   docker exec -it nodejs-mysql mysql -u app -papp vacations

   # PostgreSQL (piloto-Net)
   docker exec -it dotnet-postgres psql -U app -d vacations
   ```

3. **Verificar métricas y logs**:
   - Grafana: <http://localhost:3002>
   - Prometheus: <http://localhost:9090>
   - Jaeger: <http://localhost:16686>
4. **Revisar código**:
   - Buscar con Grep/Glob antes de modificar
   - Entender contexto completo del archivo
   - Verificar tests relacionados

### Al hacer refactoring

1. **Tests primero**: Asegurar que hay tests que cubren comportamiento actual
2. **Refactor incremental**: Cambios pequeños y verificables
3. **Ejecutar tests tras cada cambio**: `npm test` o `dotnet test`
4. **Verificar que no se rompe nada**:

   ```bash
   # Reconstruir y probar
   docker-compose build {service}
   docker-compose up -d {service}
   # Ejecutar smoke tests
   curl -s http://localhost:{port}/health
   ```

5. **Actualizar documentación**: Si cambian interfaces públicas

## Troubleshooting común

### Conflictos de puertos

```bash
# Identificar qué usa el puerto
netstat -ano | findstr :{port}  # Windows
lsof -i :{port}                  # Linux/Mac

# Solución: Cambiar puerto en docker-compose.yml
ports:
  - "{nuevo-puerto}:{puerto-interno}"
```

### Contenedor no inicia

```bash
# Ver logs detallados
docker-compose logs {service}

# Ver estado
docker-compose ps

# Reconstruir desde cero
docker-compose down
docker-compose build --no-cache {service}
docker-compose up -d
```

### Tests fallando

```bash
# Ver output detallado
npm test -- --verbose          # Node.js
dotnet test --logger "console;verbosity=detailed"  # .NET

# Ejecutar test específico
npm test -- -t "nombre del test"
dotnet test --filter "FullyQualifiedName~NombreTest"
```

### Base de datos no responde

```bash
# Verificar healthcheck
docker inspect {db-container} | grep -A 10 Health

# Conectar manualmente
docker exec -it {db-container} {comando-cli}

# Recrear volumen (CUIDADO: borra datos)
docker-compose down -v
docker-compose up -d
```

### Métricas no aparecen en Grafana

```bash
# Verificar Prometheus scraping
curl http://localhost:9090/api/v1/targets

# Verificar que API expone métricas
curl http://localhost:{api-port}/metrics

# Verificar datasource en Grafana
# UI -> Configuration -> Data Sources -> Test
```

## Mantenimiento de este CLAUDE.md

- Actualizar cuando cambie la estructura de documentación o se introduzcan nuevas carpetas temáticas
- Actualizar cuando se añadan nuevos pilotos, tecnologías o herramientas
- Actualizar cuando cambien reglas de negocio, arquitectura o convenciones
- Registrar "Última actualización" con fecha ISO o legible
- Mantener ejemplos de código actualizados y funcionales

## Terminología sobre Piloto-0 (originalidad)

- No utilizar “legacy/heredado/legado” para referirse al Piloto-0.
- Fórmula recomendada EN: “Baseline implementation (original code with pre‑modern patterns)”
- Fórmula recomendada ES: “Implementación base (código original con patrones pre‑modernos/previos a mejores prácticas)”
- Objetivo: dejar claro que el código es 100% original y que su propósito es documentar problemas de estilo/arquitectura previos a las mejores prácticas modernas.
- En UIs y documentación, usar “Baseline/Implementación base”; mantener identificadores técnicos internos (ej. métricas, nombres de contenedor) solo si cambiarlos rompe compatibilidad.

## Cobertura de tests (política)

Regla general: medimos y elevamos la cobertura únicamente en la parte core que resuelve el problema de negocio (asignación de vacaciones, idempotencia, locking, validaciones). El resto (boilerplate de hosting, observabilidad, wiring) no entra en el conteo.

- Incluir en cobertura: `VacationApi.Services.*` en .NET; servicios de negocio en Node (allocation, audit) y validaciones.
- Excluir de cobertura: Program/Startup, Endpoints/Controllers, Middleware, Observability/Telemetry, Configuration, Data (bootstrap), Models (POCOs) y utilidades de arranque.
- Node: el badge usa solo unit tests y excluye rutas/controladores/infra/legacy.
- .NET: el badge se genera con Coverlet + ReportGenerator filtrando por `VacationApi.Services.*`.
- Si un módulo no tiene sentido testearlo (p. ej., puro wiring o métricas), se excluye explícitamente mediante configuración.

## Política de contribuciones y colaboración

### Repositorio público - Solo lectura para visitantes

Este es un **repositorio público** con una política estricta de contribuciones:

- **Propietario único**: Solo el propietario del repositorio (dlrivada) realiza commits y push de código
- **Visitantes**: Tienen acceso de **solo lectura** para:
  - Clonar el repositorio
  - Estudiar el código
  - Ejecutar los pilotos localmente
  - Revisar documentación
- **NO se aceptan**:
  - Pull requests externos
  - Issues de contribución de código
  - Forks con intención de merge

### Configuración de GitHub recomendada

Para reforzar esta política, configurar en GitHub:

1. **Settings → Collaborators**: Asignar rol "Read" (no "Write" ni "Admin")
2. **Settings → Branches → Branch protection rules** (para `main`):
   - ✅ Require pull request reviews before merging (desactivado o solo owner)
   - ✅ Dismiss stale pull request approvals when new commits are pushed
   - ✅ Restrict who can push to matching branches → Solo owner
3. **Settings → General → Features**:
   - ✅ Issues: Desactivado (o solo para tracking interno)
   - ✅ Discussions: Desactivado
   - ✅ Projects: Opcional (solo owner)
   - ❌ Wiki: Desactivado

### Razones de esta política

- **Proyecto de investigación personal**: Comparación técnica entre stacks
- **Control de calidad**: Un solo autor garantiza coherencia arquitectural
- **Documentación de aprendizaje**: El código documenta decisiones y experimentos personales
- **Clean-room development**: Todo el código es original del propietario

### Proyecto congelado

- El repositorio cuenta una comparación hecha en un momento concreto (octubre y noviembre de 2025) y se conserva tal cual: su intención es de lectura
- ❌ NO actualizar dependencias, frameworks ni versiones de lenguaje en ninguno de los tres pilotos
- ❌ NO corregir los fallos de `piloto-0`: son deliberados y son la razón de ser de ese piloto
- ❌ NO reactivar Dependabot ni añadir análisis de seguridad sobre `piloto-0`

### Badges y documentación

- ❌ NO usar badge "PRs Welcome"
- ❌ NO crear archivos `CONTRIBUTING.md` o `CODE_OF_CONDUCT.md`
- ❌ NO usar badge "Private Repository" en README.md (el repositorio es público)
- ✅ SÍ documentar que el proyecto es de un solo autor y no acepta contribuciones
- allwais use ./CLAUDE.md
