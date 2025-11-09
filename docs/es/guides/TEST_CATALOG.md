# Catálogo de Tests - Referencia Completa de Testing

Última Actualización: 2025-11-09

Este documento proporciona un catálogo comprehensivo de todos los tests a través de los tres pilotos, incluyendo ubicaciones, tipos, comandos de ejecución y cuándo ejecutar cada suite de tests.

---

## Tabla de Contenidos

- [Resumen](#resumen)
- [Organización de Tests](#organización-de-tests)
- [Tipos de Tests por Piloto](#tipos-de-tests-por-piloto)
  - [Piloto-0 (Base)](#piloto-0-base)
  - [Piloto-NodeJs](#piloto-nodejs)
  - [Piloto-Net](#piloto-net)
- [Flujos de Ejecución de Tests](#flujos-de-ejecución-de-tests)
- [Prerequisitos y Configuración](#prerequisitos-y-configuración)
- [Referencia Rápida](#referencia-rápida)

---

## Resumen

El proyecto implementa testing comprehensivo a través de tres stacks tecnológicos:

```mermaid
graph TB
    subgraph "Cobertura de Tests Entre Pilotos"
        P0["Piloto-0<br/>14 tests<br/>Mocha + Chai"]
        PN["Piloto-NodeJs<br/>32 tests<br/>Jest + Vitest"]
        PD["Piloto-Net<br/>322 tests<br/>xUnit + bUnit + FsCheck"]
    end

    P0 --> Legacy["Documenta<br/>Patrones Legacy"]
    PN --> Modern["Stack<br/>Node.js Moderno"]
    PD --> Advanced["Stack<br/>.NET Avanzado"]

    style P0 fill:#f9d71c
    style PN fill:#68bc71
    style PD fill:#8b5cf6
```

### Estadísticas de Tests

| Piloto | Backend | Frontend | Tests de Carga | Total |
|--------|---------|----------|----------------|-------|
| **Piloto-0** | 14 (Mocha) | 0 | 1 Artillery | 14 |
| **Piloto-NodeJs** | 32 (Jest) | 30 (Vitest) | 7 Artillery | 62 |
| **Piloto-Net** | 290 (xUnit) | 24 (bUnit) + 8 (Vitest) | 1 Artillery | 322 |
| **TOTAL** | **336** | **62** | **9** | **398** |

---

## Organización de Tests

```mermaid
graph LR
    subgraph "Tipos de Tests"
        UT[Tests Unitarios]
        IT[Tests Integración]
        CT[Tests Componentes]
        PT[Tests Propiedades]
        MT[Tests Mutación]
        LT[Tests Carga]
        BT[Benchmarks]
    end

    subgraph "Frameworks"
        Mocha["Mocha/Chai"]
        Jest["Jest"]
        Vitest["Vitest"]
        xUnit["xUnit"]
        bUnit["bUnit"]
        FsCheck["FsCheck"]
        Artillery["Artillery"]
    end

    UT --> Mocha
    UT --> Jest
    UT --> xUnit

    IT --> Jest
    IT --> xUnit

    CT --> Vitest
    CT --> bUnit

    PT --> FsCheck

    LT --> Artillery
```

---

## Tipos de Tests por Piloto

### Piloto-0 (Base)

**Tecnología**: Node.js + MongoDB + Express
**Propósito**: Documentar patrones pre-modernos y problemas arquitecturales

#### Ubicaciones de Tests

```
piloto-0/
├── tests/
│   ├── unit/
│   │   ├── api.test.js          ← 14 tests (12 pasando, 2 pendientes)
│   │   └── health.test.js       ← Test de health check
│   └── artillery/
│       ├── opening-window.yml   ← Configuración test de carga
│       └── processors/
│           └── guaranteed.js    ← Procesador Artillery
```

#### Ejecución de Tests

```bash
# Navegar al piloto
cd piloto-0

# Asegurar que MongoDB está ejecutándose
docker-compose up -d mongo

# Ejecutar todos los tests
npm test

# Ejecutar tests de carga
artillery run tests/artillery/opening-window.yml

# Con Docker Artillery
docker-compose up artillery
```

#### Prerequisitos

- Contenedor MongoDB ejecutándose (`docker-compose up -d mongo`)
- Puerto 27017 disponible
- Dependencias Node.js instaladas (`npm install`)

#### Enfoque de Tests

Los tests demuestran problemas de arquitectura pre-moderna:

1. **Falta de Idempotencia** - Asignaciones duplicadas al reintentar
2. **Sin Verificación de Capacidad** - Sobrecupo posible
3. **Asignaciones de Semana No Atómicas** - Fallos parciales
4. **Sin Soporte de Transacciones** - Condiciones de carrera

#### Cuándo Ejecutar

- Después de cambios en implementación base
- Para documentar patrones problemáticos
- Antes de comparar con implementaciones modernas

---

### Piloto-NodeJs

**Tecnología**: Node.js 20 + TypeScript + MySQL + React + Vite
**Propósito**: Implementación moderna Node.js con idempotencia y transacciones

#### Ubicaciones de Tests Backend

```
piloto-NodeJs/
├── api/
│   ├── tests/
│   │   ├── allocation.service.test.ts        ← 8 tests
│   │   ├── allocation.week.service.test.ts   ← 6 tests
│   │   ├── audit.service.test.ts             ← 4 tests
│   │   ├── integration/
│   │   │   ├── allocation.test.ts            ← 10 tests
│   │   │   └── admin.test.ts                 ← 4 tests
│   │   └── unit/
│   │       └── utils.test.ts                 ← Utilidades unitarias
│   └── jest.config.js                        ← Configuración Jest
│
└── tests/artillery/
    ├── opening-window.yml                    ← Escenario día apertura
    ├── mixed-requests.yml                    ← Requests mixtos día/semana
    ├── high-load.yml                         ← Alta concurrencia
    ├── stress-controlled.yml                 ← Escalación controlada
    ├── load-test-gradual.yml                 ← Rampa gradual
    ├── stress-test-opening.yml               ← Estrés día apertura
    └── sustained-load-test.yml               ← Carga larga duración
```

#### Ubicaciones de Tests Frontend

```
piloto-NodeJs/front/
├── src/
│   ├── components/
│   │   └── *.test.tsx                        ← Tests componentes (mínimo)
│   └── utils/
│       └── *.test.ts                         ← Tests utilidades (mínimo)
└── vitest.config.ts                          ← Configuración Vitest
```

#### Ejecución de Tests Backend

```bash
# Navegar a directorio API
cd piloto-NodeJs/api

# Ejecutar todos los tests
npm test

# Ejecutar tests con cobertura
npm run test:coverage

# Modo watch para desarrollo
npm run test:watch

# Ejecutar archivo de test específico
npm test -- allocation.service.test.ts

# Ejecutar solo tests de integración
npm test -- integration/
```

#### Ejecución de Tests de Carga

```bash
# Iniciar servicios
cd piloto-NodeJs
docker-compose up -d

# Ejecutar test de carga específico
docker-compose run --rm artillery run opening-window.yml
docker-compose run --rm artillery run high-load.yml

# Generar reporte HTML
docker-compose run --rm artillery run --output results.json opening-window.yml
artillery report results.json
```

#### Prerequisitos

- **Tests Unitarios**: Sin dependencias
- **Tests de Integración**: Contenedor MySQL ejecutándose
- **Tests de Carga**: Stack completo ejecutándose (`docker-compose up -d`)

```bash
# Para tests de integración
docker-compose up -d mysql
export NODE_ENV=test
export DB_HOST=localhost
export DB_PORT=3306
```

#### Cobertura de Tests

- **Tests Unitarios**: ~48% cobertura (lógica de negocio)
- **Tests de Integración**: Todos los endpoints principales
- **Tests de Carga**: 7 escenarios diferentes

#### Cuándo Ejecutar

- **Tests Unitarios**: Antes de cada commit
- **Tests de Integración**: Antes de merge PR
- **Tests de Carga**:
  - Después de optimizaciones de rendimiento
  - Antes de releases
  - Ejecuciones programadas semanales

---

### Piloto-Net

**Tecnología**: .NET 9 + C# 13 + PostgreSQL + Redis + Blazor + React
**Propósito**: Implementación de referencia de alto rendimiento con testing avanzado

#### Ubicaciones de Tests Backend

```
piloto-Net/
├── tests/
│   ├── Tests.csproj                          ← Configuración proyecto test
│   ├── IntegrationTests.cs                   ← 8 tests integración
│   ├── AdminEndpointsTests.cs                ← 12 tests admin
│   ├── VacationServiceTests.cs               ← 9 tests servicio
│   ├── FairTests.cs                          ← 1 test fairness
│   ├── HateoasIntegrationTests.cs            ← Tests HATEOAS
│   │
│   ├── Domain/
│   │   ├── RequestValidationTests.cs         ← Lógica validación
│   │   └── AllocationLogicTests.cs           ← Lógica asignación
│   │
│   ├── Decorators/
│   │   ├── RetryDecoratorTests.cs            ← Lógica retry
│   │   ├── RateLimitingDecoratorTests.cs     ← Rate limiting
│   │   ├── ValidationDecoratorTests.cs       ← Decorator validación
│   │   └── AuditingDecoratorTests.cs         ← Logging auditoría
│   │
│   ├── Contracts/
│   │   ├── IVacationServiceContractTests.cs  ← Cumplimiento interfaz
│   │   └── DecoratorContractTests.cs         ← Cumplimiento decorator
│   │
│   ├── Snapshots/
│   │   ├── ResponseSnapshotTests.cs          ← Validación respuesta API
│   │   ├── *.verified.txt                    ← Snapshots aprobados
│   │   └── *.received.txt                    ← Snapshots nuevos (temp)
│   │
│   ├── Hypermedia/
│   │   └── VacationLinkGeneratorTests.cs     ← Generación links HATEOAS
│   │
│   └── artillery/
│       └── opening-window.yml                ← Test de carga
│
├── Benchmarks/
│   ├── Benchmarks.csproj                     ← Proyecto benchmark
│   ├── AllocationLogicBenchmarks.cs          ← Benchmarks funciones puras
│   ├── RequestValidationBenchmarks.cs        ← Benchmarks validación
│   ├── IntegrationBenchmarks.cs              ← Benchmarks DB/Cache
│   └── DecoratorOverheadBenchmarks.cs        ← Overhead decorator
│
├── blazor-front.Tests/
│   ├── blazor-front.Tests.csproj             ← Proyecto test Blazor
│   ├── HateoasHelpersTests.cs                ← 13 tests helpers
│   └── HateoasActionsComponentTests.cs       ← 11 tests componentes
│
└── front/
    ├── vitest.config.ts                      ← Configuración Vitest
    ├── src/
    │   ├── types/
    │   │   └── hateoas.test.ts               ← 18 tests utilidades HATEOAS
    │   ├── components/
    │   │   └── HateoasActions.test.tsx       ← 12 tests componentes
    │   └── test/
    │       └── setup.ts                      ← Setup Vitest
```

#### Ejecución de Tests Backend

```bash
# Navegar a raíz del proyecto
cd piloto-Net

# Ejecutar TODOS los tests
dotnet test

# Ejecutar tests con cobertura
dotnet test --collect:"XPlat Code Coverage"

# Ejecutar proyecto de test específico
dotnet test tests/Tests.csproj

# Ejecutar tests por categoría
dotnet test --filter "Category=Integration"
dotnet test --filter "Category=Property"
dotnet test --filter "Category=Contract"

# Ejecutar tests con salida detallada
dotnet test --logger "console;verbosity=detailed"

# Generar reporte de cobertura
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"tests/TestResults/*/coverage.cobertura.xml" \
                -targetdir:"tests/coverage-report" \
                -reporttypes:Html
# Ver: tests/coverage-report/index.html
```

#### Ejecución de Tests Frontend

```bash
# Tests Blazor (bUnit)
cd piloto-Net/blazor-front.Tests
dotnet test

# Tests React (Vitest)
cd piloto-Net/front
npm test

# Tests React con cobertura
npm run test:coverage

# Tests React con UI
npm run test:ui
```

#### Testing Avanzado

##### Testing Basado en Propiedades (FsCheck)

```bash
# Ejecutar todos los tests de propiedades
cd piloto-Net/tests
dotnet test --filter "Category=Property"

# Ejecutar con salida detallada
dotnet test --filter "Category=Property" --logger "console;verbosity=detailed"
```

**Qué testea**: Invariantes a través de miles de entradas aleatorias
**Ejemplos**:

- Asignaciones de semana siempre retornan 7 días consecutivos
- Validación de día acepta todas las fechas futuras
- Verificaciones de capacidad nunca permiten > 3 slots por día

##### Mutation Testing (Stryker.NET)

```bash
# Ejecución completa de mutation testing
cd piloto-Net/tests
dotnet stryker

# Ejecución rápida (modo baseline)
dotnet stryker --baseline

# Archivo específico
dotnet stryker --mutate "**/AllocationLogic.cs"

# Con análisis de cobertura
dotnet stryker --with-coverage

# Ver reporte
# Abrir: tests/StrykerOutput/{timestamp}/reports/mutation-report.html
```

**Qué testea**: Calidad de los tests mismos
**Objetivo**: 90%+ mutation score
**Duración**: 5-15 minutos

##### Snapshot Testing (Verify)

```bash
# Ejecutar tests de snapshot
cd piloto-Net/tests
dotnet test --filter "ResponseSnapshotTests"

# Aprobar todos los snapshots nuevos (PowerShell)
Get-ChildItem -Recurse -Filter "*.received.txt" | ForEach-Object {
    $verified = $_.FullName -replace "\.received\.txt$", ".verified.txt"
    Move-Item $_.FullName $verified -Force
}
```

**Qué testea**: Consistencia de estructura de respuesta API
**Propósito**: Detectar cambios breaking en contratos API

##### Benchmarks de Rendimiento (BenchmarkDotNet)

```bash
# Ejecutar todos los benchmarks
cd piloto-Net/Benchmarks
dotnet run -c Release

# Exportar a múltiples formatos
dotnet run -c Release --exporters json html markdown csv

# Ver resultados
# Abrir: Benchmarks/BenchmarkDotNet.Artifacts/results/*.html
```

**Qué testea**: Tiempo de ejecución y asignaciones de memoria
**Importante**: Siempre ejecutar en modo `Release`
**Duración**: Varía según cantidad de benchmarks

#### Ejecución de Tests de Carga

```bash
# Iniciar stack completo
cd piloto-Net
docker-compose up -d

# Esperar a que los servicios estén listos
Start-Sleep -Seconds 10

# Ejecutar test de carga
docker-compose run --rm artillery run opening-window.yml

# Generar reporte HTML
docker-compose run --rm artillery run --output results.json opening-window.yml
artillery report results.json
```

#### Prerequisitos

**Tests Unitarios** (sin dependencias):

```bash
cd piloto-Net
dotnet restore
dotnet test
```

**Tests de Integración** (requiere bases de datos):

```bash
# Iniciar bases de datos
docker-compose up -d postgres redis

# Ejecutar bootstrap para poblar datos
curl -sk -X POST https://localhost:5000/admin/bootstrap

# Ejecutar tests de integración
dotnet test --filter "Category=Integration"
```

**Mutation Testing** (requiere todos los tests unitarios pasando):

```bash
cd tests
dotnet test  # Asegurar que todos los tests pasan primero
dotnet stryker
```

**Benchmarks** (requiere build Release):

```bash
cd Benchmarks
dotnet build -c Release
dotnet run -c Release
```

#### Cobertura de Tests

- **Tests Unitarios**: 84.1% cobertura (lógica de negocio core)
- **Tests de Propiedades**: 36+ tests basados en propiedades
- **Tests de Integración**: Todos los endpoints cubiertos
- **Tests de Componentes**: Blazor (24 tests) + React (30 tests)
- **Mutation Score**: Objetivo 90%+

#### Cuándo Ejecutar

| Tipo de Test | Trigger | Frecuencia |
|--------------|---------|------------|
| **Tests Unitarios** | Antes de commit | Cada cambio |
| **Tests Integración** | Antes de PR | Antes de merge |
| **Tests Propiedades** | Con tests unitarios | Cada cambio |
| **Tests Componentes** | Cambios frontend | Según necesidad |
| **Tests Snapshot** | Cambios contrato API | Antes de release |
| **Mutation Tests** | Semanal | Calendario semanal |
| **Benchmarks** | Trabajo rendimiento | Después optimizaciones |
| **Tests Carga** | Antes de release | Semanal + pre-release |

---

## Flujos de Ejecución de Tests

### Flujo Pre-Commit

```mermaid
graph TD
    A[Cambios de Código] --> B{¿Qué Piloto?}

    B -->|Piloto-0| C0[npm test]
    B -->|NodeJs| CN[npm test en api/]
    B -->|Net| CD[dotnet test]

    C0 --> D{¿Todos Pasan?}
    CN --> D
    CD --> D

    D -->|Sí| E[Commit]
    D -->|No| F[Arreglar Tests]
    F --> A
```

### Flujo Pre-PR

```mermaid
graph TD
    A[Feature Completo] --> B[Ejecutar Tests Unitarios]
    B --> C[Ejecutar Tests Integración]
    C --> D{¿Todos Pasan?}

    D -->|No| E[Arreglar Problemas]
    E --> A

    D -->|Sí| F[Verificar Cobertura]
    F --> G{¿Cobertura OK?}

    G -->|No| H[Añadir Tests]
    H --> A

    G -->|Sí| I[Ejecutar Tests Carga]
    I --> J[Crear PR]
```

### Flujo Pre-Release

```mermaid
graph TD
    A[Candidato Release] --> B[Suite Completa Tests]

    B --> C[Tests Unitarios]
    B --> D[Tests Integración]
    B --> E[Tests Componentes]
    B --> F[Tests Carga]
    B --> G[Benchmarks]

    C --> H{¿Todos Pasan?}
    D --> H
    E --> H
    F --> H
    G --> H

    H -->|No| I[Arreglar Issues Críticos]
    I --> A

    H -->|Sí| J[Mutation Tests]
    J --> K{¿Score > 90%?}

    K -->|No| L[Mejorar Tests]
    L --> A

    K -->|Sí| M[Tests Snapshot]
    M --> N{¿Sin Cambios Breaking?}

    N -->|No| O[Documentar Cambios]
    N -->|Sí| O

    O --> P[Release]
```

---

## Prerequisitos y Configuración

### Prerequisitos Piloto-0

```bash
# Instalar dependencias
cd piloto-0
npm install

# Iniciar MongoDB
docker-compose up -d mongo

# Verificar que MongoDB está ejecutándose
docker ps | grep mongo
```

### Prerequisitos Piloto-NodeJs

```bash
# Instalar dependencias API
cd piloto-NodeJs/api
npm install

# Instalar dependencias frontend
cd ../front
npm install

# Iniciar bases de datos para tests de integración
cd ..
docker-compose up -d mysql

# Verificar que la base de datos está lista
docker logs nodejs-mysql --tail 20
```

### Prerequisitos Piloto-Net

```bash
# Restaurar dependencias .NET
cd piloto-Net
dotnet restore

# Instalar dependencias frontend
cd front
npm install

# Iniciar bases de datos para tests de integración
cd ..
docker-compose up -d postgres redis

# Bootstrap de datos de test
curl -sk -X POST https://localhost:5000/admin/bootstrap

# Verificar que los servicios están listos
docker ps | grep -E "postgres|redis"
```

### Herramientas Globales

```bash
# Instalar Artillery globalmente (para todos los pilotos)
npm install -g artillery

# Instalar ReportGenerator para reportes de cobertura (.NET)
dotnet tool install -g dotnet-reportgenerator-globaltool

# Instalar Stryker.NET para mutation testing
dotnet tool install -g dotnet-stryker

# Verificar instalaciones
artillery --version
reportgenerator --version
dotnet stryker --version
```

---

## Referencia Rápida

### Comandos Rápidos por Piloto

#### Piloto-0

```bash
cd piloto-0
npm test                                      # Tests unitarios
artillery run tests/artillery/opening-window.yml  # Test de carga
```

#### Piloto-NodeJs

```bash
cd piloto-NodeJs/api
npm test                                      # Tests unitarios
npm run test:coverage                         # Con cobertura
npm run test:watch                            # Modo watch

cd ../
docker-compose run --rm artillery run opening-window.yml  # Test de carga
```

#### Piloto-Net

```bash
cd piloto-Net

# Tests backend
dotnet test                                   # Todos los tests
dotnet test --filter "Category=Integration"   # Solo integración
dotnet test --collect:"XPlat Code Coverage"   # Con cobertura

# Tests frontend
cd blazor-front.Tests && dotnet test          # Tests Blazor
cd ../front && npm test                       # Tests React

# Testing avanzado
cd tests && dotnet stryker                    # Mutation testing
cd ../Benchmarks && dotnet run -c Release     # Benchmarks

# Tests de carga
cd ..
docker-compose run --rm artillery run opening-window.yml
```

### Ubicaciones de Resultados de Tests

| Piloto | Tipo de Test | Ubicación Resultado |
|--------|--------------|---------------------|
| **Piloto-0** | Unitarios | Solo consola |
| **Piloto-0** | Carga | Consola + Artillery JSON |
| **NodeJs** | Unitarios | Consola + Jest HTML |
| **NodeJs** | Cobertura | `api/coverage/` |
| **NodeJs** | Carga | Consola + Artillery JSON |
| **Net** | Unitarios | `tests/TestResults/*.trx` |
| **Net** | Cobertura | `tests/coverage-report/index.html` |
| **Net** | Mutación | `tests/StrykerOutput/{timestamp}/reports/` |
| **Net** | Benchmarks | `Benchmarks/BenchmarkDotNet.Artifacts/results/` |
| **Net** | Snapshots | `tests/Snapshots/*.verified.txt` |
| **Net** | Carga | Consola + Artillery JSON |

### Archivos de Test en Control de Versiones

✅ **SÍ Commitear**:

- Todos los archivos `*.test.ts`, `*.test.tsx`, `*.test.js`
- Todos los archivos `*Tests.cs`
- Archivos de configuración de tests (`jest.config.js`, `vitest.config.ts`, `Tests.csproj`)
- Archivos YAML de Artillery
- Archivos de snapshot `*.verified.txt`

❌ **NO Commitear**:

- Directorios `TestResults/`
- Directorios `coverage/`
- Directorios `StrykerOutput/`
- Directorios `BenchmarkDotNet.Artifacts/`
- Archivos de snapshot `*.received.txt`

### Objetivos de Cobertura

| Piloto | Objetivo | Actual | Alcance |
|--------|----------|--------|---------|
| Piloto-0 | N/A | N/A | Legacy (documenta problemas) |
| NodeJs | 60%+ | ~48% | Solo lógica de negocio |
| Net | 80%+ | 84.1% | Servicios y funciones puras |

### Objetivos Mutation Score

| Módulo | Objetivo | Actual |
|--------|----------|--------|
| AllocationLogic | 90%+ | TBD |
| RequestValidation | 85%+ | TBD |
| General | 80%+ | TBD |

---

## Documentación Relacionada

- [Guía Completa de Testing](./TESTING.md) - Procedimientos de testing en profundidad
- [Guía de Deployment](./DEPLOYMENT.md) - Procedimientos de despliegue
- [Visión General de Arquitectura](../architecture/OVERVIEW.md) - Arquitectura del sistema
- [ADR-027](../adr/027-fscheck-property-based-testing.md) - Decisión Property-Based Testing
- [ADR-028](../adr/028-stryker-mutation-testing.md) - Decisión Mutation Testing
- [ADR-033](../adr/033-vitest-react-frontend-testing.md) - Decisión Vitest
- [ADR-034](../adr/034-bunit-blazor-component-testing.md) - Decisión bUnit

---

Para preguntas o problemas con tests, ver:

- [Guía de Testing](./TESTING.md) para procedimientos detallados
- [CLAUDE.md](../../CLAUDE.md) para políticas de testing
- Archivos README del proyecto en cada directorio de piloto
