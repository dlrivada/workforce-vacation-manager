# Resumen de Arquitectura del Sistema

Este documento describe la arquitectura de alto nivel de ambas implementaciones del sistema de asignación de vacaciones.

---

## Problema Core

Múltiples empleados intentando reservar el mismo slot de vacaciones simultáneamente debe resultar en solo una reserva exitosa, con otros recibiendo retroalimentación clara de que el slot no está disponible.

### Desafíos Técnicos

```mermaid
graph TB
    root[Desafíos de Concurrencia]

    root --> carrera[Condiciones de Carrera]
    carrera --> carrera1[Dos solicitudes simultáneas]
    carrera --> carrera2[Leer el mismo slot disponible]
    carrera --> carrera3[Ambos intentan reservar]

    root --> integridad[Integridad de Datos]
    integridad --> integridad1[Sin duplicados en DB]
    integridad --> integridad2[Constraints forzados]
    integridad --> integridad3[Transacciones atómicas]

    root --> idem[Idempotencia]
    idem --> idem1[Reintentos de red]
    idem --> idem2[Misma clave = mismo resultado]
    idem --> idem3[Sin procesamiento duplicado]

    root --> atom[Atomicidad de Semana]
    atom --> atom1[7 días juntos o ninguno]
    atom --> atom2[Estado temporal HELD]
    atom --> atom3[Rollback automático]

    style root fill:#f96,stroke:#333,stroke-width:3px
    style carrera fill:#ff9,stroke:#333,stroke-width:2px
    style integridad fill:#ff9,stroke:#333,stroke-width:2px
    style idem fill:#ff9,stroke:#333,stroke-width:2px
    style atom fill:#ff9,stroke:#333,stroke-width:2px
```

---

## Arquitectura de Solución

Ambas implementaciones usan patrones probados de control de concurrencia:

### Estrategia de Bloqueo de Base de Datos

```mermaid
flowchart TD
    A[Solicitud de Cliente] --> B{Verificar Idempotencia}
    B -->|Clave existente| C[Retornar Resultado en Caché]
    B -->|Nueva clave| D[Iniciar Transacción]
    D --> E[SELECT ... FOR UPDATE SKIP LOCKED]
    E -->|Slot encontrado| F[UPDATE status='ALLOCATED']
    E -->|Sin slots disponibles| G[Retornar 409 Conflict]
    F --> H[Guardar resultado idempotencia]
    H --> I[COMMIT]
    I --> J[Retornar 200 OK]
    G --> K[ROLLBACK]
    K --> L[Retornar 409]

    style E fill:#f96,stroke:#333,stroke-width:3px
    style F fill:#9f9,stroke:#333,stroke-width:2px
    style I fill:#9f9,stroke:#333,stroke-width:2px
```

**Implementación Node.js:**

```sql
-- MySQL: Bloquear fila para actualización, saltar si ya bloqueada
SELECT * FROM day_slots
WHERE period_id = ? AND dept_id = ? AND day = ?
  AND status = 'AVAILABLE'
FOR UPDATE SKIP LOCKED
LIMIT 1
```

**Implementación .NET:**

```sql
-- PostgreSQL: Mismo patrón, sintaxis diferente
SELECT id FROM day_slots
WHERE period_id = @periodId AND dept_id = @deptId AND day = @day
  AND status = 'AVAILABLE'
ORDER BY slot_no
LIMIT 1
FOR UPDATE SKIP LOCKED
```

**Por qué funciona:**

- `FOR UPDATE` bloquea la fila hasta que la transacción confirme
- `SKIP LOCKED` permite que otras solicitudes procedan con diferentes slots
- Cada solicitud ve solo slots no bloqueados
- Sin condiciones de carrera posibles

### Gestión de Transacciones

```mermaid
sequenceDiagram
    participant Client as Cliente
    participant API
    participant DB as Base de Datos

    Client->>API: POST /requests/day
    activate API
    API->>DB: BEGIN TRANSACTION
    activate DB

    API->>DB: SELECT ... FOR UPDATE SKIP LOCKED
    DB-->>API: slot_id=42, status=AVAILABLE

    API->>DB: UPDATE SET status='ALLOCATED'
    API->>DB: INSERT audit_event
    API->>DB: INSERT idempotency_keys

    API->>DB: COMMIT
    deactivate DB

    API-->>Client: 200 OK {slotId: 42}
    deactivate API

    Note over Client,DB: Toda la operación es atómica
```

**Por qué transacciones:**

- Aseguran semántica todo-o-nada (especialmente para asignaciones de semana)
- Revierten automáticamente si cualquier paso falla
- Aíslan operaciones concurrentes
- Garantizan consistencia de datos

### Patrón de Idempotencia

```mermaid
graph TB
    subgraph "Primera Solicitud"
        A[Request: Key=abc-123] --> B{Verificar clave en DB}
        B -->|No existe| C[Procesar solicitud]
        C --> D[Asignar slot_id=42]
        D --> E[Guardar: Key=abc-123, Result=42]
        E --> F[Return 200, slotId=42]
    end

    subgraph "Solicitud Duplicada"
        G[Request: Key=abc-123] --> H{Verificar clave en DB}
        H -->|Existe| I[Leer resultado en caché]
        I --> J[Return 200, slotId=42]
    end

    style C fill:#9f9,stroke:#333,stroke-width:2px
    style I fill:#ff9,stroke:#333,stroke-width:2px
```

**Cómo funciona:**

1. Verificar si la clave existe en tabla `idempotency_keys`
2. Si existe, retornar respuesta en caché inmediatamente
3. Si no existe, procesar solicitud y almacenar resultado
4. Reintentos obtienen mismo resultado sin re-procesamiento

---

## Componentes del Sistema

### Piloto Node.js

```mermaid
graph TB
    subgraph "Piloto Node.js"
        A[Cliente HTTP] --> B[Express.js :3000]
        B --> C[Correlation Middleware]
        C --> D[Allocation Controller]
        D --> E[Allocation Service]
        E --> F[TypeORM]
        F --> G[(MySQL 8.0)]

        E --> H[Audit Service]
        H --> F

        E --> I[Metrics Service]
    end

    style B fill:#9f9,stroke:#333,stroke-width:2px
    style E fill:#f96,stroke:#333,stroke-width:3px
    style G fill:#9cf,stroke:#333,stroke-width:2px
```

**Tecnologías Clave:**

- **Express.js:** Framework web minimalista y rápido
- **TypeORM:** Mapeo Objeto-Relacional para acceso a base de datos con tipos seguros
- **MySQL 8.0:** Base de datos relacional madura, ampliamente usada

**Características:**

- Arquitectura asíncrona, basada en eventos
- Pool de conexiones básico
- Logging estructurado
- Métricas Prometheus

### Piloto .NET

```mermaid
graph TB
    subgraph "Piloto .NET"
        A[Cliente HTTP/3] --> B[ASP.NET Core :5000]
        B --> C[Minimal API Endpoints]
        C --> D[VacationService]
        D --> E[Dapper]
        E --> F[(PostgreSQL 16)]

        D --> G[AuditService]
        G --> E

        D --> H[(Redis Cache)]

        B --> I[OpenTelemetry]
    end

    style B fill:#9f9,stroke:#333,stroke-width:2px
    style D fill:#f96,stroke:#333,stroke-width:3px
    style F fill:#9cf,stroke:#333,stroke-width:2px
    style H fill:#fc9,stroke:#333,stroke-width:2px
```

**Tecnologías Clave:**

- **ASP.NET Core:** Framework web de alto rendimiento, multiplataforma
- **Dapper:** Micro-ORM ligero y rápido
- **PostgreSQL 16:** Base de datos relacional avanzada, rica en características
- **Redis:** Caché en memoria para idempotencia

**Características:**

- Arquitectura multi-hilo, compilada
- Soporte HTTP/3 (QUIC)
- Pool de conexiones agresivo
- Telemetría OpenTelemetry

---

## Modelo de Datos

Ambas implementaciones usan esquema de datos idéntico.

### Tabla Core: `day_slots`

```mermaid
erDiagram
    day_slots {
        id SERIAL PK
        period_id TEXT FK
        dept_id TEXT FK
        day TEXT
        slot_no INTEGER
        status TEXT
        employee_id TEXT
        held_until TIMESTAMP
        created_at TIMESTAMP
        updated_at TIMESTAMP
    }

    idempotency_keys {
        id SERIAL PK
        key TEXT UK
        result JSON
        created_at TIMESTAMP
    }

    audit_events {
        id SERIAL PK
        correlation_id TEXT
        action TEXT
        details JSON
        created_at TIMESTAMP
    }

    day_slots ||--o{ audit_events : "triggers"
    day_slots ||--o{ idempotency_keys : "creates"
```

```sql
CREATE TABLE day_slots (
    id           SERIAL PRIMARY KEY,
    period_id    TEXT NOT NULL,      -- Identificador de período de vacaciones
    dept_id      TEXT NOT NULL,      -- Identificador de departamento
    day          TEXT NOT NULL,      -- Fecha (YYYY-MM-DD)
    slot_no      INTEGER NOT NULL,   -- Número de slot (1-3 por día)
    status       TEXT NOT NULL,      -- AVAILABLE, HELD, ALLOCATED
    employee_id  TEXT,               -- Quién reservó este slot
    held_until   TIMESTAMP,          -- Expiración para estado HELD
    created_at   TIMESTAMP NOT NULL,
    updated_at   TIMESTAMP NOT NULL,

    UNIQUE(period_id, dept_id, day, slot_no)
);
```

**Por qué este diseño:**

- `slot_no` permite múltiples empleados por día (máximo 3)
- `status` rastrea la máquina de estados de asignación
- `held_until` soporta reservas temporales durante reserva semanal
- Constraint UNIQUE previene duplicados a nivel de base de datos

### Máquina de Estados de Slot

```mermaid
stateDiagram-v2
    [*] --> AVAILABLE: Slot creado

    AVAILABLE --> HELD: Inicio de semana
    AVAILABLE --> ALLOCATED: Asignación de día

    HELD --> ALLOCATED: Confirmar semana
    HELD --> AVAILABLE: Timeout (60s)
    HELD --> AVAILABLE: Rollback manual

    ALLOCATED --> [*]: Final

    note right of HELD
        Estado temporal
        Solo para semanas
        Timeout automático
    end note

    note right of ALLOCATED
        Estado final
        No reversible
        Permanente
    end note
```

---

## Endpoints de API

Ambas implementaciones exponen APIs REST idénticas:

### POST `/requests/day`

Asignar un único día de vacaciones

**Request:**

```json
{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "day": "2025-12-25"
}
```

**Responses:**

- `200 OK`: Asignación exitosa
- `409 Conflict`: Sin slots disponibles
- `400 Bad Request`: Entrada inválida

### POST `/requests/week`

Asignar 7 días consecutivos de vacaciones

**Request:**

```json
{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "startDay": "2025-12-25"
}
```

### Flujo de Asignación de Semana (Complejo)

```mermaid
sequenceDiagram
    participant C as Cliente
    participant API
    participant DB

    C->>API: POST /requests/week (7 días)

    Note over API: Fase 1: HOLD
    loop Para cada día (1-7)
        API->>DB: SELECT ... FOR UPDATE SKIP LOCKED
        alt Slot disponible
            DB-->>API: slot encontrado
            API->>DB: UPDATE status='HELD', held_until=NOW()+60s
        else Sin slots
            API->>DB: ROLLBACK
            API-->>C: 409 Conflict
        end
    end

    Note over API: Fase 2: ALLOCATE
    loop Para cada slot HELD
        API->>DB: UPDATE status='ALLOCATED'
    end

    API->>DB: INSERT idempotency_keys
    API->>DB: COMMIT
    API-->>C: 200 OK

    Note over DB: Timeout background job<br/>HELD → AVAILABLE después de 60s
```

**Por qué la reserva de semana es compleja:**

- Debe reservar atómicamente los 7 días o ninguno
- Usa estado temporal `HELD` con timeout
- Previene bloqueos muertos con SKIP LOCKED
- Rollback automático si falla cualquier día

---

## Arquitectura de Despliegue

### Despliegue Node.js

```mermaid
graph TB
    subgraph "Docker Compose Node.js"
        A[node-api:3000] --> B[(MySQL:3306)]
        A --> C[Health Check]

        D[Artillery] -.->|Tests de carga| A
    end

    subgraph "Observabilidad Externa"
        E[Jaeger:16686] -.->|Recolecta trazas| A
        F[Prometheus:9090] -.->|Raspa métricas| A
    end

    style A fill:#9f9,stroke:#333,stroke-width:2px
    style B fill:#9cf,stroke:#333,stroke-width:2px
```

**Puertos Expuestos:**

- `3000` - API HTTP
- `3306` - MySQL (acceso directo para testing)

### Despliegue .NET

```mermaid
graph TB
    subgraph "Docker Compose .NET"
        A[dotnet-api:5000] --> B[(PostgreSQL:5432)]
        A --> C[(Redis:6379)]
        A --> D[Health Check]

        E[Artillery] -.->|Tests de carga| A
    end

    subgraph "Observabilidad Externa"
        F[Jaeger:16686] -.->|Recolecta trazas| A
        G[Prometheus:9090] -.->|Raspa métricas| A
    end

    style A fill:#9f9,stroke:#333,stroke-width:2px
    style B fill:#9cf,stroke:#333,stroke-width:2px
    style C fill:#fc9,stroke:#333,stroke-width:2px
```

**Puertos Expuestos:**

- `5000/tcp` - HTTP/2, HTTP/1.1
- `5000/udp` - HTTP/3 (QUIC)
- `5432` - PostgreSQL (acceso directo para testing)
- `6379` - Redis (acceso directo para testing)

**Ambos despliegues usan Docker para consistencia y portabilidad.**

---

## Manejo de Errores

```mermaid
flowchart TD
    A[Solicitud de Cliente] --> B{Validar Entrada}
    B -->|Inválida| C[400 Bad Request]
    B -->|Válida| D{Verificar Idempotencia}
    D -->|Clave existe| E[200 OK - Cached]
    D -->|Nueva| F{Intentar Asignar}
    F -->|Slot disponible| G[200 OK - Nuevo]
    F -->|Sin slots| H[409 Conflict - FULL]
    F -->|Error de DB| I[500 Internal Server Error]

    style C fill:#f99,stroke:#333,stroke-width:2px
    style E fill:#9f9,stroke:#333,stroke-width:2px
    style G fill:#9f9,stroke:#333,stroke-width:2px
    style H fill:#ff9,stroke:#333,stroke-width:2px
    style I fill:#f66,stroke:#333,stroke-width:2px
```

### Categorías de Error

1. **Errores de Cliente (400-series)**
   - Formatos de fecha inválidos
   - Campos requeridos faltantes
   - Identificadores mal formados

2. **Errores de Lógica de Negocio (409)**
   - Sin slots disponibles
   - Asignación en conflicto

3. **Errores de Servidor (500-series)**
   - Fallos de conexión a base de datos
   - Excepciones inesperadas

**Por qué códigos de error claros:**

- Los clientes pueden distinguir entre errores reintentables y no reintentables
- 409 = no reintentar (sin slots disponibles)
- 500 = reintentar con backoff exponencial

---

## Monitoreo & Observabilidad

```mermaid
graph LR
    subgraph "Aplicación"
        A[API] --> B[Métricas /metrics]
        A --> C[Health /health]
        A --> D[Logs Estructurados]
        A --> E[Trazas OpenTelemetry]
    end

    subgraph "Recolección"
        B --> F[Prometheus]
        E --> G[Jaeger]
        D --> H[Stdout/Logs]
    end

    subgraph "Visualización"
        F --> I[Grafana]
        G --> J[Jaeger UI]
        H --> K[Log Aggregator]
    end

    style A fill:#f96,stroke:#333,stroke-width:3px
    style F fill:#fc9,stroke:#333,stroke-width:2px
    style G fill:#9cf,stroke:#333,stroke-width:2px
```

**Instrumentación Incluida:**

- **Health Checks:** Endpoint `/health` con estado de DB
- **Métricas:** Conteos de solicitudes, latencias, tasas de error
- **Logging:** Logs estructurados con correlation IDs
- **Tracing:** Rastreo de request ID a través del sistema

---

## Estrategia de Testing

```mermaid
graph TB
    subgraph "Pirámide de Testing"
        A[Tests E2E<br/>API completa]
        B[Tests de Integración<br/>DB + Servicio]
        C[Tests de Carga<br/>Artillery]
        D[Tests Unitarios<br/>Lógica de negocio]
    end

    A --> B
    B --> C
    C --> D

    style A fill:#f99,stroke:#333,stroke-width:2px
    style B fill:#ff9,stroke:#333,stroke-width:2px
    style C fill:#9f9,stroke:#333,stroke-width:2px
    style D fill:#9cf,stroke:#333,stroke-width:2px
```

### Niveles de Test

1. **Tests Unitarios:** Validación de lógica de negocio
2. **Tests de Integración:** Testing de interacción con base de datos
3. **Tests de Carga:** Rendimiento bajo concurrencia
4. **Tests de API:** Funcionalidad end-to-end

---

## Patrones de Diseño Utilizados

### 1. Bloqueo Pesimista (Pessimistic Locking)

```mermaid
sequenceDiagram
    participant T1 as Transacción 1
    participant T2 as Transacción 2
    participant DB

    T1->>DB: BEGIN
    T1->>DB: SELECT ... FOR UPDATE (slot_1)
    activate DB
    Note over DB: Slot_1 BLOQUEADO

    T2->>DB: BEGIN
    T2->>DB: SELECT ... FOR UPDATE SKIP LOCKED
    Note over DB: Slot_1 locked, retornar slot_2
    DB-->>T2: slot_2

    T1->>DB: UPDATE slot_1
    T1->>DB: COMMIT
    deactivate DB

    T2->>DB: UPDATE slot_2
    T2->>DB: COMMIT
```

**Ventajas:**

- Previene condiciones de carrera completamente
- Garantías fuertes de consistencia
- Simple de razonar

**Desventajas:**

- Potencial contención bajo carga extrema
- Requiere soporte de base de datos

### 2. Patrón de Idempotencia

**Propósito:** Reintentos seguros de red sin duplicados

### 3. Commit en Dos Fases

**Propósito:** Atomicidad en asignaciones de semana (7 días)

### 4. Repository Pattern

**Propósito:** Abstracción de acceso a datos

---

## Resumen

```mermaid
graph TB
    root[Ambas Arquitecturas]

    root --> solucion[Solución Correcta]
    solucion --> solucion1[Bloqueo FOR UPDATE SKIP LOCKED]
    solucion --> solucion2[Transacciones atómicas]
    solucion --> solucion3[Idempotencia garantizada]

    root --> produccion[Producción Lista]
    produccion --> produccion1[Métricas completas]
    produccion --> produccion2[Health checks]
    produccion --> produccion3[Logging estructurado]

    root --> garantias[Mismas Garantías]
    garantias --> garantias1[Sin condiciones de carrera]
    garantias --> garantias2[Sin duplicados]
    garantias --> garantias3[100% tasa de éxito]

    root --> implementacion[Implementación Diferente]
    implementacion --> implementacion1[Node.js: Asíncrono + MySQL]
    implementacion --> implementacion2[.NET: Multi-hilo + PostgreSQL]
    implementacion --> implementacion3[Misma API REST]

    style root fill:#f96,stroke:#333,stroke-width:3px
    style solucion fill:#9f9,stroke:#333,stroke-width:2px
    style produccion fill:#9f9,stroke:#333,stroke-width:2px
    style garantias fill:#9f9,stroke:#333,stroke-width:2px
    style implementacion fill:#9cf,stroke:#333,stroke-width:2px
```

**Ambas arquitecturas resuelven el problema de concurrencia correctamente usando patrones estándar de la industria. Sin embargo, las pruebas de estrés revelan diferencias significativas de rendimiento bajo carga de producción realista.**

**Conclusión Clave:**

- Implementación diferente, mismas garantías de corrección
- Ambas son funcionalmente listas para producción
- **✅ Se recomienda .NET para producción** - Estabilidad de latencia superior bajo carga concurrente (5-10X mejor bajo estrés)

## Recomendación Tecnológica

**Basado en pruebas exhaustivas incluyendo análisis de observabilidad con Grafana:**

✅ **Se recomienda .NET para despliegue en producción** debido a:

1. **Manejo Superior de Concurrencia**
   - Node.js: Event loop single-threaded, limitado a ~1 núcleo CPU
   - .NET: ThreadPool escalable, utiliza múltiples cores eficientemente

2. **Estabilidad de Latencia Bajo Carga**
   - Node.js: Se degrada a 500-1000ms latencia p95 bajo estrés
   - .NET: Mantiene 100-200ms latencia p95 bajo estrés

3. **Arquitectura de Escalabilidad**
   - Node.js: El rendimiento se degrada cuando el hilo único se satura
   - .NET: ThreadPool escala con gracia con usuarios concurrentes

4. **Ajuste a Carga de Producción**
   - La gestión de vacaciones involucra múltiples usuarios concurrentes compitiendo por slots limitados
   - La arquitectura multi-hilo de .NET sobresale en este escenario
   - Mejor utilización de hardware y experiencia de usuario bajo condiciones realistas

**Ver:**

- `docs/es/benchmarks/RESULTADOS_RENDIMIENTO.md` - Comparación detallada de rendimiento
- `docs/es/observability/overview.md` - Descripciones de dashboards Grafana
- Dashboard Grafana: "Node.js vs .NET Comparative Analysis"
- Script de prueba: `dotnet run --file scripts/EXTREME-load-test.cs`
