# Guía de Pruebas de Rendimiento

Esta guía explica cómo ejecutar benchmarks de rendimiento en ambos pilotos Node.js y .NET usando la infraestructura de observabilidad compartida.

## Visión General de la Arquitectura

La configuración de benchmarks usa un **stack de observabilidad compartido** para monitorear ambos pilotos simultáneamente:

```
┌─────────────────────────────────────────────────────┐
│         Stack de Observabilidad Compartido          │
│  ┌──────────┐ ┌───────────┐ ┌──────┐ ┌──────────┐   │
│  │ Grafana  │ │Prometheus │ │ Loki │ │  Jaeger  │   │
│  └────┬─────┘ └─────┬─────┘ └──┬───┘ └────┬─────┘   │
└───────┼─────────────┼──────────┼──────────┼─────────┘
        │             │          │          │
   ┌────┴─────────────┴──────────┴──────────┴──┐
   │         red observability                 │
   └──┬─────────────────────────────────────┬──┘
      │                                     │
┌─────┴────────┐                    ┌───────┴──────┐
│ Piloto       │                    │ Piloto       │
│ Node.js      │                    │ .NET         │
│              │                    │              │
│ API:3000     │                    │ API:5000     │
│ MySQL        │                    │ PostgresSql  │
└──────────────┘                    └──────────────┘
```

## Inicio Rápido

### 1. Iniciar Todo

```powershell
# Iniciar ambos pilotos con observabilidad compartida
.\start-benchmarks.ps1
```

Esto inicia:
- ✅ Grafana (http://localhost:3001)
- ✅ Prometheus (http://localhost:9090)
- ✅ Jaeger (http://localhost:16686)
- ✅ Loki (http://localhost:3100)
- ✅ API Node.js (http://localhost:3000)
- ✅ API .NET (http://localhost:5000)

### 2. Acceder a Grafana

Abrir http://localhost:3001
- **Usuario**: admin
- **Contraseña**: admin

### 3. Ejecutar Benchmarks

#### Benchmark Node.js
```powershell
cd piloto-NodeJs
docker-compose run --rm artillery run /scripts/your-test.yml
```

#### Benchmark .NET
```powershell
cd piloto-Net
docker-compose run --rm artillery run /scripts/your-test.yml
```

### 4. Ver Resultados

Ir a los dashboards de Grafana para ver:
- Comparación de métricas en tiempo real
- Tiempos de respuesta
- Throughput (solicitudes/segundo)
- Uso de recursos (CPU, memoria)
- Tasas de error

## Uso Avanzado

### Iniciar Solo Componentes Específicos

```powershell
# Solo stack de observabilidad
.\start-benchmarks.ps1 -Target observability

# Observabilidad + Node.js
.\start-benchmarks.ps1 -Target nodejs

# Observabilidad + .NET
.\start-benchmarks.ps1 -Target dotnet
```

### Reconstruir Imágenes

```powershell
# Reconstruir todas las imágenes antes de iniciar
.\start-benchmarks.ps1 -Rebuild
```

### Detener Todos los Servicios

```powershell
.\start-benchmarks.ps1 -Down
```

## Comandos Docker Manuales

Si prefieres control manual:

### Iniciar Stack de Observabilidad
```bash
docker-compose -f docker-compose.observability.yml up -d
```

### Iniciar Piloto Node.js
```bash
cd piloto-NodeJs
docker-compose up -d
cd ..
```

### Iniciar Piloto .NET
```bash
cd piloto-Net
docker-compose up -d
cd ..
```

### Detener Todo
```bash
# Detener pilotos
cd piloto-NodeJs && docker-compose down && cd ..
cd piloto-Net && docker-compose down && cd ..

# Detener observabilidad
docker-compose -f docker-compose.observability.yml down
```

## Dashboards de Grafana

### Dashboards Disponibles

La instancia compartida de Grafana incluye dashboards para:

1. **Visión General Comparativa**
   - Métricas lado a lado para ambos pilotos
   - Tasas de solicitudes, latencia, errores
   - Utilización de recursos

2. **Específico de Node.js**
   - Métricas del event loop
   - Estadísticas del heap de V8
   - Pool de conexiones MySQL

3. **Específico de .NET**
   - Métricas del GC
   - Utilización del thread pool
   - Rendimiento de PostgreSQL

4. **Salud Operacional**
   - Indicadores de salud del sistema
   - Estado de base de datos
   - Tasas de error

### Crear Dashboards Personalizados

1. Acceder a Grafana en http://localhost:3001
2. Hacer clic en "+" → "Dashboard"
3. Agregar panel
4. Seleccionar fuente de datos: Prometheus
5. Usar etiquetas para filtrar:
   - `pilot="nodejs"` para métricas de Node.js
   - `pilot="dotnet"` para métricas de .NET

### Consultas de Ejemplo

**Comparar tasas de solicitudes:**
```promql
rate(http_requests_total{pilot="nodejs"}[5m])
rate(http_requests_total{pilot="dotnet"}[5m])
```

**Comparar tiempos de respuesta (p95):**
```promql
histogram_quantile(0.95,
  rate(http_request_duration_seconds_bucket{pilot="nodejs"}[5m])
)
histogram_quantile(0.95,
  rate(http_request_duration_seconds_bucket{pilot="dotnet"}[5m])
)
```

## Solución de Problemas

### Servicios No Se Inician

**Verificar si existe la red de observabilidad:**
```bash
docker network ls | grep observability
```

Si no existe, crearla:
```bash
docker network create observability
```

### Grafana No Muestra Datos

1. Verificar si Prometheus está recolectando targets:
   - Ir a http://localhost:9090/targets
   - Verificar que todos los targets estén "UP"

2. Verificar si las APIs están exponiendo métricas:
   - Node.js: http://localhost:3000/metrics
   - .NET: http://localhost:5000/metrics

### Conflictos de Puerto

Si los puertos ya están en uso:

**Cambiar puerto de Grafana** (editar `docker-compose.observability.yml`):
```yaml
grafana:
  ports: ["3002:3000"]  # Cambiado desde 3001
```

**Cambiar puertos de API** (editar docker-compose del piloto):
```yaml
# Node.js
api:
  ports: ["3001:3000"]  # Cambiado

# .NET
api:
  ports: ["5001:5000"]  # Cambiado
```

### Alto Uso de Recursos

Para limitar el consumo de recursos:

**Para Docker Desktop:**
- Configuración → Resources
- Ajustar límites de CPU/Memoria

**Para servicios individuales:**
Editar docker-compose con límites de deploy:
```yaml
api:
  deploy:
    resources:
      limits:
        cpus: "2.0"
        memory: 2G
```

## Mejores Prácticas de Pruebas de Rendimiento

### 1. Período de Calentamiento

Siempre incluir un calentamiento antes de medir:
```yaml
# Configuración de Artillery
config:
  phases:
    - duration: 60
      arrivalRate: 10
      name: "Calentamiento"
    - duration: 300
      arrivalRate: 50
      name: "Carga sostenida"
```

### 2. Condiciones Consistentes

- Cerrar aplicaciones innecesarias
- Usar mismo hardware para ambas pruebas
- Ejecutar pruebas en horarios similares
- Limpiar datos entre ejecuciones si es necesario

### 3. Múltiples Ejecuciones

Tomar promedio de al menos 3 ejecuciones:
```powershell
for ($i = 1; $i -le 3; $i++) {
    Write-Host "Ejecución $i de 3"
    docker-compose run --rm artillery run /scripts/benchmark.yml
    Start-Sleep -Seconds 60  # Enfriamiento entre ejecuciones
}
```

### 4. Monitorear Métricas del Sistema

Observar:
- Saturación de CPU (>80% sostenido)
- Presión de memoria (swapping)
- Cuellos de botella de I/O de disco
- Saturación de red

## Próximos Pasos

- Revisar [Visión General de Observabilidad](../observability/overview.md) para detalles de dashboards
- Consultar [Análisis de Benchmarks](../benchmarks/analysis.md) para interpretación
- Ver [Comparación de Pilotos](../architecture/pilot-comparison.md) para diferencias técnicas

---

*Última actualización: 30 de septiembre de 2025*
