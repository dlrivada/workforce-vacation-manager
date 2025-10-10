# Casos de Uso de Operaciones Técnicas - Sistema de Asignación de Vacaciones

**Rol de Usuario:** DevOps / SRE / Operaciones Técnicas
**Objetivo Principal:** Asegurar la confiabilidad del sistema, observabilidad y respuesta rápida ante incidentes
**Sistemas:** API de Vacaciones, Bases de Datos, Stack de Observabilidad (Prometheus, Grafana, Jaeger, Loki)

---

## Resumen de Casos de Uso

```mermaid
graph TD
    A[Ops Técnico] --> B[Monitorear Ventana de Apertura]
    A --> C[Investigar Problemas de Rendimiento]
    A --> D[Manejar Incidentes]
    A --> E[Verificaciones de Salud del Sistema]

    B --> F[Observar Panel de Métricas]
    B --> G[Alertar sobre Umbrales]

    C --> H[Analizar Trazas]
    C --> I[Consultar Métricas]
    C --> J[Revisar Logs]

    D --> K[Pool de Conexiones de Base de Datos]
    D --> L[Problemas de Timeout de API]
    D --> M[Agotamiento de Recursos]

    style F fill:#9cf,stroke:#333,stroke-width:2px
    style H fill:#f96,stroke:#333,stroke-width:2px
    style K fill:#f66,stroke:#333,stroke-width:2px
```

---

## UC-TECH01: Monitorear Ventana de Apertura (Evento de Alto Tráfico)

### Descripción
El equipo de operaciones técnicas monitorea activamente el sistema durante la ventana de apertura del período de vacaciones cuando más de 1000 empleados solicitan simultáneamente.

### Escenario
**Evento:** El período de vacaciones abre a las 8:00 AM el lunes
**Carga Esperada:** Más de 1000 empleados solicitando en los primeros 5 minutos
**Criticidad:** ALTA - Evento crítico para el negocio

### Preparación Pre-Evento

```mermaid
sequenceDiagram
    participant Ops as Ops Técnico
    participant Grafana
    participant Prom as Prometheus
    participant API as API de Vacaciones
    participant DB as Base de Datos

    Note over Ops: 7:45 AM - 15 min antes de la apertura

    Ops->>Grafana: Abrir panel "Ventana de Apertura"
    Ops->>Prom: Verificar que todos los objetivos estén UP
    Prom-->>Ops: ✅ API: UP, DB: UP, Redis: UP

    Ops->>API: GET /health
    API-->>Ops: 200 OK {status: "healthy"}

    Ops->>DB: Verificar pool de conexiones
    DB-->>Ops: Activas: 5, Inactivas: 95, Total: 100 ✅

    Note over Ops: Sistema listo - en espera
```

**Lista de Verificación Pre-Vuelo:**
- ✅ Panel de Grafana cargado (vista "Ventana de Apertura")
- ✅ Todos los objetivos de Prometheus UP (API, DB, Redis)
- ✅ Verificaciones de salud pasando (API /health → 200 OK)
- ✅ Pool de conexiones de base de datos saludable
- ✅ Reglas de alerta activas (latencia P99, tasa de errores, pool de conexiones)
- ✅ Integración PagerDuty/Slack confirmada
- ✅ Equipo de respuesta a incidentes en espera
- ✅ Runbooks accesibles

---

### Durante la Ventana de Apertura (8:00-8:15 AM)

```mermaid
graph TB
    subgraph "Panel de Grafana - Tiempo Real"
        A[Tasa de Solicitudes<br/>0 → 200 req/s] --> B[Tiempo de Respuesta<br/>P50: 20ms, P99: 50ms]
        B --> C[Tasa de Éxito<br/>200: 10%, 409: 90%]
        C --> D[Conexiones DB<br/>Activas: 85/100]
        D --> E[Tasa de Errores<br/>5xx: 0%]
    end

    style A fill:#9f9,stroke:#333,stroke-width:2px
    style B fill:#9f9,stroke:#333,stroke-width:2px
    style C fill:#9f9,stroke:#333,stroke-width:2px
    style D fill:#ff9,stroke:#333,stroke-width:2px
    style E fill:#9f9,stroke:#333,stroke-width:2px
```

**Métricas Clave a Monitorear:**

#### 1. Tasa de Solicitudes
```promql
# Query: Requests per second
rate(http_requests_total[1m])
```

**Valores Esperados:**
- 8:00:00-8:00:10: 200-300 req/s (pico)
- 8:00:10-8:01:00: 100-150 req/s (sostenido)
- 8:01:00-8:05:00: 50-75 req/s (descendiendo)

**Umbral de Alerta:** > 400 req/s (se necesita planificación de capacidad)

---

#### 2. Tiempo de Respuesta (Latencia)
```promql
# Query: P99 latency in milliseconds
histogram_quantile(0.99,
  rate(http_request_duration_seconds_bucket[1m])
) * 1000
```

**Valores Esperados:**
- P50: < 50ms
- P95: < 100ms
- P99: < 200ms

**Umbrales de Alerta:**
- ⚠️ ADVERTENCIA: P99 > 200ms
- 🚨 CRÍTICO: P99 > 500ms

---

#### 3. Códigos de Estado HTTP
```promql
# Query: Success rate percentage
100 * sum(rate(http_requests_total{status="200"}[1m]))
  / sum(rate(http_requests_total[1m]))
```

**Distribución Esperada:**
- 200 OK: ~0.3% (3 cupos llenos de 1000 solicitudes)
- 409 Conflict: ~99.7% (esperado - cupos llenos)
- 400 Bad Request: ~0% (errores de validación)
- 500 Server Error: ~0% (DEBE ser cero)

**Umbrales de Alerta:**
- 🚨 CRÍTICO: Cualquier error 5xx > 0.1%
- ⚠️ ADVERTENCIA: errores 400 > 1%

---

#### 4. Pool de Conexiones de Base de Datos
```promql
# Query: Active database connections
database_connections_active

# Query: Connection pool utilization
100 * database_connections_active / database_connections_max
```

**Valores Esperados:**
- Conexiones activas: 70-90 (de 100)
- Utilización del pool: 70-90%

**Umbrales de Alerta:**
- ⚠️ ADVERTENCIA: Utilización > 90%
- 🚨 CRÍTICO: Utilización > 95% (riesgo de agotamiento)

---

#### 5. Tasa de Errores
```promql
# Query: Error rate (5xx responses)
rate(http_requests_total{status=~"5.."}[1m])
```

**Valor Esperado:** 0 errores/seg

**Umbral de Alerta:**
- 🚨 CRÍTICO: > 0.1 errores/seg (investigación inmediata)

---

### Ejemplo: Ventana de Apertura Normal

**Vista del Panel de Grafana (8:00-8:15 AM):**

```
┌─────────────────────────────────────────────────────────────┐
│ Panel Ventana de Apertura - 1 Dic 2025 8:00 AM            │
├─────────────────────────────────────────────────────────────┤
│ Tasa de Solicitudes       Tiempo de Respuesta P99          │
│ ▁▂▅█▇▅▃▂▁▁▁               ▁▁▁▂▂▃▃▂▂▁▁                      │
│ Pico: 287 req/s           Pico: 95ms                       │
│ Actual: 12 req/s          Actual: 18ms                     │
│                                                             │
│ Distribución Códigos      Conexiones Base de Datos         │
│ 200: 0.3% (3 solicitudes) ▁▂▅█████▇▅▃▂▁                    │
│ 409: 99.7% (997 solicitudes) Activas: 85/100               │
│ 5xx: 0% ✅                Utilización: 85% ✅               │
│                                                             │
│ Tasa de Errores           Resultados de Asignación         │
│ 0.00 errores/seg ✅       Éxito: 3 (0.3%)                  │
│ SLA: 100% ✅              Conflicto: 997 (99.7%)           │
└─────────────────────────────────────────────────────────────┘

ESTADO: ✅ TODOS LOS SISTEMAS NORMALES
```

**Acción de Ops Técnico:** Continuar monitoreando, no se necesita intervención

---

### Ejemplo: Rendimiento Degradado (Alerta)

**Escenario:** El tiempo de respuesta P99 excede el umbral de 200ms

**Alerta de Grafana:**
```
🔔 ALERTA: Alta Latencia Detectada
  Métrica: http_request_duration_p99
  Valor Actual: 315ms
  Umbral: 200ms
  Severidad: ADVERTENCIA
  Hora: 2025-12-01 08:02:15
```

**Pasos de Investigación:**

```mermaid
sequenceDiagram
    participant Ops as Ops Técnico
    participant Grafana
    participant Prom as Prometheus
    participant Jaeger
    participant DB as Base de Datos

    Note over Ops: Alerta: P99 > 200ms

    Ops->>Grafana: Verificar panel
    Grafana-->>Ops: P99: 315ms<br/>Conexiones DB: 98/100

    Ops->>Prom: Consultar pool de conexiones
    Prom-->>Ops: Utilización: 98% ⚠️

    Ops->>Jaeger: Encontrar trazas lentas
    Jaeger-->>Ops: Traza abc-123: 2.3s<br/>Tiempo espera de bloqueo: 2.1s

    Ops->>DB: Verificar consultas activas
    DB-->>Ops: 15 consultas esperando bloqueos

    Note over Ops: Causa raíz: Contención de bloqueos<br/>Acción: Monitorear, puede necesitar escalado
```

**Análisis:**
1. **Síntoma:** Latencia P99 aumentó a 315ms
2. **Verificación Inmediata:** Pool de conexiones de base de datos al 98%
3. **Análisis Profundo:** Trazas de Jaeger muestran tiempos de espera de bloqueo
4. **Causa Raíz:** Alta concurrencia causando contención de bloqueos
5. **Decisión:** Monitorear de cerca, aceptable durante carga pico

**Resolución:**
- La latencia retorna a normal a medida que la tasa de solicitudes disminuye
- No se necesita acción (comportamiento esperado bajo carga extrema)
- Documentar para planificación de capacidad

---

## UC-TECH02: Investigar Degradación de Rendimiento

### Descripción
Ops técnico investiga una degradación repentina de rendimiento usando herramientas de observabilidad.

### Escenario
**Alerta:** "Latencia P99 de API > 500ms por 5 minutos"
**Hora:** 10:30 AM (horario de negocios normal, no ventana de apertura)
**Severidad:** CRÍTICO

### Flujo de Investigación

```mermaid
flowchart TD
    A[Alerta Recibida] --> B{Verificar Grafana}
    B --> C[Identificar Servicio Afectado]
    C --> D{Verificar Logs en Loki}
    D --> E[Encontrar Patrón de Error]
    E --> F{Verificar Trazas Jaeger}
    F --> G[Identificar Componente Lento]
    G --> H{¿Problema de Base de Datos?}
    H -->|Sí| I[Verificar Métricas DB]
    H -->|No| J[Verificar Métricas API]
    I --> K[Diagnosticar y Corregir]
    J --> K

    style A fill:#f66,stroke:#333,stroke-width:3px
    style K fill:#9f9,stroke:#333,stroke-width:2px
```

### Paso 1: Verificar Panel de Grafana

```promql
# Query 1: Overall request rate
rate(http_requests_total[5m])

# Query 2: P99 latency by endpoint
histogram_quantile(0.99,
  sum by (endpoint, le) (
    rate(http_request_duration_seconds_bucket[5m])
  )
) * 1000

# Query 3: Error rate by status code
sum by (status) (
  rate(http_requests_total[5m])
)
```

**Hallazgos:**
```
Tasa de Solicitudes: Normal (50 req/s)
Latencia P99:
  - /requests/day: 523ms ⚠️ (usualmente 50ms)
  - /requests/week: 1200ms 🚨 (usualmente 150ms)
  - /health: 15ms ✅
Tasa de Errores:
  - 200: 45/s
  - 409: 5/s
  - 500: 0/s ✅
```

**Análisis:** Endpoint de asignación semanal severamente degradado

---

### Paso 2: Verificar Logs en Loki

```logql
# Query: Find errors in last 15 minutes
{job="vacation-api"} |= "ERROR" | json | line_format "{{.timestamp}} {{.message}}"
```

**Entradas de Log:**
```
2025-12-01 10:28:45 ERROR Database query timeout after 30s
2025-12-01 10:29:12 ERROR Database query timeout after 30s
2025-12-01 10:29:38 ERROR Database query timeout after 30s
...
```

**Análisis:** Consultas de base de datos agotando tiempo de espera

---

### Paso 3: Verificar Trazas de Jaeger

**Consulta:** Encontrar solicitudes de asignación semanal lentas

**ID de Traza:** `abc-def-ghi-jkl`

**Desglose de Traza:**
```
Duración Total: 32.1s

├─ HTTP Request Received          0ms
├─ Idempotency Check              12ms
├─ Begin Transaction              5ms
├─ SELECT slot FOR UPDATE (day 1) 8ms
├─ SELECT slot FOR UPDATE (day 2) 10ms
├─ SELECT slot FOR UPDATE (day 3) 15ms
├─ SELECT slot FOR UPDATE (day 4) 30,000ms  🚨 ¡30 segundos!
│  └─ Lock wait timeout
├─ Transaction Rollback           50ms
└─ Response Sent                  10ms
```

**Análisis:** Consulta del día 4 esperando 30 segundos por bloqueo (timeout)

---

### Paso 4: Verificar Métricas de Base de Datos

```promql
# Query: Database active queries
pg_stat_activity_count{state="active"}

# Query: Database locks
pg_locks_count
```

**Hallazgos:**
```
Consultas Activas: 125 (normal: 20-50)
Bloqueos Sostenidos: 85 (normal: 10-30)
Esperas de Bloqueo: 40 (normal: 0-5) 🚨
```

**Análisis:** Alta contención de bloqueos

---

### Paso 5: Investigación de Base de Datos

**Consulta SQL:** Encontrar consultas bloqueantes

```sql
-- Find what's blocking
SELECT
    blocked.pid AS blocked_pid,
    blocked.query AS blocked_query,
    blocking.pid AS blocking_pid,
    blocking.query AS blocking_query,
    NOW() - blocking.query_start AS blocking_duration
FROM pg_stat_activity AS blocked
JOIN pg_locks AS blocked_locks ON blocked.pid = blocked_locks.pid
JOIN pg_locks AS blocking_locks ON blocked_locks.transactionid = blocking_locks.transactionid
JOIN pg_stat_activity AS blocking ON blocking.pid = blocking_locks.pid
WHERE blocked.pid != blocking.pid
  AND NOT blocked_locks.granted
ORDER BY blocking_duration DESC;
```

**Resultado:**
```
blocked_query                | blocking_query                    | blocking_duration
-----------------------------|-----------------------------------|------------------
SELECT ... FOR UPDATE (day 4)| BEGIN; SELECT FOR UPDATE (day 4)  | 00:15:23  🚨
SELECT ... FOR UPDATE (day 4)| BEGIN; SELECT FOR UPDATE (day 4)  | 00:15:23  🚨
...
```

**Análisis:** Transacción de larga ejecución sosteniendo bloqueos

---

### Paso 6: Causa Raíz y Resolución

**Causa Raíz:**
- Servidor de aplicación se bloqueó a mitad de transacción
- La transacción nunca se confirmó ni se revirtió
- PostgreSQL sosteniendo bloqueos por más de 15 minutos
- Todas las solicitudes subsecuentes bloqueadas esperando bloqueos

**Acción Inmediata:**
```sql
-- Kill blocking transaction
SELECT pg_terminate_backend(12345);  -- blocking PID
```

**Resultado:**
- Bloqueos liberados inmediatamente
- Solicitudes en cola completan
- Latencia P99 retorna a normal (50ms)
- Alerta se aclara

**Post-Incidente:**
- Configurar statement_timeout: 30 segundos
- Configurar idle_in_transaction_session_timeout: 60 segundos
- Agregar monitoreo para transacciones de larga ejecución
- Documentar incidente en runbook

---

## UC-TECH03: Manejar Agotamiento de Pool de Conexiones de Base de Datos

### Descripción
API experimentando errores 500 intermitentes debido al agotamiento del pool de conexiones de base de datos.

### Escenario
**Síntoma:** Errores 500 aleatorios: "Cannot acquire database connection"
**Frecuencia:** 1-2% de solicitudes
**Impacto:** Errores visibles para el usuario

### Investigación

```mermaid
sequenceDiagram
    participant Ops as Ops Técnico
    participant Prom as Prometheus
    participant API as API de Vacaciones
    participant DB as Pool DB

    Ops->>Prom: Consultar métricas de conexión
    Prom-->>Ops: Activas: 100/100<br/>¡Máximo de conexiones alcanzado!

    Ops->>API: Verificar configuración del pool
    API-->>Ops: maxConnections: 100<br/>minConnections: 10

    Ops->>DB: Verificar máximo de PostgreSQL
    DB-->>Ops: max_connections: 200

    Note over Ops: Pool demasiado pequeño para la carga
```

**Consulta Prometheus:**
```promql
# Connection pool utilization over time
100 * database_connections_active / database_connections_max
```

**El Gráfico Muestra:**
```
Utilización del Pool
100% ████████████████████████████████████
 90% ██████████████████████████░░░░░░░░░░
 80% ████████░░░░░░░░░░░░░░░░░░░░░░░░░░░
     └───────────────────────────────────►
     10:00  10:15  10:30  10:45  11:00
```

**Análisis:** Pool alcanzando 100% repetidamente

---

### Opciones de Resolución

#### Opción 1: Aumentar Tamaño del Pool (Solución Rápida)

**Node.js (TypeORM):**
```typescript
// Current config
const dataSource = new DataSource({
  type: 'mysql',
  poolSize: 100,  // Current
  // ... other config
});

// Recommended config
const dataSource = new DataSource({
  type: 'mysql',
  poolSize: 150,  // Increased
  extra: {
    connectionLimit: 150
  }
});
```

**.NET (Npgsql):**
```csharp
// Current connection string
"Host=postgres;...;Maximum Pool Size=100;"

// Recommended connection string
"Host=postgres;...;Maximum Pool Size=150;Minimum Pool Size=20;"
```

**Desplegar:**
```bash
# Update environment variable
export DB_POOL_SIZE=150

# Restart API
docker-compose restart api

# Verify
curl http://localhost:3000/health
# Should see: "poolSize": 150
```

---

#### Opción 2: Agregar Connection Pooler (PgBouncer)

**docker-compose.yml:**
```yaml
services:
  pgbouncer:
    image: pgbouncer/pgbouncer:latest
    environment:
      - DATABASES_HOST=postgres
      - DATABASES_PORT=5432
      - DATABASES_USER=app
      - DATABASES_PASSWORD=app
      - DATABASES_DBNAME=vacations
      - POOL_MODE=transaction  # Important for our use case
      - MAX_CLIENT_CONN=1000
      - DEFAULT_POOL_SIZE=25
    ports:
      - "6432:6432"

  api:
    environment:
      # Change API to connect via PgBouncer
      - DATABASE_HOST=pgbouncer
      - DATABASE_PORT=6432
```

**Beneficios:**
- La API puede tener 1000 conexiones
- PgBouncer mantiene solo 25 conexiones a PostgreSQL
- Mejor utilización de recursos

---

## UC-TECH04: Diagnosticar Tiempos de Respuesta Lentos

### Descripción
Los tiempos de respuesta de la API aumentan gradualmente con el tiempo.

### Escenario
**Línea de Tiempo:**
- 8:00 AM: P99 = 50ms (normal)
- 12:00 PM: P99 = 150ms (preocupante)
- 4:00 PM: P99 = 300ms (inaceptable)

### Investigación

**Consulta Prometheus:** Tendencia de tiempo de respuesta
```promql
histogram_quantile(0.99,
  rate(http_request_duration_seconds_bucket[5m])
) * 1000
```

**Posibles Causas:**

#### 1. Fuga de Memoria
```promql
# Check Node.js/.NET memory usage
process_resident_memory_bytes

# Check if increasing over time
rate(process_resident_memory_bytes[1h])
```

**Si la memoria está aumentando:**
```bash
# Node.js: Check heap usage
docker exec nodejs-api node -e "console.log(process.memoryUsage())"

# .NET: Check memory
docker stats dotnet-api
```

**Resolución:** Reiniciar API (temporal), investigar fuga de memoria (permanente)

---

#### 2. Hinchazón de Base de Datos
```sql
-- Check table bloat
SELECT
    schemaname,
    tablename,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename)) AS size,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename) - pg_relation_size(schemaname||'.'||tablename)) AS external_size
FROM pg_tables
WHERE schemaname = 'public'
ORDER BY pg_total_relation_size(schemaname||'.'||tablename) DESC;
```

**Si está hinchado:**
```sql
-- Run VACUUM ANALYZE
VACUUM ANALYZE day_slots;
VACUUM ANALYZE audit_events;
```

---

#### 3. Índices Faltantes
```sql
-- Find slow queries
SELECT
    query,
    calls,
    mean_exec_time,
    max_exec_time
FROM pg_stat_statements
ORDER BY mean_exec_time DESC
LIMIT 10;
```

**Si las consultas son lentas:**
```sql
-- Create missing index
CREATE INDEX idx_day_slots_lookup
ON day_slots(period_id, dept_id, day, status)
WHERE status = 'AVAILABLE';
```

---

## UC-TECH05: Manejar Fallo de Limpieza de Cupos HELD

### Descripción
El trabajo en segundo plano que limpia cupos HELD expirados ha dejado de funcionar.

### Detección

**Consulta SQL:** Encontrar cupos HELD expirados
```sql
SELECT COUNT(*)
FROM day_slots
WHERE status = 'HELD'
  AND held_until < NOW();
```

**Esperado:** 0 filas
**Actual:** 150 filas 🚨

---

### Limpieza Manual

```sql
-- Check what would be cleaned
SELECT
    id,
    day,
    slot_no,
    employee_id,
    held_until,
    NOW() - held_until AS expired_for
FROM day_slots
WHERE status = 'HELD'
  AND held_until < NOW()
ORDER BY held_until
LIMIT 10;

-- Clean up expired HELD slots
UPDATE day_slots
SET
    status = 'AVAILABLE',
    employee_id = NULL,
    held_until = NULL
WHERE status = 'HELD'
  AND held_until < NOW();

-- Verify
SELECT COUNT(*) FROM day_slots WHERE status = 'HELD' AND held_until < NOW();
-- Expected: 0
```

---

### Reiniciar Trabajo en Segundo Plano

**Node.js:**
```bash
# Restart API (includes background job)
docker-compose restart nodejs-api

# Check logs
docker logs nodejs-api | grep "HELD slot cleanup"
```

**.NET:**
```bash
# Restart API
docker-compose restart dotnet-api

# Verify background service
docker logs dotnet-api | grep "Hosted Service"
```

---

## Runbooks Comunes

### Runbook 1: API No Responde

**Síntomas:** Verificación de salud falla, errores 503

**Pasos:**
1. Verificar si el contenedor está corriendo: `docker ps | grep api`
2. Si no está corriendo: `docker-compose up -d api`
3. Verificar logs: `docker logs api --tail 100`
4. Verificar conectividad de base de datos: `docker exec api nc -zv postgres 5432`
5. Si DB caída: `docker-compose up -d postgres`

---

### Runbook 2: Conexión de Base de Datos Rechazada

**Síntomas:** Logs de API muestran "Connection refused"

**Pasos:**
1. Verificar PostgreSQL corriendo: `docker ps | grep postgres`
2. Verificar logs de PostgreSQL: `docker logs postgres --tail 50`
3. Verificar salud de PostgreSQL: `docker exec postgres pg_isready`
4. Si no está saludable: `docker-compose restart postgres`
5. Esperar 30s para que la API se reconecte

---

### Runbook 3: Alto Uso de Memoria

**Síntomas:** Contenedor de API usando > 90% memoria

**Pasos:**
1. Verificar uso actual: `docker stats api --no-stream`
2. Verificar fuga de memoria: Revisar volcado de heap
3. Solución temporal: Reiniciar API: `docker-compose restart api`
4. Largo plazo: Investigar fuga de memoria, corregir código
5. Monitorear: Configurar alerta para memoria > 80%

---

## Mejores Prácticas Operacionales

### ✅ HACER:
- Monitorear eventos de ventana de apertura proactivamente
- Configurar alertas para latencia P99, tasa de errores, pool de conexiones
- Mantener runbooks actualizados y accesibles
- Documentar todos los incidentes
- Probar procedimientos de respuesta a incidentes
- Usar IDs de correlación para depuración

### ❌ NO HACER:
- Ignorar alertas de ADVERTENCIA (se convierten en CRÍTICO)
- Reiniciar servicios sin entender la causa raíz
- Modificar base de datos directamente sin pista de auditoría
- Omitir revisiones post-incidente
- Ignorar degradación gradual de rendimiento

---

**Documentación Relacionada:**
- [Resumen de Observabilidad](../../observability/overview.md)
- [Guía de Pruebas de Rendimiento](../../guides/performance-testing.md)
- [Guía de Despliegue](../../DEPLOYMENT.md)
- [Requisitos Funcionales](../../Functional%20Requirements/REQUIREMENTS.md)
