# Project Template Generator - Part 2
# Creates bilingual documentation, observability, CI/CD

param(
    [Parameter(Mandatory=$true)]
    [string]$BasePath
)

# ============================================================================
# STEP 6: Create Bilingual Documentation Structure
# ============================================================================

Write-Host "📚 Creating bilingual documentation templates..." -ForegroundColor Yellow

# English Documentation Map
$enDocMap = @"
# Documentation Map - $ProjectName

Last Updated: $(Get-Date -Format "yyyy-MM-dd")
Language: English
Version: 1.0

This document provides a complete map of all available documentation.

---

## 📚 Documentation Structure

### Root Level

| Document | Description | Audience |
|----------|-------------|----------|
| [README.md](../../README.md) | Project overview | Everyone |
| [EXECUTIVE_SUMMARY.md](../executive/EXECUTIVE_SUMMARY.md) | High-level summary | Executives, Managers |

---

## 🏗️ Architecture Documentation

Location: ``/docs/en/architecture/``

| Document | Description | Key Topics |
|----------|-------------|------------|
| [OVERVIEW.md](../architecture/OVERVIEW.md) | Complete system architecture | [Add topics] |

---

## 🚀 Implementation Guides

Location: ``/docs/en/guides/``

| Document | Description |
|----------|-------------|
| [DEPLOYMENT.md](../guides/DEPLOYMENT.md) | Deployment procedures |
| [TESTING.md](../guides/TESTING.md) | Testing guide |

---

## 📊 Benchmarks & Results

Location: ``/docs/en/benchmarks/``

---

## 📖 Standards & Best Practices

Location: ``/docs/en/standards/``

---

## 🗂️ By User Role

### For Developers

Start here:
1. [README.md](../../README.md)
2. [architecture/OVERVIEW.md](../architecture/OVERVIEW.md)
3. [guides/DEPLOYMENT.md](../guides/DEPLOYMENT.md)

### For Architects

Start here:
1. [EXECUTIVE_SUMMARY.md](../executive/EXECUTIVE_SUMMARY.md)
2. [architecture/OVERVIEW.md](../architecture/OVERVIEW.md)

---

## 🌐 Language Versions

| English | Spanish |
|---------|---------|
| ``/docs/en/`` | ``/docs/es/`` |

For the Spanish version of this map, see: [../../es/maps/MAPA_DOCUMENTACION.md](../../es/maps/MAPA_DOCUMENTACION.md)
"@

$enDocMap | Out-File -FilePath "$BasePath\docs\en\maps\DOCUMENTATION_MAP.md" -Encoding UTF8
Write-Host "   ✅ EN: Documentation Map" -ForegroundColor Green

# Spanish Documentation Map
$esDocMap = @"
# Mapa de Documentación - $ProjectName

**Última Actualización:** $(Get-Date -Format "yyyy-MM-dd")
**Idioma:** Español
**Versión:** 1.0

Este documento proporciona un mapa completo de toda la documentación disponible.

---

## 📚 Estructura de la Documentación

### Nivel Raíz

| Documento | Descripción | Audiencia |
|----------|-------------|----------|
| [README.md](../../README.md) | Visión general del proyecto | Todos |
| [RESUMEN_EJECUTIVO.md](../executive/RESUMEN_EJECUTIVO.md) | Resumen de alto nivel | Ejecutivos, Gerentes |

---

## 🏗️ Documentación de Arquitectura

**Ubicación:** ``/docs/es/architecture/``

| Documento | Descripción | Temas Clave |
|----------|-------------|------------|
| [OVERVIEW.md](../architecture/OVERVIEW.md) | Arquitectura completa del sistema | [Añadir temas] |

---

## 🚀 Guías de Implementación

**Ubicación:** ``/docs/es/guides/``

| Documento | Descripción |
|----------|-------------|
| [DEPLOYMENT.md](../guides/DEPLOYMENT.md) | Procedimientos de despliegue |
| [TESTING.md](../guides/TESTING.md) | Guía de pruebas |

---

## 📊 Benchmarks y Resultados

**Ubicación:** ``/docs/es/benchmarks/``

---

## 📖 Estándares y Mejores Prácticas

**Ubicación:** ``/docs/es/standards/``

---

## 🗂️ Por Rol de Usuario

### Para Desarrolladores

1. [README.md](../../README.md)
2. [architecture/OVERVIEW.md](../architecture/OVERVIEW.md)
3. [guides/DEPLOYMENT.md](../guides/DEPLOYMENT.md)

### Para Arquitectos

1. [RESUMEN_EJECUTIVO.md](../executive/RESUMEN_EJECUTIVO.md)
2. [architecture/OVERVIEW.md](../architecture/OVERVIEW.md)

---

## 🌐 Versiones de Idioma

| Inglés | Español |
|--------|---------|
| ``/docs/en/`` | ``/docs/es/`` |

Para la versión en inglés de este mapa, ver: [../../en/maps/DOCUMENTATION_MAP.md](../../en/maps/DOCUMENTATION_MAP.md)
"@

$esDocMap | Out-File -FilePath "$BasePath\docs\es\maps\MAPA_DOCUMENTACION.md" -Encoding UTF8
Write-Host "   ✅ ES: Mapa de Documentación" -ForegroundColor Green

# CLAUDE.md (Project Instructions for AI)
$claudeMd = @"
# CLAUDE — Guía de colaboración para IA

Última actualización: $(Get-Date -Format "yyyy-MM-dd")
Ámbito: Documentación, programación, testing, observabilidad

## Objetivo

Establecer reglas claras para que una IA contribuya al proyecto sin romper la estructura, manteniendo coherencia y calidad.

## Principios clave

- **Separación de idiomas**: Cada archivo en un solo idioma (EN o ES)
- **Documentación bilingüe**: Mantener paridad EN/ES
- **Mapas canónicos**: Actualizar mapas de documentación tras cambios
- **Commits convencionales**: Usar Conventional Commits
- **Tests obligatorios**: No commitear código sin tests

## Estructura de documentación

- Inglés: ``docs/en/``
- Español: ``docs/es/``
- Conversaciones IA: ``docs/ai-conversations/``

## Reglas de commits

``````
<type>(<scope>): <description>

<body>

<footer>
``````

**Tipos válidos**: feat, fix, docs, style, refactor, test, chore, ci

## Conversaciones con IA

- **SIEMPRE** grabar conversaciones en ``docs/ai-conversations/``
- Usar scripts de captura automática
- Actualizar índice en ``docs/ai-conversations/README.md``

## Glosario

- **Canónico**: Ubicación oficial del documento
- **Paridad EN/ES**: Contenido equivalente en ambos idiomas
- **Provenance**: Registro de origen del código/decisión

---

**Última Actualización:** $(Get-Date -Format "yyyy-MM-dd")
"@

$claudeMd | Out-File -FilePath "$BasePath\CLAUDE.md" -Encoding UTF8
Write-Host "   ✅ CLAUDE.md" -ForegroundColor Green

Write-Host ""

# ============================================================================
# STEP 7: Create Observability Configuration
# ============================================================================

Write-Host "📊 Creating observability configuration..." -ForegroundColor Yellow

# docker-compose.observability.yml
$observabilityCompose = @"
version: '3.8'

networks:
  observability:
    name: observability
    driver: bridge

services:
  # Prometheus - Metrics Collection
  prometheus:
    image: prom/prometheus:latest
    container_name: shared-prometheus
    ports:
      - "9090:9090"
    volumes:
      - ./observability/prometheus/prometheus.yml:/etc/prometheus/prometheus.yml:ro
      - prometheus-data:/prometheus
    command:
      - '--config.file=/etc/prometheus/prometheus.yml'
      - '--storage.tsdb.path=/prometheus'
      - '--web.console.libraries=/usr/share/prometheus/console_libraries'
      - '--web.console.templates=/usr/share/prometheus/consoles'
      - '--storage.tsdb.retention.time=7d'
    networks:
      - observability
    restart: unless-stopped

  # Grafana - Visualization
  grafana:
    image: grafana/grafana:latest
    container_name: shared-grafana
    ports:
      - "3002:3000"
    environment:
      - GF_SECURITY_ADMIN_PASSWORD=admin
      - GF_USERS_ALLOW_SIGN_UP=false
    volumes:
      - ./observability/grafana/provisioning:/etc/grafana/provisioning:ro
      - ./observability/grafana/dashboards:/var/lib/grafana/dashboards:ro
      - grafana-data:/var/lib/grafana
    depends_on:
      - prometheus
    networks:
      - observability
    restart: unless-stopped

  # Loki - Log Aggregation
  loki:
    image: grafana/loki:latest
    container_name: shared-loki
    ports:
      - "3100:3100"
    volumes:
      - ./observability/loki/loki-config.yml:/etc/loki/local-config.yaml:ro
      - loki-data:/loki
    command: -config.file=/etc/loki/local-config.yaml
    networks:
      - observability
    restart: unless-stopped

  # Promtail - Log Collector
  promtail:
    image: grafana/promtail:latest
    container_name: shared-promtail
    volumes:
      - /var/log:/var/log:ro
      - /var/lib/docker/containers:/var/lib/docker/containers:ro
      - ./observability/loki/promtail-config.yml:/etc/promtail/config.yml:ro
    command: -config.file=/etc/promtail/config.yml
    networks:
      - observability
    restart: unless-stopped

  # Jaeger - Distributed Tracing
  jaeger:
    image: jaegertracing/all-in-one:latest
    container_name: shared-jaeger
    ports:
      - "5775:5775/udp"
      - "6831:6831/udp"
      - "6832:6832/udp"
      - "5778:5778"
      - "16686:16686"
      - "14268:14268"
      - "14250:14250"
      - "9411:9411"
      - "4317:4317"   # OTLP gRPC
      - "4318:4318"   # OTLP HTTP
    environment:
      - COLLECTOR_OTLP_ENABLED=true
      - COLLECTOR_ZIPKIN_HOST_PORT=:9411
    networks:
      - observability
    restart: unless-stopped

volumes:
  prometheus-data:
  grafana-data:
  loki-data:
"@

$observabilityCompose | Out-File -FilePath "$BasePath\docker-compose.observability.yml" -Encoding UTF8
Write-Host "   ✅ docker-compose.observability.yml" -ForegroundColor Green

# Prometheus config
$prometheusConfig = @"
global:
  scrape_interval: 5s
  evaluation_interval: 5s

scrape_configs:
  # Add your service endpoints here
  # Example:
  # - job_name: 'api'
  #   static_configs:
  #     - targets: ['api:8080']
"@

$prometheusConfig | Out-File -FilePath "$BasePath\observability\prometheus\prometheus.yml" -Encoding UTF8
Write-Host "   ✅ prometheus.yml" -ForegroundColor Green

# Loki config
$lokiConfig = @"
auth_enabled: false

server:
  http_listen_port: 3100

ingester:
  lifecycler:
    ring:
      kvstore:
        store: inmemory
      replication_factor: 1
  chunk_idle_period: 5m
  chunk_retain_period: 30s

schema_config:
  configs:
    - from: 2020-05-15
      store: boltdb
      object_store: filesystem
      schema: v11
      index:
        prefix: index_
        period: 24h

storage_config:
  boltdb:
    directory: /loki/index
  filesystem:
    directory: /loki/chunks

limits_config:
  enforce_metric_name: false
  reject_old_samples: true
  reject_old_samples_max_age: 168h
"@

$lokiConfig | Out-File -FilePath "$BasePath\observability\loki\loki-config.yml" -Encoding UTF8
Write-Host "   ✅ loki-config.yml" -ForegroundColor Green

# Grafana provisioning - datasources
$grafanaDatasources = @"
apiVersion: 1

datasources:
  - name: Prometheus
    type: prometheus
    access: proxy
    url: http://prometheus:9090
    isDefault: true
    editable: false

  - name: Loki
    type: loki
    access: proxy
    url: http://loki:3100
    editable: false

  - name: Jaeger
    type: jaeger
    access: proxy
    url: http://jaeger:16686
    editable: false
"@

$grafanaDatasources | Out-File -FilePath "$BasePath\observability\grafana\provisioning\datasources\datasources.yml" -Encoding UTF8
Write-Host "   ✅ Grafana datasources.yml" -ForegroundColor Green

# Grafana provisioning - dashboards
$grafanaDashboards = @"
apiVersion: 1

providers:
  - name: 'Default'
    orgId: 1
    folder: ''
    type: file
    disableDeletion: false
    updateIntervalSeconds: 10
    options:
      path: /var/lib/grafana/dashboards
"@

$grafanaDashboards | Out-File -FilePath "$BasePath\observability\grafana\provisioning\dashboards\dashboards.yml" -Encoding UTF8
Write-Host "   ✅ Grafana dashboards.yml" -ForegroundColor Green

Write-Host ""

# ============================================================================
# STEP 8: Create GitHub Actions Workflows
# ============================================================================

Write-Host "⚙️  Creating GitHub Actions workflows..." -ForegroundColor Yellow

# Dependabot configuration
$dependabot = @"
version: 2
updates:
  - package-ecosystem: "github-actions"
    directory: "/"
    schedule:
      interval: "weekly"
"@

$dependabot | Out-File -FilePath "$BasePath\.github\dependabot.yml" -Encoding UTF8
Write-Host "   ✅ dependabot.yml" -ForegroundColor Green

# markdownlint workflow
$markdownlintWorkflow = @"
name: Markdown Lint

on:
  push:
    paths:
      - '**.md'
  pull_request:
    paths:
      - '**.md'

jobs:
  markdownlint:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - name: Run markdownlint
        uses: DavidAnson/markdownlint-cli2-action@v14
        with:
          globs: '**/*.md'
"@

$markdownlintWorkflow | Out-File -FilePath "$BasePath\.github\workflows\markdownlint.yml" -Encoding UTF8
Write-Host "   ✅ markdownlint.yml" -ForegroundColor Green

Write-Host ""

# ============================================================================
# STEP 9: Initialize Git Repository
# ============================================================================

Write-Host "🔧 Initializing Git repository..." -ForegroundColor Yellow

Push-Location $BasePath

# Initialize git
git init | Out-Null
Write-Host "   ✅ Git initialized" -ForegroundColor Green

# Enable long paths
git config core.longpaths true
Write-Host "   ✅ Git long paths enabled" -ForegroundColor Green

# Initial commit
git add .
git commit -m "chore: initial project template

Generated from project template with:
- Bilingual documentation structure (EN/ES)
- AI conversation logging (Claude Code, ChatGPT, Copilot)
- Observability stack (Prometheus, Grafana, Loki, Jaeger)
- CI/CD workflows
- Quality badges configuration
- Long path support enabled

🤖 Generated with project template generator" | Out-Null

Write-Host "   ✅ Initial commit created" -ForegroundColor Green

Pop-Location

Write-Host ""

# ============================================================================
# STEP 10: Final Instructions
# ============================================================================

Write-Host "✅ Project template created successfully!" -ForegroundColor Green
Write-Host ""
Write-Host "📍 Location: $BasePath" -ForegroundColor Cyan
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host ""
Write-Host "1️⃣  Review and customize:" -ForegroundColor White
Write-Host "   - README.md (add project-specific details)"
Write-Host "   - CLAUDE.md (add project-specific rules)"
Write-Host "   - docs/en/maps/DOCUMENTATION_MAP.md"
Write-Host "   - docs/es/maps/MAPA_DOCUMENTACION.md"
Write-Host ""
Write-Host "2️⃣  Set up remote repository:" -ForegroundColor White
Write-Host "   cd $BasePath"
Write-Host "   git remote add origin <your-repo-url>"
Write-Host "   git push -u origin main"
Write-Host ""
Write-Host "3️⃣  Start capturing AI conversations:" -ForegroundColor White
Write-Host "   .\scripts\ai-capture\daily-capture-all.ps1"
Write-Host ""
Write-Host "4️⃣  Start observability stack:" -ForegroundColor White
Write-Host "   docker-compose -f docker-compose.observability.yml up -d"
Write-Host "   # Access Grafana: http://localhost:3002 (admin/admin)"
Write-Host ""
Write-Host "📖 Full documentation: $BasePath\docs\en\README.md" -ForegroundColor Cyan
Write-Host ""
Write-Host "🎉 Happy coding!" -ForegroundColor Green
