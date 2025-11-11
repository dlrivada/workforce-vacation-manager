# Observability Stack Configuration

**[🇪🇸 Leer en Español](#configuración-del-stack-de-observabilidad)** | **[🇬🇧 Read in English](#observability-stack-configuration)**

This directory contains the configuration files for the shared observability stack used to monitor all three pilots (piloto-0, piloto-NodeJs, piloto-Net).

## Overview

The observability stack provides comprehensive monitoring, logging, and tracing capabilities:

- **Grafana** - Visualization and dashboards
- **Prometheus** - Metrics collection and storage
- **Loki** - Log aggregation
- **Jaeger** - Distributed tracing
- **Promtail** - Log collection agent

## Directory Structure

```
observability/
├── grafana/
│   ├── dashboards/           # Pre-configured Grafana dashboards
│   │   ├── comparative-dashboard.json          # Node.js vs .NET comparison
│   │   ├── operational-health-dashboard.json   # System health metrics
│   │   ├── limits-scalability-dashboard.json   # Performance limits
│   │   └── viability-dashboard.json            # Business metrics
│   └── provisioning/
│       ├── dashboards/       # Dashboard auto-provisioning config
│       └── datasources/      # Datasource auto-provisioning config
├── prometheus/
│   └── prometheus-shared.yml # Prometheus scrape configuration
├── loki/
│   └── config.yml            # Loki aggregation configuration
└── promtail/
    └── config.yml            # Promtail log collection configuration
```

## Quick Start

### Start the Observability Stack

```bash
# From project root
docker-compose -f docker-compose.observability.yml up -d
```

### Access the Services

- **Grafana**: <http://localhost:3002> (admin/admin)
- **Prometheus**: <http://localhost:9090>
- **Jaeger**: <http://localhost:16686>
- **Loki**: <http://localhost:3100>

### Start Pilots with Observability

```bash
# Start both pilots
cd piloto-NodeJs && docker-compose up -d && cd ..
cd piloto-Net && docker-compose up -d && cd ..

# Or use the convenience script
pwsh scripts/start-benchmarks.ps1
```

## Components

### Grafana

**Purpose**: Visualization platform for metrics, logs, and traces

**Configuration Location**: `grafana/`

**Features**:

- Pre-configured datasources (Prometheus, Loki, Jaeger)
- Four production-ready dashboards
- Automatic provisioning on startup
- Persistent storage for custom dashboards

**Key Files**:

- `provisioning/datasources/ds.yaml` - Datasource definitions
- `provisioning/dashboards/dash.yaml` - Dashboard auto-discovery
- `dashboards/*.json` - Pre-built dashboard definitions

**Custom Dashboards**:
Dashboards are automatically loaded from `grafana/dashboards/`. To add a new dashboard:

1. Export dashboard JSON from Grafana UI
2. Save to `grafana/dashboards/your-dashboard.json`
3. Restart Grafana container

### Prometheus

**Purpose**: Time-series metrics collection and storage

**Configuration Location**: `prometheus/prometheus-shared.yml`

**Scrape Targets**:

- piloto-0: <http://api-legacy:3001/metrics>
- piloto-NodeJs: <http://api-nodejs:3000/metrics>
- piloto-Net: <http://api-dotnet:5000/metrics>
- MySQL exporter: <http://mysql-exporter:9104>
- PostgreSQL exporter: <http://postgres-exporter:9187>
- MongoDB exporter: <http://mongodb-exporter:9216>
- Redis exporter: <http://redis-exporter:9121>

**Scrape Interval**: 5 seconds

**Retention**: 15 days

**Network**: Joins `observability` network to access all pilots

### Loki

**Purpose**: Log aggregation system

**Configuration Location**: `loki/config.yml`

**Features**:

- Collects logs from all Docker containers
- Queryable via LogQL in Grafana
- Retention policy: 168 hours (7 days)
- Automatic log parsing and labeling

**Log Labels**:

- `job` - Service name
- `container_name` - Docker container name
- `pilot` - Pilot identifier (nodejs, dotnet, legacy)

### Jaeger

**Purpose**: Distributed tracing

**Configuration**:

- OTLP receiver: port 4317 (gRPC), 4318 (HTTP)
- Jaeger UI: port 16686
- Storage: In-memory (ephemeral)

**Tracing Enabled In**:

- ✅ piloto-NodeJs - OpenTelemetry instrumentation
- ✅ piloto-Net - OpenTelemetry instrumentation
- ❌ piloto-0 - No tracing (legacy)

### Promtail

**Purpose**: Log collection agent for Loki

**Configuration Location**: `promtail/config.yml`

**Features**:

- Collects logs from Docker socket
- Forwards to Loki
- Automatic container discovery
- Label extraction from Docker metadata

## Grafana Dashboards

### 1. Comparative Dashboard (Node.js vs .NET)

**File**: `grafana/dashboards/comparative-dashboard.json`

**Purpose**: Technology decision-making and performance comparison

**Key Panels**:

- Request rate comparison
- Response time percentiles (p50, p95, p99)
- CPU utilization per pilot
- Memory usage trends
- Multi-core CPU efficiency
- ThreadPool scaling visualization
- Latency under stress (KEY METRIC)

**When to Use**:

- Evaluating pilot performance
- Validating architecture decisions
- Running stress tests with `dotnet run --file scripts/EXTREME-load-test.cs`

### 2. Operational Health Dashboard

**File**: `grafana/dashboards/operational-health-dashboard.json`

**Purpose**: Daily system monitoring

**Key Panels**:

- Service availability
- Database connection status
- Error rates
- API traffic patterns
- Response time SLAs

**When to Use**:

- Daily operations monitoring
- Incident detection
- SLA compliance tracking

### 3. Limits and Scalability Dashboard

**File**: `grafana/dashboards/limits-scalability-dashboard.json`

**Purpose**: Performance analysis and capacity planning

**Key Panels**:

- Performance vs concurrency
- CPU and memory saturation
- Database load patterns
- Response time distribution
- Throughput limits

**When to Use**:

- Capacity planning
- Identifying bottlenecks
- Load testing analysis

### 4. System Viability Dashboard

**File**: `grafana/dashboards/viability-dashboard.json`

**Purpose**: Business and functional metrics

**Key Panels**:

- Vacation slot utilization
- Allocation success rates
- System availability (uptime)
- Functional requirements compliance

**When to Use**:

- Business reporting
- Executive summaries
- ROI analysis

## Modifying Configuration

### Add New Prometheus Target

Edit `prometheus/prometheus-shared.yml`:

```yaml
scrape_configs:
  - job_name: 'your-service'
    static_configs:
      - targets: ['your-service:port']
        labels:
          pilot: 'your-pilot'
```

Restart Prometheus:

```bash
docker-compose -f docker-compose.observability.yml restart prometheus
```

### Add New Grafana Datasource

Edit `grafana/provisioning/datasources/ds.yaml`:

```yaml
- name: YourDataSource
  type: prometheus
  url: http://your-prometheus:9090
  access: proxy
  isDefault: false
```

### Customize Dashboard

1. Access Grafana at <http://localhost:3002>
2. Open dashboard and make changes
3. Click "Dashboard settings" → "JSON Model"
4. Copy JSON
5. Save to `grafana/dashboards/your-dashboard.json`
6. Restart Grafana to auto-provision

## Networking

All observability components connect via the `observability` Docker network:

```bash
# Create network if it doesn't exist
docker network create observability
```

Each pilot's `docker-compose.yml` includes:

```yaml
networks:
  observability:
    external: true
```

This allows Prometheus to scrape metrics from all pilots.

## Troubleshooting

### Grafana Shows No Data

**Check Prometheus targets**:

```bash
curl http://localhost:9090/api/v1/targets | jq '.data.activeTargets[] | {job, health}'
```

All targets should show `health: "up"`.

**Check if APIs expose metrics**:

```bash
curl http://localhost:3000/metrics  # Node.js
curl -k https://localhost:5000/metrics  # .NET
```

### Logs Not Appearing in Loki

**Verify Promtail is running**:

```bash
docker-compose -f docker-compose.observability.yml ps promtail
```

**Check Promtail logs**:

```bash
docker-compose -f docker-compose.observability.yml logs promtail
```

**Verify Loki API**:

```bash
curl http://localhost:3100/ready
```

### Jaeger Shows No Traces

**Verify tracing is enabled** in pilot configuration:

- Node.js: Check `OTEL_EXPORTER_OTLP_ENDPOINT` environment variable
- .NET: Check `TelemetryConfiguration.cs` has Jaeger exporter

**Verify Jaeger is receiving spans**:

```bash
curl http://localhost:16686/api/services
```

### High Resource Usage

**Reduce Prometheus retention**:
Edit `prometheus/prometheus-shared.yml`:

```yaml
storage:
  tsdb:
    retention.time: 7d  # Reduced from 15d
```

**Reduce Loki retention**:
Edit `loki/config.yml`:

```yaml
limits_config:
  retention_period: 72h  # Reduced from 168h
```

## Performance Considerations

**Resource Requirements** (approximate):

- Grafana: ~200-300 MB RAM
- Prometheus: ~500-800 MB RAM (depends on retention)
- Loki: ~200-400 MB RAM
- Jaeger: ~300-500 MB RAM
- Promtail: ~50-100 MB RAM

**Total**: ~1.5-2 GB RAM for observability stack

**Disk Usage**:

- Prometheus: ~500 MB per day (3 pilots)
- Loki: ~200 MB per day (all logs)
- Grafana: ~50 MB (dashboards + settings)

## Best Practices

1. **Regular Cleanup**:

   ```bash
   # Remove old data (careful!)
   docker-compose -f docker-compose.observability.yml down -v
   docker-compose -f docker-compose.observability.yml up -d
   ```

2. **Dashboard Backups**:

   ```bash
   # Backup all dashboards
   cp -r observability/grafana/dashboards /backup/location/
   ```

3. **Monitor the Monitor**:
   - Check Prometheus `/metrics` endpoint
   - Review Grafana logs for errors
   - Verify disk space for volumes

4. **Security**:
   - Change default Grafana password (admin/admin)
   - Use read-only datasources where possible
   - Restrict network access in production

## Related Documentation

- [Observability Overview](../docs/en/observability/overview.md) - Detailed dashboard guide
- [Performance Testing Guide](../docs/en/guides/performance-testing.md) - How to use observability for benchmarks
- [Architecture Overview](../docs/en/architecture/OVERVIEW.md) - System architecture

---

# Configuración del Stack de Observabilidad

Este directorio contiene los archivos de configuración para el stack de observabilidad compartido utilizado para monitorear los tres pilotos (piloto-0, piloto-NodeJs, piloto-Net).

## Descripción General

El stack de observabilidad proporciona capacidades completas de monitoreo, registro y rastreo:

- **Grafana** - Visualización y dashboards
- **Prometheus** - Recolección y almacenamiento de métricas
- **Loki** - Agregación de logs
- **Jaeger** - Rastreo distribuido
- **Promtail** - Agente de recolección de logs

## Estructura de Directorios

```
observability/
├── grafana/
│   ├── dashboards/           # Dashboards pre-configurados de Grafana
│   │   ├── comparative-dashboard.json          # Comparación Node.js vs .NET
│   │   ├── operational-health-dashboard.json   # Métricas de salud del sistema
│   │   ├── limits-scalability-dashboard.json   # Límites de rendimiento
│   │   └── viability-dashboard.json            # Métricas de negocio
│   └── provisioning/
│       ├── dashboards/       # Config auto-provisioning dashboards
│       └── datasources/      # Config auto-provisioning datasources
├── prometheus/
│   └── prometheus-shared.yml # Configuración de scrape de Prometheus
├── loki/
│   └── config.yml            # Configuración de agregación de Loki
└── promtail/
    └── config.yml            # Configuración de recolección de logs
```

## Inicio Rápido

### Iniciar el Stack de Observabilidad

```bash
# Desde la raíz del proyecto
docker-compose -f docker-compose.observability.yml up -d
```

### Acceder a los Servicios

- **Grafana**: <http://localhost:3002> (admin/admin)
- **Prometheus**: <http://localhost:9090>
- **Jaeger**: <http://localhost:16686>
- **Loki**: <http://localhost:3100>

### Iniciar Pilotos con Observabilidad

```bash
# Iniciar ambos pilotos
cd piloto-NodeJs && docker-compose up -d && cd ..
cd piloto-Net && docker-compose up -d && cd ..

# O usar el script de conveniencia
pwsh scripts/start-benchmarks.ps1
```

## Componentes

### Grafana

**Propósito**: Plataforma de visualización para métricas, logs y trazas

**Ubicación de Configuración**: `grafana/`

**Características**:

- Datasources pre-configurados (Prometheus, Loki, Jaeger)
- Cuatro dashboards listos para producción
- Aprovisionamiento automático al iniciar
- Almacenamiento persistente para dashboards personalizados

**Archivos Clave**:

- `provisioning/datasources/ds.yaml` - Definiciones de datasources
- `provisioning/dashboards/dash.yaml` - Auto-descubrimiento de dashboards
- `dashboards/*.json` - Definiciones de dashboards pre-construidos

**Dashboards Personalizados**:
Los dashboards se cargan automáticamente desde `grafana/dashboards/`. Para añadir un nuevo dashboard:

1. Exportar JSON del dashboard desde la UI de Grafana
2. Guardar en `grafana/dashboards/tu-dashboard.json`
3. Reiniciar el contenedor de Grafana

### Prometheus

**Propósito**: Recolección y almacenamiento de métricas de series temporales

**Ubicación de Configuración**: `prometheus/prometheus-shared.yml`

**Targets de Scrape**:

- piloto-0: <http://api-legacy:3001/metrics>
- piloto-NodeJs: <http://api-nodejs:3000/metrics>
- piloto-Net: <http://api-dotnet:5000/metrics>
- MySQL exporter: <http://mysql-exporter:9104>
- PostgreSQL exporter: <http://postgres-exporter:9187>
- MongoDB exporter: <http://mongodb-exporter:9216>
- Redis exporter: <http://redis-exporter:9121>

**Intervalo de Scrape**: 5 segundos

**Retención**: 15 días

**Red**: Se une a la red `observability` para acceder a todos los pilotos

### Loki

**Propósito**: Sistema de agregación de logs

**Ubicación de Configuración**: `loki/config.yml`

**Características**:

- Recolecta logs de todos los contenedores Docker
- Consultable vía LogQL en Grafana
- Política de retención: 168 horas (7 días)
- Parsing automático y etiquetado de logs

**Etiquetas de Log**:

- `job` - Nombre del servicio
- `container_name` - Nombre del contenedor Docker
- `pilot` - Identificador de piloto (nodejs, dotnet, legacy)

### Jaeger

**Propósito**: Rastreo distribuido

**Configuración**:

- Receptor OTLP: puerto 4317 (gRPC), 4318 (HTTP)
- UI de Jaeger: puerto 16686
- Almacenamiento: En memoria (efímero)

**Rastreo Habilitado En**:

- ✅ piloto-NodeJs - Instrumentación OpenTelemetry
- ✅ piloto-Net - Instrumentación OpenTelemetry
- ❌ piloto-0 - Sin rastreo (legacy)

### Promtail

**Propósito**: Agente de recolección de logs para Loki

**Ubicación de Configuración**: `promtail/config.yml`

**Características**:

- Recolecta logs del socket de Docker
- Envía a Loki
- Descubrimiento automático de contenedores
- Extracción de etiquetas desde metadatos de Docker

## Dashboards de Grafana

### 1. Dashboard Comparativo (Node.js vs .NET)

**Archivo**: `grafana/dashboards/comparative-dashboard.json`

**Propósito**: Toma de decisiones tecnológicas y comparación de rendimiento

**Paneles Clave**:

- Comparación de tasa de solicitudes
- Percentiles de tiempo de respuesta (p50, p95, p99)
- Utilización de CPU por piloto
- Tendencias de uso de memoria
- Eficiencia de CPU multi-núcleo
- Visualización de escalado de ThreadPool
- Latencia bajo estrés (MÉTRICA CLAVE)

**Cuándo Usar**:

- Evaluar rendimiento de pilotos
- Validar decisiones arquitectónicas
- Ejecutar pruebas de estrés con `dotnet run --file scripts/EXTREME-load-test.cs`

### 2. Dashboard de Salud Operacional

**Archivo**: `grafana/dashboards/operational-health-dashboard.json`

**Propósito**: Monitoreo diario del sistema

**Paneles Clave**:

- Disponibilidad de servicios
- Estado de conexión de base de datos
- Tasas de error
- Patrones de tráfico de API
- SLAs de tiempo de respuesta

**Cuándo Usar**:

- Monitoreo de operaciones diarias
- Detección de incidentes
- Seguimiento de cumplimiento de SLA

### 3. Dashboard de Límites y Escalabilidad

**Archivo**: `grafana/dashboards/limits-scalability-dashboard.json`

**Propósito**: Análisis de rendimiento y planificación de capacidad

**Paneles Clave**:

- Rendimiento vs concurrencia
- Saturación de CPU y memoria
- Patrones de carga de base de datos
- Distribución de tiempo de respuesta
- Límites de throughput

**Cuándo Usar**:

- Planificación de capacidad
- Identificación de cuellos de botella
- Análisis de pruebas de carga

### 4. Dashboard de Viabilidad del Sistema

**Archivo**: `grafana/dashboards/viability-dashboard.json`

**Propósito**: Métricas de negocio y funcionales

**Paneles Clave**:

- Utilización de slots de vacaciones
- Tasas de éxito de asignación
- Disponibilidad del sistema (uptime)
- Cumplimiento de requisitos funcionales

**Cuándo Usar**:

- Reportes de negocio
- Resúmenes ejecutivos
- Análisis de ROI

## Documentación Relacionada

- [Visión General de Observabilidad](../docs/es/observability/overview.md) - Guía detallada de dashboards
- [Guía de Pruebas de Rendimiento](../docs/es/guides/performance-testing.md) - Cómo usar observabilidad para benchmarks
- [Visión General de Arquitectura](../docs/es/architecture/OVERVIEW.md) - Arquitectura del sistema

---

**Última actualización:** 13 de octubre de 2025
