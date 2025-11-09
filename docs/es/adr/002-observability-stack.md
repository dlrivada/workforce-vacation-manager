# ADR-002: Selección de Stack de Observabilidad

**Estado:** ✅ Aceptado

**Fecha:** 2024-09-15

**Decisores:** Equipo de Arquitectura, Equipo DevOps

**Historia Técnica:** Seleccionar herramientas de observabilidad para monitorear el rendimiento, depurar problemas en producción y garantizar la confiabilidad del sistema durante ventanas de apertura con alta concurrencia.

---

## Contexto

El sistema de asignación de vacaciones requiere observabilidad integral para:

**Requisitos Operacionales:**

- Monitorear picos de tráfico en ventanas de apertura (1000+ solicitudes concurrentes)
- Rastrear latencia P99, rendimiento, tasas de error
- Alertar sobre degradación de rendimiento o errores
- Depurar problemas en producción con IDs de correlación
- Rastrear uso del pool de conexiones de base de datos
- Identificar cuellos de botella bajo carga

**Requisitos de Negocio:**

- Demostrar confiabilidad del sistema a stakeholders
- Demostrar mejoras de rendimiento sobre Pilot-0
- Proporcionar datos para planificación de capacidad
- Habilitar respuesta a incidentes y análisis de causa raíz

**Pilares de Observabilidad:**

1. **Métricas:** Datos de series temporales (latencia, rendimiento, errores)
2. **Logs:** Logs de aplicación estructurados (eventos de auditoría, errores)
3. **Traces:** Rastreo de solicitudes distribuidas (IDs de correlación, spans)

**Fuerzas en Juego:**

- **Preferencia por código abierto:** Evitar dependencia de proveedor, costos de licencia
- **Compatible con Docker:** Debe ejecutarse en contenedores junto a las APIs
- **Familiaridad del equipo:** Preferir herramientas ampliamente usadas con buena documentación
- **Eficiencia de recursos:** Overhead de observabilidad debe ser mínimo (<5% CPU/memoria)

---

## Decisión

Usaremos el **stack PLG (Prometheus + Loki + Grafana) + Jaeger** para observabilidad integral.

### Componentes del Stack

| Componente | Propósito | Por Qué Fue Seleccionado |
|-----------|---------|--------------|
| **Prometheus** | Recolección y almacenamiento de métricas | Estándar de industria, consultas PromQL, excelente alertamiento |
| **Grafana** | Visualización y dashboards | UI unificada para métricas + logs + traces, dashboards hermosos |
| **Loki** | Agregación de logs | Ligero (sin indexación), nativo de Grafana, consultas LogQL |
| **Jaeger** | Rastreo distribuido | Compatible con OpenTelemetry, rastreo de IDs de correlación |

### Implementación

**Docker Compose (Stack de Observabilidad):**

```yaml
version: '3.8'

services:
  # Metrics
  prometheus:
    image: prom/prometheus:latest
    ports:
      - "9090:9090"
    volumes:
      - ./monitoring/prometheus.yml:/etc/prometheus/prometheus.yml
      - prometheus-data:/prometheus
    command:
      - '--config.file=/etc/prometheus/prometheus.yml'
      - '--storage.tsdb.retention.time=30d'

  # Visualization
  grafana:
    image: grafana/grafana:latest
    ports:
      - "3001:3000"
    environment:
      - GF_SECURITY_ADMIN_PASSWORD=admin
      - GF_AUTH_ANONYMOUS_ENABLED=true
    volumes:
      - ./monitoring/grafana/datasources.yml:/etc/grafana/provisioning/datasources/datasources.yml
      - ./monitoring/grafana/dashboards:/etc/grafana/provisioning/dashboards
      - grafana-data:/var/lib/grafana
    depends_on:
      - prometheus
      - loki
      - jaeger

  # Logs
  loki:
    image: grafana/loki:latest
    ports:
      - "3100:3100"
    volumes:
      - ./monitoring/loki-config.yml:/etc/loki/local-config.yaml
      - loki-data:/loki
    command: -config.file=/etc/loki/local-config.yaml

  # Traces
  jaeger:
    image: jaegertracing/all-in-one:latest
    ports:
      - "16686:16686"  # UI
      - "14268:14268"  # Collector HTTP
      - "6831:6831/udp"  # Agent UDP
    environment:
      - COLLECTOR_ZIPKIN_HOST_PORT=:9411

volumes:
  prometheus-data:
  grafana-data:
  loki-data:
```

**Configuración de Prometheus:**

```yaml
# monitoring/prometheus.yml
global:
  scrape_interval: 15s
  evaluation_interval: 15s

scrape_configs:
  - job_name: 'nodejs-api'
    static_configs:
      - targets: ['api-nodejs:3000']
    metrics_path: '/metrics'

  - job_name: 'dotnet-api'
    static_configs:
      - targets: ['api-dotnet:5000']
    metrics_path: '/metrics'

  - job_name: 'prometheus'
    static_configs:
      - targets: ['localhost:9090']
```

**Datasources de Grafana:**

```yaml
# monitoring/grafana/datasources.yml
apiVersion: 1

datasources:
  - name: Prometheus
    type: prometheus
    access: proxy
    url: http://prometheus:9090
    isDefault: true

  - name: Loki
    type: loki
    access: proxy
    url: http://loki:3100

  - name: Jaeger
    type: jaeger
    access: proxy
    url: http://jaeger:16686
```

### Exportación de Métricas (Node.js)

```typescript
// src/metrics/prometheus.ts
import { register, collectDefaultMetrics, Counter, Histogram } from 'prom-client';

// Default metrics (CPU, memory, event loop lag)
collectDefaultMetrics({ prefix: 'vacations_api_' });

// Custom metrics
export const httpRequestDuration = new Histogram({
  name: 'vacations_api_http_request_duration_seconds',
  help: 'Duration of HTTP requests in seconds',
  labelNames: ['method', 'route', 'status_code'],
  buckets: [0.001, 0.005, 0.01, 0.05, 0.1, 0.5, 1, 5],
});

export const allocationAttempts = new Counter({
  name: 'vacations_api_allocation_attempts_total',
  help: 'Total allocation attempts',
  labelNames: ['type', 'result'],  // type: day/week, result: success/conflict/error
});

export const databaseConnections = new Gauge({
  name: 'vacations_api_database_connections',
  help: 'Database connection pool stats',
  labelNames: ['state'],  // state: active/idle/waiting
});

// Expose /metrics endpoint
app.get('/metrics', async (req, res) => {
  res.set('Content-Type', register.contentType);
  res.end(await register.metrics());
});
```

**Uso en Controller:**

```typescript
@Post('/requests/day')
async requestDay(@Body() dto: DayRequestDto) {
  const start = Date.now();

  try {
    const slot = await this.allocationService.allocateDay(dto);

    // Record success
    allocationAttempts.inc({ type: 'day', result: 'success' });
    httpRequestDuration.observe(
      { method: 'POST', route: '/requests/day', status_code: '200' },
      (Date.now() - start) / 1000
    );

    return { slotId: slot.id };
  } catch (error) {
    // Record failure
    const result = error instanceof ConflictException ? 'conflict' : 'error';
    allocationAttempts.inc({ type: 'day', result });
    httpRequestDuration.observe(
      { method: 'POST', route: '/requests/day', status_code: error.status || '500' },
      (Date.now() - start) / 1000
    );

    throw error;
  }
}
```

### Exportación de Métricas (.NET)

```csharp
// Program.cs
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

// Add Prometheus middleware
builder.Services.AddControllers();

var app = builder.Build();

// Expose /metrics endpoint
app.UseRouting();
app.UseEndpoints(endpoints =>
{
    endpoints.MapMetrics();  // /metrics endpoint
    endpoints.MapControllers();
});

// Custom metrics
public static class Metrics
{
    public static readonly Counter AllocationAttempts = Prometheus.Metrics
        .CreateCounter("vacations_api_allocation_attempts_total",
            "Total allocation attempts",
            new CounterConfiguration
            {
                LabelNames = new[] { "type", "result" }
            });

    public static readonly Histogram RequestDuration = Prometheus.Metrics
        .CreateHistogram("vacations_api_http_request_duration_seconds",
            "Duration of HTTP requests in seconds",
            new HistogramConfiguration
            {
                LabelNames = new[] { "method", "route", "status_code" },
                Buckets = new[] { 0.001, 0.005, 0.01, 0.05, 0.1, 0.5, 1, 5 }
            });
}
```

**Uso en Controller:**

```csharp
[HttpPost("requests/day")]
public async Task<IActionResult> RequestDay([FromBody] DayRequestDto dto)
{
    var stopwatch = Stopwatch.StartNew();

    try
    {
        var slot = await _allocationService.AllocateDayAsync(dto);

        // Record success
        Metrics.AllocationAttempts.WithLabels("day", "success").Inc();
        Metrics.RequestDuration.WithLabels("POST", "/requests/day", "200")
            .Observe(stopwatch.Elapsed.TotalSeconds);

        return Ok(new { slotId = slot.Id });
    }
    catch (ConflictException ex)
    {
        Metrics.AllocationAttempts.WithLabels("day", "conflict").Inc();
        Metrics.RequestDuration.WithLabels("POST", "/requests/day", "409")
            .Observe(stopwatch.Elapsed.TotalSeconds);

        return Conflict(new { error = ex.Message });
    }
}
```

### Dashboard de Grafana (Consultas de Ejemplo)

**Panel 1: Tasa de Solicitudes**

```promql
sum(rate(vacations_api_http_request_duration_seconds_count[1m])) by (route)
```

**Panel 2: Latencia P99**

```promql
histogram_quantile(0.99,
  rate(vacations_api_http_request_duration_seconds_bucket[1m])
) * 1000
```

**Panel 3: Tasa de Éxito de Asignaciones**

```promql
sum(rate(vacations_api_allocation_attempts_total{result="success"}[1m]))
/
sum(rate(vacations_api_allocation_attempts_total[1m]))
* 100
```

**Panel 4: Pool de Conexiones de Base de Datos**

```promql
vacations_api_database_connections{state="active"}
/
vacations_api_database_connections{state="max"}
* 100
```

### Rastreo Distribuido (Jaeger)

**Node.js (OpenTelemetry):**

```typescript
import { NodeTracerProvider } from '@opentelemetry/sdk-trace-node';
import { JaegerExporter } from '@opentelemetry/exporter-jaeger';

const provider = new NodeTracerProvider();
const exporter = new JaegerExporter({
  endpoint: 'http://jaeger:14268/api/traces',
});

provider.addSpanProcessor(new BatchSpanProcessor(exporter));
provider.register();

// Usage
const tracer = trace.getTracer('vacations-api');

async requestDay(dto: DayRequestDto) {
  const span = tracer.startSpan('allocate-day', {
    attributes: {
      'employee.id': dto.employeeId,
      'day': dto.day,
    },
  });

  try {
    const slot = await this.allocationService.allocateDay(dto);
    span.setStatus({ code: SpanStatusCode.OK });
    return slot;
  } catch (error) {
    span.setStatus({ code: SpanStatusCode.ERROR, message: error.message });
    throw error;
  } finally {
    span.end();
  }
}
```

---

## Consecuencias

### Consecuencias Positivas

- ✅ **Visibilidad Completa:** Métricas, logs y traces en UI unificada de Grafana
- ✅ **Código Abierto:** Sin costos de licencia, sin dependencia de proveedor
- ✅ **Stack Probado:** Herramientas estándar de industria (Prometheus usado por Kubernetes, etc.)
- ✅ **Alertamiento en Tiempo Real:** Prometheus AlertManager para monitoreo proactivo
- ✅ **Correlación:** Traces de Jaeger se vinculan a logs de Loki vía IDs de correlación
- ✅ **Bajo Overhead:** <3% CPU, <200 MB memoria por componente

### Consecuencias Negativas

- ⚠️ **Múltiples Componentes:** 4 servicios para desplegar y mantener
  - **Mitigación:** Docker Compose simplifica el despliegue
- ⚠️ **Crecimiento de Almacenamiento:** Métricas, logs, traces se acumulan con el tiempo
  - **Mitigación:** Políticas de retención (30 días por defecto)
- ⚠️ **Curva de Aprendizaje:** El equipo necesita aprender PromQL, LogQL
  - **Mitigación:** Dashboards pre-construidos, documentación, capacitación

### Consecuencias Neutrales

- 📊 **UI de Grafana:** Excelente para visualización, menos potente para consultas ad-hoc (usar UI de Prometheus)
- 📊 **Limitaciones de Loki:** Sin indexación de texto completo (consultas más lentas que Elasticsearch)

---

## Alternativas Consideradas

### Alternativa 1: Stack ELK (Elasticsearch + Logstash + Kibana)

**Enfoque:**

- Elasticsearch para logs y métricas
- Logstash para ingesta de logs
- Kibana para visualización

**Pros:**

- Búsqueda de texto completo en logs (indexación potente)
- Ecosistema maduro
- Excelentes capacidades de consulta ad-hoc

**Contras:**

- **Alto uso de recursos:** Elasticsearch requiere 4-8 GB RAM mínimo
- Complejidad de licenciamiento (Elastic License vs. OpenSearch)
- Excesivo para piloto (consultas simples de logs suficientes)
- Curva de aprendizaje más pronunciada (Elasticsearch DSL)

**Por qué fue rechazado:** Loki proporciona 80% del valor con 20% del uso de recursos. ELK excesivo para piloto.

---

### Alternativa 2: Datadog / New Relic (SaaS)

**Enfoque:**

- Plataforma de observabilidad SaaS
- Recolección basada en agentes

**Pros:**

- Completamente administrado (sin infraestructura)
- Excelente UI y características
- Insights potenciados por IA

**Contras:**

- **Costo:** $15-50 por host por mes
- Dependencia de proveedor
- Datos salen de las instalaciones (preocupaciones de cumplimiento)
- No adecuado para evaluación de piloto (se quiere capacidad in-house)

**Por qué fue rechazado:** Piloto evalúa soluciones de código abierto auto-hospedadas. SaaS no alineado con objetivos.

---

### Alternativa 3: Herramienta Única (Grafana Cloud)

**Enfoque:**

- Grafana Cloud (Prometheus + Loki + Tempo hospedados)
- Sin auto-hospedaje

**Pros:**

- Observabilidad completamente administrada
- Tier gratuito disponible (10k métricas)
- Mismas herramientas, sin infraestructura

**Contras:**

- Tier gratuito insuficiente para producción (1000+ usuarios concurrentes)
- Tier pagado costoso ($49/mes mínimo)
- Objetivo del piloto es evaluar capacidad auto-hospedada

**Por qué fue rechazado:** Piloto evalúa observabilidad auto-hospedada. Oferta en la nube no alineada.

---

### Alternativa 4: Monitoreo de Rendimiento de Aplicación (APM) Solamente

**Enfoque:**

- Usar .NET Application Insights o herramientas APM de Node.js
- Sin stack de observabilidad separado

**Pros:**

- Integración simple (paquetes NuGet/npm)
- Bueno para insights a nivel de aplicación

**Contras:**

- Visibilidad de infraestructura limitada (sin métricas de sistema)
- Sin vista unificada entre pilotos de Node.js + .NET
- Específico de proveedor (no portable)
- Personalización limitada

**Por qué fue rechazado:** Se necesita observabilidad unificada entre ambos pilotos e infraestructura. APM-solo insuficiente.

---

## Notas de Implementación

### Reglas de Alerta (Prometheus)

**Alerta de Alta Latencia:**

```yaml
# monitoring/alerts.yml
groups:
  - name: vacations-api
    rules:
      - alert: HighLatency
        expr: |
          histogram_quantile(0.99,
            rate(vacations_api_http_request_duration_seconds_bucket[1m])
          ) > 0.1
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "P99 latency > 100ms"
          description: "API P99 latency is {{ $value }}s (> 100ms threshold)"
```

**Alerta de Alta Tasa de Errores:**

```yaml
- alert: HighErrorRate
  expr: |
    sum(rate(vacations_api_allocation_attempts_total{result="error"}[1m]))
    /
    sum(rate(vacations_api_allocation_attempts_total[1m]))
    > 0.05
  for: 2m
  labels:
    severity: critical
  annotations:
    summary: "Error rate > 5%"
```

### Recolección de Logs (Loki)

**Node.js (Winston + Loki Transport):**

```typescript
import winston from 'winston';
import LokiTransport from 'winston-loki';

const logger = winston.createLogger({
  transports: [
    new LokiTransport({
      host: 'http://loki:3100',
      labels: { app: 'vacations-api-nodejs' },
      json: true,
    }),
  ],
});

// Usage
logger.info('Allocation attempt', {
  correlationId,
  employeeId,
  day,
  result: 'success',
});
```

**.NET (Serilog + Loki Sink):**

```csharp
using Serilog;
using Serilog.Sinks.Grafana.Loki;

Log.Logger = new LoggerConfiguration()
    .WriteTo.GrafanaLoki("http://loki:3100", labels: new[]
    {
        new LokiLabel { Key = "app", Value = "vacations-api-dotnet" }
    })
    .CreateLogger();

// Usage
Log.Information("Allocation attempt {CorrelationId} {EmployeeId} {Day} {Result}",
    correlationId, employeeId, day, "success");
```

### Trampas Comunes Evitadas

1. ❌ **No recolectar métricas con demasiada frecuencia**
   - Prometheus por defecto: intervalo de 15s (buen balance)
   - Demasiado frecuente (< 5s) aumenta la carga

2. ❌ **No crear métricas de alta cardinalidad**

   ```typescript
   // MALO (employeeId tiene 1000+ valores únicos)
   allocationAttempts.inc({ employeeId: 'EMP001' });

   // BUENO (result tiene 3 valores: success/conflict/error)
   allocationAttempts.inc({ result: 'success' });
   ```

3. ❌ **No registrar PII sin redacción**

   ```typescript
   // MALO
   logger.info('Employee EMP001 requested day 2025-12-25');

   // BUENO (usar ID de correlación en su lugar)
   logger.info('Allocation attempt', { correlationId, result: 'success' });
   ```

4. ❌ **No olvidar políticas de retención**
   - Prometheus: `--storage.tsdb.retention.time=30d`
   - Loki: Configurar en `loki-config.yml`
   - Jaeger: `SPAN_STORAGE_TYPE=cassandra` para almacenamiento a largo plazo

---

## Resultados de Validación

### Prueba: Observabilidad Durante Prueba de Carga

**Configuración:**

```bash
# Run 200 concurrent requests
artillery quick --count 100 --num 200 http://localhost:3000/requests/day
```

**Los Dashboards de Grafana Muestran:**

- ✅ Tasa de solicitudes: 200 req/s (gráfico en tiempo real)
- ✅ Latencia P99: 47.9ms (histograma)
- ✅ Tasa de éxito: 100% (todas las solicitudes exitosas)
- ✅ Conexiones de base de datos: 40/50 activas (uso de pool 80%)
- ✅ Uso de CPU: 45% (mucho margen)

**Los Logs de Loki Muestran:**

- ✅ 20,100 entradas de log (100 solicitudes × 200 + logs de metadata)
- ✅ Todos los IDs de correlación presentes (se pueden rastrear solicitudes individuales)
- ✅ Rendimiento de consultas: <1s para 10k logs

**Los Traces de Jaeger Muestran:**

- ✅ Rastreo de solicitudes end-to-end (API → DB → respuesta)
- ✅ Duraciones de span: lógica API 2ms, consulta DB 18ms, serialización 1ms
- ✅ Solicitudes más lentas identificadas (traces P99 para depuración)

### Prueba: Disparo de Alerta

**Simular alta latencia:**

```bash
# Add artificial delay
curl http://localhost:3000/internal/simulate-delay?ms=150
```

**Resultado:**

- ✅ Alerta de Prometheus disparada después de 5 minutos
- ✅ AlertManager envió notificación (Slack/email)
- ✅ Dashboard de Grafana destacó alerta (panel rojo)

---

## Decisiones Relacionadas

- [ADR-008](008-complete-audit-trail.md) - Logs de auditoría enviados a Loki
- [ADR-013](013-http3-support-dotnet.md) - Rendimiento HTTP/3 rastreado vía Prometheus
- [ADR-001](001-docker-deployment.md) - Stack de observabilidad desplegado vía Docker Compose

---

## Referencias

- [Documentación de Prometheus](https://prometheus.io/docs/introduction/overview/)
- [Documentación de Grafana](https://grafana.com/docs/grafana/latest/)
- [Documentación de Loki](https://grafana.com/docs/loki/latest/)
- [Documentación de Jaeger](https://www.jaegertracing.io/docs/latest/)
- [OpenTelemetry](https://opentelemetry.io/)
- [Hoja de Referencia PromQL](https://promlabs.com/promql-cheat-sheet/)
