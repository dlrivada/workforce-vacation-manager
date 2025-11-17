# Plan de Migración: Vacations Pilot → Gestión de Vacaciones (.NET)

**Fecha de Inicio**: 2025-11-17
**Proyecto Origen**: `D:\Proyectos\Vacaciones\vacations-pilot`
**Proyecto Destino**: `D:\Proyectos\GestionVacaciones` (nuevo)
**Estado**: 🚧 EN PROGRESO

---

## Objetivo

Extraer el piloto .NET del proyecto de evaluación de pilotos y convertirlo en un producto comercializable independiente llamado "Gestión de Vacaciones", eliminando todo lo referente a comparación de pilotos y adaptándolo como un microservicio .NET en un ecosistema empresarial.

---

## Cambios de Contexto Clave

### ❌ QUÉ ELIMINAR

- Piloto-0 (MongoDB + Node.js baseline)
- Piloto-NodeJs (TypeScript + MySQL)
- Frontend React (piloto-Net/front)
- Comparaciones entre pilotos
- Documentación de evaluación de tecnologías
- Referencias a "clean-room development" / ingeniería inversa
- ADRs específicos de Piloto-0 y Node.js
- Motivaciones sobre colaboración con IA

### ✅ QUÉ MANTENER/MIGRAR

- Piloto-Net completo (renombrado)
  - API .NET 10 y C# 14 + PostgreSQL + Redis
  - Blazor WebAssembly frontend
  - Tests (xUnit, property-based, mutation, snapshot)
  - Scripts C# de automatización
- Stack de observabilidad completo
  - Prometheus + Grafana
  - Jaeger (traces)
  - Loki (logs)
  - Exporters (PostgreSQL, Redis)
- Documentación técnica .NET
  - Arquitectura
  - Patrones (CQRS, Decorators, Functional)
  - Testing avanzado
  - Observabilidad
- ADRs relevantes a .NET y observabilidad
- CLAUDE.md (adaptado)
- Github actions (adaptado)
- archivos sobre calidad de código, linteo, IDE... (adaptado)

### 🔄 QUÉ TRANSFORMAR

- **Nombre**: "piloto-Net" → "VacationService" o "GestionVacaciones"
- **Contexto**: De "piloto de evaluación" a "microservicio de producción"
- **Documentación**: Eliminar comparaciones, enfocarse en arquitectura .NET
- **Licencia**: MIT → Licencia Propietaria con derechos de uso para cliente
- **README**: De comparación de pilotos a documentación de microservicio

---

## Estructura del Nuevo Proyecto

```
D:\Proyectos\GestionVacaciones\
├── src/
│   ├── Api/                    # API .NET (antes piloto-Net/src/Api)
│   ├── Blazor/                 # Frontend Blazor (antes piloto-Net/blazor-front)
│   └── Shared/                 # Código compartido
├── tests/
│   ├── Api.Tests/             # Tests API
│   └── Blazor.Tests/          # Tests Blazor
├── scripts/
│   ├── test-api.cs
│   ├── benchmark-simple.cs
│   └── Shared/ScriptSupport/
├── observability/
│   ├── prometheus/
│   ├── grafana/
│   ├── jaeger/
│   └── loki/
├── docs/
│   ├── en/
│   │   ├── architecture/
│   │   ├── guides/
│   │   └── adr/               # Solo ADRs relevantes
│   └── es/
│       ├── architecture/
│       ├── guides/
│       └── adr/
├── docker-compose.yml
├── docker-compose.observability.yml
├── README.md
├── CLAUDE.md
├── LICENSE
└── .migration/
    ├── MIGRATION_PLAN.md      # Este documento
    └── MIGRATION_LOG.md       # Registro de progreso
```

---

## Fases de Migración

### Fase 1: Preparación y Análisis ✅ COMPLETADA

- [x] Crear plan maestro
- [x] Analizar estructura piloto-Net
- [x] Identificar dependencias
- [x] Crear TODO list

### Fase 2: Creación de Estructura Base (SIGUIENTE)

- [ ] Crear directorio `D:\Proyectos\GestionVacaciones`
- [ ] Crear estructura de carpetas
- [ ] Copiar .gitignore, .editorconfig, etc.
- [ ] Crear README.md base

### Fase 3: Migración de Código Fuente

- [ ] Migrar src/Api/
  - [ ] Renombrar namespaces (VacationApi → GestionVacaciones.Api)
  - [ ] Actualizar referencias en .csproj
  - [ ] Revisar Program.cs, appsettings.json
- [ ] Migrar blazor-front → src/Blazor/
  - [ ] Renombrar namespaces
  - [ ] Actualizar referencias a API
- [ ] Migrar tests/
  - [ ] Actualizar referencias a proyectos renombrados
- [ ] Migrar scripts/
  - [ ] Actualizar URLs y nombres de contenedores
  - [ ] Revisar scripts de testing y benchmarking

### Fase 4: Migración de Observabilidad

- [ ] Copiar observability/ completo
- [ ] Actualizar prometheus.yml (nombres de servicios)
- [ ] Actualizar dashboards de Grafana
- [ ] Actualizar docker-compose.observability.yml

### Fase 5: Migración de Infraestructura

- [ ] Migrar docker-compose.yml
  - [ ] Renombrar servicios (dotnet-*→ vacation-*)
  - [ ] Actualizar nombres de redes
  - [ ] Actualizar nombres de volúmenes
- [ ] Migrar https/ (certificados)
- [ ] Migrar configuraciones de CI/CD (si aplica)

### Fase 6: Adaptación de Documentación

- [ ] Revisar y filtrar docs/en/architecture/
  - [ ] OVERVIEW.md (quitar comparaciones)
  - [ ] PURE_FUNCTIONAL_ARCHITECTURE.md (mantener)
  - [ ] DECORATOR_PATTERN.md (mantener)
  - [ ] CQRS_PATTERN.md (mantener)
  - [ ] ❌ STACK_EVOLUTION.md (eliminar - comparación de pilotos)
  - [ ] ❌ PILOT0_PROBLEMS.md (eliminar - específico de piloto-0)
  - [ ] ❌ PARALLELISM_VS_CONCURRENCY.md (eliminar - comparación)
- [ ] Revisar y filtrar docs/en/guides/
  - [ ] TESTING.md (adaptar a .NET solo)
  - [ ] DEPLOYMENT.md (adaptar a un solo servicio)
  - [ ] HTTP3_IMPLEMENTATION.md (mantener)
  - [ ] SECURITY_CI.md (mantener)
  - [ ] LANGUAGEEXT_ADVANCED.md (mantener)
  - [ ] DEPENDENCY_INJECTION_SCRUTOR.md (mantener)
  - [ ] ❌ performance-testing.md (eliminar comparaciones)
- [ ] Revisar docs/en/executive/
  - [ ] ❌ EXECUTIVE_SUMMARY.md (eliminar - comparación de pilotos)
  - [ ] ❌ LEADERSHIP_PLAYBOOK.md (eliminar - metodología de evaluación)
- [ ] Revisar ADRs
  - [ ] Mantener: ADR-003 (Dapper), ADR-004 (PostgreSQL locks)
  - [ ] Eliminar: ADR-001 (TypeORM), ADR-002 (MongoDB→MySQL)

### Fase 7: Adaptación de CLAUDE.md

- [ ] Eliminar secciones de pilotos múltiples
- [ ] Actualizar estructura del proyecto
- [ ] Eliminar referencias a clean-room
- [ ] Adaptar reglas de programación a un solo stack
- [ ] Actualizar comandos y referencias

### Fase 8: Nueva Licencia

- [ ] Crear LICENSE personalizado
  - Propietario: dlrivada
  - Derechos de uso para: [Nombre Cliente]
  - Código fuente: Propiedad exclusiva dlrivada
  - Uso binario: Permitido para cliente

### Fase 9: Renombrado Global

- [ ] Buscar y reemplazar "piloto-Net" → "vacation-service"
- [ ] Buscar y reemplazar "piloto .NET" → "Gestión de Vacaciones"
- [ ] Buscar y reemplazar "Pilot-.NET" → "Vacation Service"
- [ ] Actualizar nombres de contenedores Docker
- [ ] Actualizar nombres de servicios
- [ ] Actualizar namespaces C#

### Fase 10: Verificación y Pruebas

- [ ] Compilar solución completa
- [ ] Ejecutar todos los tests
- [ ] Levantar stack con docker-compose
- [ ] Verificar observabilidad funciona
- [ ] Ejecutar smoke tests
- [ ] Verificar frontend Blazor funciona

---

## Decisiones de Nombres

| Concepto | Nombre Antiguo | Nombre Nuevo |
|----------|----------------|--------------|
| Proyecto | vacations-pilot | GestionVacaciones |
| Namespace API | VacationApi | GestionVacaciones.Api |
| Namespace Blazor | blazor_front | GestionVacaciones.Blazor |
| Contenedor API | dotnet-api | vacation-api |
| Contenedor DB | dotnet-postgres | vacation-postgres |
| Contenedor Redis | dotnet-redis | vacation-redis |
| Contenedor Blazor | dotnet-blazor | vacation-blazor |
| Red Docker | dotnet-internal | vacation-internal |

---

## Checklist de Archivos Críticos

### Código

- [ ] src/Api/Program.cs
- [ ] src/Api/appsettings.json
- [ ] src/Api/Dockerfile
- [ ] src/Blazor/wwwroot/appsettings.json
- [ ] src/Blazor/Dockerfile

### Configuración

- [ ] docker-compose.yml
- [ ] docker-compose.observability.yml
- [ ] observability/prometheus/prometheus.yml
- [ ] observability/grafana/provisioning/

### Documentación

- [ ] README.md (nuevo)
- [ ] CLAUDE.md (adaptado)
- [ ] docs/en/architecture/*.md
- [ ] docs/en/guides/*.md
- [ ] docs/en/adr/*.md

### Legal

- [ ] LICENSE (nuevo)

---

## Registro de Progreso

Ver: [MIGRATION_LOG.md](./MIGRATION_LOG.md)

---

## Comandos de Verificación Post-Migración

```bash
# Compilar
cd D:\Proyectos\GestionVacaciones
dotnet build

# Tests
dotnet test

# Levantar servicios
docker-compose up -d

# Verificar health
curl -sk https://localhost:5000/health

# Verificar Prometheus
curl http://localhost:9090/api/v1/targets

# Verificar Grafana
# http://localhost:3002 (admin/admin)
```

---

## Notas Importantes

1. **NO copiar**: piloto-0/, piloto-NodeJs/, piloto-Net/front/ (React)
2. **Backup antes de migrar**: Hacer commit en proyecto original
3. **Testing continuo**: Verificar funcionamiento después de cada fase
4. **Documentación incremental**: Actualizar MIGRATION_LOG.md constantemente
5. **Nombres consistentes**: Usar tabla de renombrado arriba

---

**Última Actualización**: 2025-11-17
**Próxima Acción**: Fase 2 - Creación de estructura base
