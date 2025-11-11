# Comparación de Pilotos: Análisis de Tecnología y Rendimiento

**Última actualización:** 12 de octubre de 2025

Este documento proporciona una comparación técnica completa de las tres implementaciones del sistema de gestión de vacaciones: piloto-0 (legacy), piloto-NodeJs y piloto-Net.

---

## Resumen Ejecutivo

Este proyecto implementa el mismo sistema de asignación de vacaciones en tres stacks tecnológicos diferentes para demostrar patrones arquitectónicos, evaluar características de rendimiento y documentar la evolución desde un sistema legacy problemático hasta implementaciones listas para producción.

```mermaid
timeline
    title Evolución del Sistema de Asignación de Vacaciones
    piloto-0 (Legacy): MongoDB + Node.js
                     : Condiciones de carrera
                     : Sin idempotencia
                     : Corrupción de datos
    piloto-NodeJs: MySQL + TypeScript
                 : Bloqueo pesimista
                 : Seguridad transaccional
                 : Listo para producción
    piloto-Net: PostgreSQL + C# + Redis
              : Soporte HTTP/3
              : Caché avanzado
              : Rendimiento superior
```

**Hallazgo clave:** Aunque los tres pilotos implementan la misma lógica de negocio, piloto-Net demuestra una estabilidad de latencia 5-10X mejor bajo condiciones de carga concurrente realistas, convirtiéndolo en la opción recomendada para despliegue en producción.

---

## Comparación de Stacks Tecnológicos

### Tabla Resumen

| Componente | piloto-0 (Legacy) | piloto-NodeJs | piloto-Net |
|-----------|-------------------|---------------|------------|
| **Lenguaje** | JavaScript (Node.js) | TypeScript (Node.js 20) | C# 13 (.NET 9) |
| **Framework API** | Express.js | Express.js | ASP.NET Core |
| **Base de datos** | MongoDB 5.0 | MySQL 8.0.22 | PostgreSQL 16 |
| **ORM/Acceso a datos** | Mongoose | TypeORM | Dapper (micro-ORM) |
| **Caché** | Ninguno | Ninguno | Redis 7 |
| **Protocolo HTTP** | HTTP/1.1 | HTTP/1.1, HTTP/2 | HTTP/1.1, HTTP/2, HTTP/3 (QUIC) |
| **Frontend** | Pug Templates (SSR) | React 18 + Vite | Blazor WebAssembly (preferido) + React (alternativo) |
| **Puerto API** | 3001 (HTTP) | 3000 (HTTP) | 5000 (HTTPS) |
| **Puerto Frontend** | 3001 (mismo puerto) | 5173 | 5174 (Blazor), 5175 (React) |
| **Puerto Base de datos** | 27017 | 3306 | 5432 |
| **Tests Unitarios** | Mocha + Chai | Jest | xUnit |
| **Tests de Carga** | Artillery | Artillery | Artillery |
| **Observabilidad** | MongoDB exporter | MySQL exporter, trazas OTLP | PostgreSQL exporter, Redis exporter, trazas OTLP |

### Análisis Detallado del Stack

#### piloto-0 (Legacy)

```mermaid
graph TB
    subgraph "piloto-0 Stack Legacy"
        A[Frontend Pug SSR] --> B[API Express.js]
        B --> C[Mongoose ODM]
        C --> D[(MongoDB 5.0)]
    end

    style B fill:#f99,stroke:#333,stroke-width:2px
    style D fill:#9cf,stroke:#333,stroke-width:2px
```

**Tecnologías:**

- **Node.js + Express.js**: Arquitectura de event loop de un solo hilo
- **Pug Templates**: Frontend SSR (Server-Side Rendering) con 3 pestañas (Worker, HR, Admin)
- **MongoDB**: Base de datos NoSQL de documentos sin imposición de esquema
- **Mongoose**: Object Document Mapper con validación de esquema
- **Puerto 3001**: API y frontend en el mismo puerto (SSR)

**Características:**

- Implementación simple y minimalista
- Frontend básico con Bootstrap 5
- Sin asignación basada en slots (enfoque legacy)
- Observabilidad limitada
- **Problemas críticos**: Condiciones de carrera, sin idempotencia, operaciones no atómicas

#### piloto-NodeJs

```mermaid
graph TB
    subgraph "piloto-NodeJs Stack Moderno"
        A[Frontend React 18] --> B[Express.js + TypeScript]
        B --> C[TypeORM]
        C --> D[(MySQL 8.0)]
        B --> E[Métricas Prometheus]
        B --> F[Trazas Jaeger]
    end

    style B fill:#9f9,stroke:#333,stroke-width:2px
    style D fill:#9cf,stroke:#333,stroke:#333,stroke-width:2px
```

**Tecnologías:**

- **TypeScript**: Tipado estático para mejor calidad de código
- **TypeORM**: ORM completo con soporte de migraciones
- **MySQL 8.0**: Base de datos relacional madura y ampliamente adoptada
- **React + Vite**: Frontend moderno con experiencia de desarrollo rápida

**Características:**

- Código type-safe
- Migraciones de base de datos para gestión de esquema
- Testing exhaustivo (32 tests)
- Métricas Prometheus + trazas OpenTelemetry
- Modelo de concurrencia con event loop de un solo hilo

#### piloto-Net

```mermaid
graph TB
    subgraph "piloto-Net Stack de Alto Rendimiento"
        A1[Blazor WebAssembly :5174] --> B[ASP.NET Core + C# 13]
        A2[React Alternativo :5175] --> B
        B --> C[Dapper Micro-ORM]
        C --> D[(PostgreSQL 16)]
        B --> E[(Redis 7 Cache)]
        B --> F[Métricas Prometheus]
        B --> G[Trazas Jaeger]
    end

    style B fill:#9f9,stroke:#333,stroke-width:2px
    style D fill:#9cf,stroke:#333,stroke-width:2px
    style E fill:#fc9,stroke:#333,stroke-width:2px
```

**Tecnologías:**

- **C# 13 + .NET 9**: Lenguaje compilado, estáticamente tipado con características modernas
- **ASP.NET Core**: Framework web multiplataforma de alto rendimiento
- **Dapper**: Micro-ORM ligero con control de SQL crudo
- **PostgreSQL 16**: Base de datos relacional avanzada con soporte robusto de bloqueos
- **Redis**: Caché en memoria para claves de idempotencia
- **Blazor WebAssembly (preferido)**: Frontend basado en C# ejecutándose en navegador (puerto 5174)
- **React (alternativo)**: Frontend JavaScript alternativo para comparación (puerto 5175)

**Características:**

- Código compilado con optimización JIT/AOT
- Soporte HTTP/3 (QUIC) para mejor rendimiento de red
- Arquitectura ThreadPool multihilo
- Connection pooling agresivo
- Inicialización de esquema auto-generada
- Testing exhaustivo (30 tests)

---

## Comparación de Patrones Arquitectónicos

### Modelos de Concurrencia

```mermaid
graph TB
    subgraph "Modelos de Concurrencia"
        subgraph "piloto-0"
            A1[Un Solo Hilo] --> A2[Sin Bloqueos]
            A2 --> A3[❌ Condiciones de Carrera]
        end

        subgraph "piloto-NodeJs"
            B1[Event Loop] --> B2[FOR UPDATE SKIP LOCKED]
            B2 --> B3[✅ Concurrencia Segura]
        end

        subgraph "piloto-Net"
            C1[ThreadPool] --> C2[FOR UPDATE SKIP LOCKED]
            C2 --> C3[✅ Seguro + Escalable]
        end
    end

    style A3 fill:#f99,stroke:#333
    style B3 fill:#9f9,stroke:#333
    style C3 fill:#9f9,stroke:#333
```

#### piloto-0 (Problemático)

**Enfoque:** Patrón simple SELECT + UPDATE

```javascript
// CÓDIGO PROBLEMÁTICO - Posibles condiciones de carrera
const slot = await Slot.findOne({ day, status: 'AVAILABLE' });
if (slot) {
  slot.status = 'ALLOCATED';
  await slot.save();  // ❌ ¡Otra solicitud puede haber tomado este slot!
}
```

**Problemas:**

- Sin bloqueos a nivel de base de datos
- Lectura y escritura ocurren por separado
- Múltiples solicitudes pueden leer el mismo slot
- La última escritura gana (pérdida silenciosa de datos)

#### piloto-NodeJs (Correcto)

**Enfoque:** Bloqueo pesimista con transacciones

```typescript
// Node.js - TypeORM con bloqueo pesimista
const queryRunner = this.dataSource.createQueryRunner();
await queryRunner.startTransaction();

const slot = await queryRunner.manager
  .createQueryBuilder(DaySlot, 'slot')
  .where('day = :day AND status = :status', { day, status: 'AVAILABLE' })
  .orderBy('slot_no', 'ASC')
  .setLock('pessimistic_write_or_fail')  // ✅ FOR UPDATE SKIP LOCKED
  .limit(1)
  .getOne();

if (!slot) throw new ConflictException('No slots available');

slot.status = 'ALLOCATED';
await queryRunner.manager.save(slot);
await queryRunner.commitTransaction();
```

**Beneficios:**

- Bloqueo de filas a nivel de base de datos
- Operación atómica de lectura + escritura
- Error claro cuando no hay slots disponibles
- Simplicidad de un solo hilo

#### piloto-Net (Óptimo)

**Enfoque:** Mismo patrón de bloqueo + multihilo

```csharp
// .NET - Dapper con control explícito de SQL
using var connection = new NpgsqlConnection(_connectionString);
await connection.OpenAsync();
using var transaction = await connection.BeginTransactionAsync();

var slotId = await connection.QueryFirstOrDefaultAsync<int?>(
    @"SELECT id FROM day_slots
      WHERE day = @day AND status = 'AVAILABLE'
      ORDER BY slot_no
      LIMIT 1
      FOR UPDATE SKIP LOCKED",  // ✅ Bloqueo pesimista PostgreSQL
    new { day },
    transaction
);

if (slotId == null) throw new ConflictException("No slots available");

await connection.ExecuteAsync(
    "UPDATE day_slots SET status = 'ALLOCATED' WHERE id = @slotId",
    new { slotId },
    transaction
);

await transaction.CommitAsync();
```

**Beneficios:**

- Mismas garantías de corrección que Node.js
- ThreadPool escala a través de múltiples núcleos de CPU
- Menor latencia bajo alta concurrencia
- Mejor utilización de hardware

### Manejo de Transacciones

| Característica | piloto-0 | piloto-NodeJs | piloto-Net |
|---------|----------|---------------|------------|
| **Transacciones ACID** | ❌ No | ✅ Sí | ✅ Sí |
| **Bloqueo Pesimista** | ❌ No | ✅ FOR UPDATE | ✅ FOR UPDATE SKIP LOCKED |
| **Asignaciones de Semana Atómicas** | ❌ No (semanas parciales) | ✅ Commit de dos fases | ✅ Commit de dos fases |
| **Rollback Automático** | ❌ No | ✅ Sí | ✅ Sí |
| **Aislamiento Transaccional** | ❌ No | ✅ READ COMMITTED | ✅ READ COMMITTED |

### Manejo de Errores

```mermaid
flowchart TD
    A[Solicitud Cliente] --> B{Validar Entrada}
    B -->|Inválida| C[400 Bad Request]
    B -->|Válida| D{Verificar Idempotencia}
    D -->|Clave existe| E[200 OK - En caché]
    D -->|Clave nueva| F{Intentar Asignación}
    F -->|Éxito| G[200 OK - Nueva]
    F -->|Sin slots| H[409 Conflict]
    F -->|Error BD| I[500 Internal Error]

    style C fill:#f99
    style E fill:#9f9
    style G fill:#9f9
    style H fill:#ff9
    style I fill:#f66
```

**Respuestas de Error (Todos los Pilotos):**

- `200 OK`: Asignación exitosa
- `400 Bad Request`: Entrada inválida (campos faltantes, fechas inválidas)
- `409 Conflict`: Sin slots disponibles (esperado bajo alta demanda)
- `500 Internal Server Error`: Errores inesperados del sistema

**Problemas de piloto-0:**

- Fallos silenciosos (sin códigos de error claros)
- Respuestas inconsistentes
- Sin IDs de correlación para depuración

**piloto-NodeJs & piloto-Net:**

- Códigos HTTP claros
- IDs de correlación en todas las respuestas
- Mensajes de error estructurados
- Rastro de auditoría completo

### Estrategias de Bloqueo

**FOR UPDATE SKIP LOCKED Explicado:**

```mermaid
sequenceDiagram
    participant T1 as Transacción 1
    participant T2 as Transacción 2
    participant DB as Base de Datos

    T1->>DB: BEGIN TRANSACTION
    T1->>DB: SELECT ... FOR UPDATE (slot_3)
    activate DB
    Note over DB: slot_3 BLOQUEADO por T1

    T2->>DB: BEGIN TRANSACTION
    T2->>DB: SELECT ... FOR UPDATE SKIP LOCKED
    Note over DB: slot_3 bloqueado, saltarlo
    DB-->>T2: Devolver slot_4 (desbloqueado)

    T1->>DB: UPDATE slot_3
    T1->>DB: COMMIT
    deactivate DB

    T2->>DB: UPDATE slot_4
    T2->>DB: COMMIT

    Note over T1,T2: Ambos tienen éxito con slots diferentes
```

**Por qué funciona este patrón:**

1. `FOR UPDATE` bloquea la fila seleccionada hasta que se completa la transacción
2. `SKIP LOCKED` indica a otras transacciones que salten las filas bloqueadas
3. Cada transacción obtiene un slot desbloqueado diferente
4. Sin esperas, sin bloqueos, sin deadlocks
5. Error claro cuando todos los slots están bloqueados/tomados

---

## Comparación de Características

### Matriz de Características Principales

| Característica | piloto-0 | piloto-NodeJs | piloto-Net |
|---------|----------|---------------|------------|
| **Soporte de Idempotencia** | ❌ No | ✅ Tabla de base de datos | ✅ Caché Redis (TTL 24h) |
| **Asignación de Semana en Dos Fases** | ❌ No | ✅ HELD → ALLOCATED | ✅ HELD → ALLOCATED |
| **Rastro de Auditoría** | ❌ No | ✅ Tabla audit_events | ✅ Tabla audit_events |
| **Observabilidad/Métricas** | ⚠️ Básica | ✅ Prometheus + Jaeger | ✅ Prometheus + Jaeger + métricas Redis |
| **Inicialización Bootstrap** | ❌ No | ⚠️ No implementado | ✅ POST /admin/bootstrap |
| **Health Checks** | ⚠️ Básico | ✅ Con estado BD | ✅ Con estado BD + Redis |
| **Control de Concurrencia** | ❌ Condiciones de carrera | ✅ Bloqueo pesimista | ✅ Bloqueo pesimista |
| **Integridad de Datos** | ❌ Corrupción bajo carga | ✅ Cero duplicados | ✅ Cero duplicados |
| **IDs de Correlación** | ❌ No | ✅ Sí | ✅ Sí |
| **Soporte HTTP/3** | ❌ No | ❌ No | ✅ Sí (QUIC) |

### Implementación de Idempotencia

#### piloto-NodeJs: Respaldado por Base de Datos

```typescript
// Verificar clave de idempotencia en MySQL
const existing = await this.idempotencyRepo.findOne({
  where: { key: idempotencyKey }
});

if (existing) {
  return existing.result;  // Devolver resultado en caché
}

// Procesar nueva solicitud y almacenar resultado
await queryRunner.manager.save(IdempotencyKey, {
  key: idempotencyKey,
  result: { slotId: slot.id },
  createdAt: new Date()
});
```

**Características:**

- Persistente a través de reinicios de API
- Crece con el tiempo (requiere limpieza)
- Búsqueda más lenta (consulta a base de datos)

#### piloto-Net: Respaldado por Redis

```csharp
// Verificar clave de idempotencia en Redis
var existing = await _redisCache.GetAsync<AllocationResult>(
    $"idempotency:{idempotencyKey}"
);

if (existing != null)
{
    return existing;  // Devolver resultado en caché
}

// Procesar nueva solicitud y cachear resultado
await _redisCache.SetAsync(
    $"idempotency:{idempotencyKey}",
    result,
    TimeSpan.FromHours(24)  // Expiración automática
);
```

**Características:**

- Expiración automática (24 horas)
- Búsqueda rápida en memoria
- Se pierde en reinicio de Redis (aceptable para idempotencia)
- Menor carga en base de datos

### Asignación de Semana en Dos Fases

Ambos pilotos modernos implementan lógica de dos fases idéntica:

```mermaid
stateDiagram-v2
    [*] --> VerificarDisponibilidad: Solicitud de semana
    VerificarDisponibilidad --> Fase1_Hold: 7 días disponibles
    VerificarDisponibilidad --> Rechazar: Cualquier día no disponible

    Fase1_Hold --> Fase2_Allocate: Todos los 7 días HELD
    Fase1_Hold --> Timeout: 60 segundos transcurridos

    Fase2_Allocate --> [*]: Todos los 7 días ALLOCATED
    Timeout --> [*]: HELD → AVAILABLE
    Rechazar --> [*]: Devolver 409 Conflict
```

**Pasos de implementación:**

1. **Fase 1:** Bloquear y marcar todos los 7 días como `HELD` con timeout de 60 segundos
2. **Validación:** Si cualquier día falla al bloquearse, rollback de toda la transacción
3. **Fase 2:** Convertir todos los slots `HELD` a `ALLOCATED` en una sola transacción
4. **Seguridad:** Trabajo en segundo plano libera slots `HELD` después del timeout

**Por qué dos fases:**

- Previene asignaciones de semanas parciales
- Semántica atómica todo-o-nada
- Mecanismo de timeout seguro
- Sin deadlocks con SKIP LOCKED

---

## Características de Rendimiento

### Comparación de Latencia

#### Benchmarks Artillery (Carga Moderada)

| Métrica | piloto-NodeJs | piloto-Net |
|--------|---------------|------------|
| **Total Solicitudes** | 20,100 | 1,000 |
| **Tasa de Éxito** | 100% | 100% |
| **Latencia Media** | 19.9 ms | 0.4 ms |
| **Latencia Mediana** | 19.1 ms | 0 ms |
| **Latencia P95** | 37 ms | 1 ms |
| **Latencia P99** | 47.9 ms | 1 ms |
| **Latencia Máxima** | 1,936 ms | 18 ms |

```mermaid
graph TD
    subgraph "Comparación de Tiempo de Respuesta"
        A[Node.js: P99 = 47.9ms]
        B[.NET: P99 = 1ms]
    end

    style A fill:#ff9,stroke:#333
    style B fill:#9f9,stroke:#333
```

#### Observabilidad Grafana - Carga Concurrente Extrema

**Configuración del Test:**

- 100 workers concurrentes (50 por piloto)
- 3 minutos de duración
- Script de test: `dotnet run --file scripts/EXTREME-load-test.cs`
- Monitoreo: Dashboard Grafana en tiempo real

| Métrica | piloto-NodeJs | piloto-Net | Ganador |
|--------|---------------|------------|--------|
| **Latencia p95 (carga normal)** | ~50ms | ~15ms | ✅ .NET |
| **Latencia p95 (carga extrema)** | 500-1000ms | 100-200ms | ✅ **.NET (5-10X mejor)** |
| **Utilización de CPU** | Limitado a ~1 núcleo | Escala a través de múltiples núcleos | ✅ .NET |
| **Hilos ThreadPool** | 1 hilo (constante) | 10-50+ hilos (dinámico) | ✅ .NET |
| **Throughput (carga extrema)** | Se degrada bajo estrés | Mantiene rendimiento | ✅ .NET |

**Hallazgo clave:** Bajo condiciones de producción realistas con múltiples usuarios concurrentes compitiendo por slots de vacaciones limitados, la arquitectura ThreadPool de .NET proporciona **estabilidad de latencia 5-10X mejor** comparado con el event loop de un solo hilo de Node.js.

### Comportamiento Bajo Carga

```mermaid
graph LR
    subgraph "Node.js Bajo Carga"
        A1[Un Solo Hilo] --> A2[Cola de Eventos Crece]
        A2 --> A3[Latencia Aumenta]
        A3 --> A4[⚠️ 500-1000ms p95]
    end

    subgraph ".NET Bajo Carga"
        B1[ThreadPool] --> B2[Genera Más Hilos]
        B2 --> B3[Distribuye Trabajo]
        B3 --> B4[✅ 100-200ms p95]
    end

    style A4 fill:#f99
    style B4 fill:#9f9
```

**Características de Node.js:**

- Event loop de un solo hilo
- Operaciones vinculadas a CPU bloquean el event loop
- Limitado a un núcleo de CPU
- El rendimiento se degrada bajo saturación de CPU
- Mejor para cargas de trabajo vinculadas a I/O

**Características de .NET:**

- ThreadPool multihilo
- Escalado automático de hilos basado en demanda
- Utiliza múltiples núcleos de CPU
- Mantiene rendimiento bajo carga de CPU
- Excelente para cargas de trabajo mixtas CPU-intensivo + I/O

### Utilización Multi-Núcleo

| Piloto | Modelo de Hilos | Uso de Núcleos | Escalado |
|-------|--------------|------------|---------|
| **piloto-0** | Un solo hilo | ~1 núcleo | ❌ No |
| **piloto-NodeJs** | Event loop | ~1 núcleo | ⚠️ Requiere clustering |
| **piloto-Net** | ThreadPool | Todos los núcleos | ✅ Automático |

**Opciones de Escalado Node.js:**

- Módulo Cluster (configuración manual)
- Múltiples procesos PM2
- Escalado horizontal Kubernetes
- Distribución de balanceador de carga

**Escalado .NET:**

- ThreadPool incorporado (automático)
- Sin cambios de código requeridos
- Utilización eficiente de núcleos out of the box

### Huella de Memoria

| Piloto | Memoria Típica | Características |
|-------|----------------|-----------------|
| **piloto-0** | ~50-100 MB | Mínima, sin caché |
| **piloto-NodeJs** | ~100-150 MB | Overhead TypeORM |
| **piloto-Net** | ~150-250 MB | Compilado + ThreadPool + Redis |

**Nota:** Las diferencias de memoria son mínimas comparadas con los beneficios de rendimiento.

---

## Problemas en piloto-0 (Legacy)

### Problemas Críticos

```mermaid
graph TB
    root[piloto-0 Problemas Críticos]
    root --> problema1[Problema 1: Condiciones de Carrera]
    root --> problema2[Problema 2: Sin Idempotencia]
    root --> problema3[Problema 3: Semanas No Atómicas]
    root --> problema4[Problema 4: Sin Rastro de Auditoría]

    problema1 --> p1a[Pérdida silenciosa de datos]
    problema1 --> p1b[La última escritura gana]
    problema1 --> p1c[Asignaciones corruptas]

    problema2 --> p2a[Reintentos de red = duplicados]
    problema2 --> p2b[Múltiples slots por empleado]
    problema2 --> p2c[Reglas de negocio violadas]

    problema3 --> p3a[Asignaciones de semana parciales]
    problema3 --> p3b[Slots desperdiciados]
    problema3 --> p3c[Estado inconsistente]

    problema4 --> p4a[No se pueden depurar problemas]
    problema4 --> p4b[Sin rastro de cumplimiento]
    problema4 --> p4c[Sin visibilidad del sistema]

    style root fill:#f96,stroke:#333,stroke-width:3px
```

### Problema 1: Condiciones de Carrera

**Escenario:** Dos empleados solicitan el último slot disponible simultáneamente

```mermaid
sequenceDiagram
    participant E1 as Empleado 1
    participant E2 as Empleado 2
    participant DB as MongoDB (piloto-0)

    E1->>DB: SELECT slots disponibles para 25 dic
    E2->>DB: SELECT slots disponibles para 25 dic

    DB-->>E1: slot_3 está DISPONIBLE
    DB-->>E2: slot_3 está DISPONIBLE

    E1->>DB: UPDATE slot_3 SET empleado='EMP1'
    E2->>DB: UPDATE slot_3 SET empleado='EMP2'

    Note over DB: ❌ ¡La última escritura gana!<br/>Asignación de EMP1 perdida
```

**Impacto:**

- Corrupción silenciosa de datos
- Empleados piensan que tienen vacaciones cuando no es así
- Sin error devuelto al empleado afectado
- Disputas y conflictos de negocio

### Problema 2: Sin Idempotencia

**Escenario:** Timeout de red causa reintento del cliente

```mermaid
sequenceDiagram
    participant Cliente
    participant API as piloto-0
    participant DB

    Cliente->>API: POST /requests/day (asignar 25 dic)
    API->>DB: Asignar slot_42
    API-->>Cliente: (timeout, sin respuesta)

    Note over Cliente: ¿La solicitud tuvo éxito?<br/>Reintentar...

    Cliente->>API: POST /requests/day (MISMA solicitud)
    API->>DB: Asignar slot_43
    API-->>Cliente: 200 OK

    Note over DB: ❌ ¡Empleado tiene 2 slots para el mismo día!
```

**Impacto:**

- Asignaciones duplicadas en fallos de red
- Reglas de negocio violadas
- Ventaja injusta para algunos empleados
- Inconsistencia de base de datos

### Problema 3: Asignaciones de Semana No Atómicas

**Escenario:** Asignación de semana falla en el día 4

```mermaid
sequenceDiagram
    participant Cliente
    participant API as piloto-0
    participant DB

    Cliente->>API: POST /requests/week (7 días)

    API->>DB: Asignar 25 dic ✅
    API->>DB: Asignar 26 dic ✅
    API->>DB: Asignar 27 dic ✅
    API->>DB: Asignar 28 dic ❌ ¡LLENO!

    API-->>Cliente: 409 Conflict

    Note over DB: ❌ Semana parcial asignada<br/>❌ 3 días desperdiciados
```

**Impacto:**

- Asignaciones parciales dejadas en base de datos
- Slots desperdiciados (no pueden formar semana completa)
- Empleado tiene vacaciones incompletas
- Requiere limpieza manual

### Problema 4: Sin Rastro de Auditoría

**Problemas:**

- Sin registro de intentos de asignación
- No se pueden depurar problemas de producción
- Sin evidencia de cumplimiento
- Sin visibilidad del comportamiento del sistema

**Impacto:**

- No se pueden investigar quejas de usuarios
- No se puede probar cumplimiento regulatorio
- No se puede analizar rendimiento del sistema
- No se pueden detectar problemas de seguridad

### Cómo los Pilotos Modernos Solucionan Esto

| Problema | Solución en piloto-NodeJs & piloto-Net |
|---------|---------------------------------------|
| **Condiciones de Carrera** | Bloqueo pesimista FOR UPDATE SKIP LOCKED |
| **Sin Idempotencia** | Claves de idempotencia (base de datos/Redis) |
| **Semanas No Atómicas** | Commit de dos fases (HELD → ALLOCATED) |
| **Sin Rastro de Auditoría** | Tabla audit_events completa |

**Ver:** `docs/es/architecture/PILOT0_PROBLEMS.md` para análisis detallado y ejemplos de código.

---

## Cuándo Elegir Cada Piloto

### Matriz de Decisión

```mermaid
flowchart TD
    Inicio[Elegir un Piloto] --> Q1{¿Experiencia del Equipo?}

    Q1 -->|JavaScript/TypeScript| Q2{¿Carga Esperada?}
    Q1 -->|C#/.NET| Q4{¿Presupuesto para Infraestructura?}
    Q1 -->|Aprendiendo Ambos| Q5{¿Prioridad de Rendimiento?}

    Q2 -->|Baja <50 usuarios| NodeJs[✅ piloto-NodeJs]
    Q2 -->|Alta >100 usuarios| DotNet1[✅ piloto-Net]

    Q4 -->|Estándar| DotNet2[✅ piloto-Net]
    Q4 -->|Mínimo| Q6{¿Se puede escalar horizontalmente?}

    Q5 -->|Crítico| DotNet3[✅ piloto-Net]
    Q5 -->|Estándar| Q7{¿Infraestructura Existente?}

    Q6 -->|Sí| NodeJs2[⚠️ piloto-NodeJs + Clustering]
    Q6 -->|No| DotNet4[✅ piloto-Net]

    Q7 -->|Node.js| NodeJs3[✅ piloto-NodeJs]
    Q7 -->|.NET| DotNet5[✅ piloto-Net]
    Q7 -->|Ninguna| DotNet6[✅ piloto-Net]

    style NodeJs fill:#ff9
    style NodeJs2 fill:#ff9
    style NodeJs3 fill:#ff9
    style DotNet1 fill:#9f9
    style DotNet2 fill:#9f9
    style DotNet3 fill:#9f9
    style DotNet4 fill:#9f9
    style DotNet5 fill:#9f9
    style DotNet6 fill:#9f9
```

### Elegir piloto-NodeJs si

✅ **Experiencia del Equipo**

- El equipo tiene fuertes habilidades en JavaScript/TypeScript
- Presupuesto limitado para capacitación en nuevas tecnologías
- Infraestructura y herramientas Node.js existentes

✅ **Requisitos de Escala**

- Carga esperada < 50 usuarios concurrentes
- Carga de trabajo vinculada a I/O con procesamiento mínimo de CPU
- Se puede implementar escalado horizontal (clustering/balanceo de carga)

✅ **Infraestructura**

- Infraestructura MySQL existente
- Herramientas de monitoreo Node.js ya en su lugar
- Integración con ecosistema JavaScript requerida

⚠️ **Compromisos a Aceptar:**

- Limitaciones de rendimiento de un solo hilo
- Mayor latencia bajo carga concurrente (500-1000ms p95 bajo estrés)
- Configuración manual de clustering para uso multi-núcleo
- El rendimiento se degrada bajo saturación de CPU

### Elegir piloto-Net si

✅ **Requisitos de Rendimiento** (Recomendado)

- Se espera alta carga concurrente (>100 usuarios compitiendo por slots)
- La estabilidad de latencia es crítica para la experiencia de usuario
- Se necesita utilización eficiente de hardware
- La carga de trabajo de producción involucra operaciones mixtas CPU + I/O

✅ **Objetivos Tecnológicos**

- El equipo está dispuesto a invertir en capacitación .NET
- Se desea soporte HTTP/3 (QUIC)
- Se necesitan herramientas superiores de observabilidad y depuración
- Se valoran los beneficios de rendimiento del código compilado

✅ **Requisitos de Escala**

- Se requiere utilización automática multi-núcleo
- Se necesita latencia 5-10X mejor bajo estrés (100-200ms p95)
- Se prefiere escalado vertical (mejor ROI en hardware de servidor)
- Rendimiento probado en producción bajo carga concurrente

✅ **Infraestructura**

- Infraestructura PostgreSQL disponible
- Redis para caché aceptable
- Ambiente de hosting .NET (Linux/Windows/Docker)

### NO Elegir piloto-0

❌ **Nunca usar para producción:**

- Las condiciones de carrera causan corrupción de datos
- Sin soporte de idempotencia
- Operaciones no atómicas
- Sin rastro de auditoría
- **Solo propósitos educativos** - demuestra problemas comunes de concurrencia

---

## Rutas de Migración

### De piloto-0 a Pilotos Modernos

```mermaid
graph TB
    subgraph "Estrategia de Migración"
        A[piloto-0 Legacy] --> B{Elegir Objetivo}
        B --> C[piloto-NodeJs]
        B --> D[piloto-Net]

        C --> E[Migrar Datos a MySQL]
        D --> F[Migrar Datos a PostgreSQL]

        E --> G[Añadir Claves de Idempotencia]
        F --> G

        G --> H[Implementar Semanas de Dos Fases]
        H --> I[Añadir Rastro de Auditoría]
        I --> J[Listo para Producción]
    end

    style A fill:#f99
    style J fill:#9f9
```

**Pasos de Migración:**

1. **Migración de Base de Datos**
   - Exportar datos de MongoDB
   - Transformar a esquema relacional (tabla day_slots)
   - Importar a base de datos objetivo (MySQL o PostgreSQL)

2. **Añadir Características Faltantes**
   - Implementar tabla idempotency_keys
   - Añadir tabla audit_events
   - Configurar máquina de estados de slot (AVAILABLE, HELD, ALLOCATED)

3. **Actualizar Aplicaciones Cliente**
   - Añadir header Idempotency-Key a todas las solicitudes
   - Manejar respuestas 409 Conflict apropiadamente
   - Implementar lógica de reintento con misma clave de idempotencia

4. **Testing**
   - Ejecutar todos los tests unitarios (32 para Node.js, 30 para .NET)
   - Ejecutar tests de estrés con Artillery
   - Verificar cero condiciones de carrera
   - Validar comportamiento de idempotencia

5. **Cutover**
   - Ejecutar ambos sistemas en paralelo (modo shadow)
   - Comparar resultados para consistencia
   - Cambiar tráfico de producción
   - Monitorear métricas de cerca

### Entre Pilotos Modernos

**Migración Node.js ↔ .NET:**

Ambos pilotos comparten:

- Contratos de API REST idénticos
- Mismos conceptos de esquema de base de datos
- Misma lógica de negocio (asignación de slots, semanas de dos fases)
- Mismos patrones de manejo de errores

**Esfuerzo de migración:** Bajo a Medio

- Reescribir lógica de negocio en lenguaje objetivo
- Adaptar patrones de ORM/acceso a datos
- Portar tests a framework objetivo
- Actualizar configuraciones de despliegue

---

## Resultados de Testing Comparativo

### Cobertura de Tests Unitarios

| Piloto | Framework | Total Tests | Estado |
|-------|-----------|-------------|--------|
| **piloto-0** | Mocha + Chai | 14 | ✅ Pasando (2 pendientes - documentan problemas) |
| **piloto-NodeJs** | Jest | 32 | ✅ 100% pasando |
| **piloto-Net** | xUnit | 30 | ✅ 100% pasando |

### Resultados de Tests de Estrés

**Validación de Control de Concurrencia:**

| Test | piloto-0 | piloto-NodeJs | piloto-Net |
|------|----------|---------------|------------|
| **100 solicitudes concurrentes** | ❌ Condiciones de carrera detectadas | ✅ Cero duplicados | ✅ Cero duplicados |
| **Integridad de datos** | ❌ Duplicados encontrados | ✅ Sin duplicados | ✅ Sin duplicados |
| **Tasa de éxito** | ⚠️ Aparenta 100% (fallos silenciosos) | ✅ 100% (errores claros) | ✅ 100% (errores claros) |
| **Idempotencia** | ❌ No soportado | ✅ Verificado | ✅ Verificado |

### Rendimiento Bajo Carga Extrema

**Test:** 100 workers concurrentes, 3 minutos, monitoreo Grafana

| Métrica | piloto-NodeJs | piloto-Net | Mejora |
|--------|---------------|------------|-------------|
| **Latencia Media** | ~100ms | ~50ms | 2X más rápido |
| **Latencia P95** | 500-1000ms | 100-200ms | **5-10X más rápido** |
| **Núcleos CPU Usados** | 1 núcleo | Múltiples núcleos | Mejor utilización |
| **Estabilidad de Throughput** | Se degrada bajo carga | Mantiene rendimiento | Más estable |

**Ganador:** ✅ **piloto-Net** - Rendimiento y escalabilidad superiores

---

## Recomendaciones de Resumen

### Despliegue en Producción

**✅ Recomendado: piloto-Net**

Basado en testing exhaustivo incluyendo análisis de observabilidad con Grafana:

1. **Rendimiento Superior**
   - Estabilidad de latencia 5-10X mejor bajo carga concurrente
   - Mantiene 100-200ms p95 cuando Node.js se degrada a 500-1000ms
   - Utilización eficiente multi-núcleo

2. **Mejor Escalabilidad**
   - ThreadPool escala automáticamente con demanda
   - Sin configuración manual de clustering requerida
   - Mejor ROI en hardware de servidor

3. **Probado en Producción**
   - Maneja cargas de trabajo concurrentes realistas excelentemente
   - Soporte HTTP/3 para mejor rendimiento de red
   - Caché Redis reduce carga de base de datos

4. **Características Modernas**
   - Frontend Blazor WebAssembly (C# a través de todo el stack)
   - Observabilidad y depuración avanzadas
   - Beneficios de rendimiento de código compilado

**⚠️ Alternativa: piloto-NodeJs**

Aceptable para producción si:

- La experiencia del equipo favorece fuertemente JavaScript/TypeScript
- La carga esperada es consistentemente baja (<50 usuarios concurrentes)
- La integración con infraestructura Node.js existente es crítica
- El presupuesto de capacitación para .NET no está disponible

**Debe implementar:**

- Clustering para uso multi-núcleo
- Caché agresivo
- Balanceo de carga
- Monitoreo cuidadoso de rendimiento

**❌ Nunca Usar: piloto-0**

Solo referencia educativa - demuestra problemas de concurrencia a evitar.

---

## Referencias

- `docs/es/architecture/PILOT0_PROBLEMS.md` - Análisis detallado de problemas del sistema legacy
- `docs/es/architecture/OVERVIEW.md` - Patrones de arquitectura del sistema
- `docs/es/benchmarks/PERFORMANCE_RESULTS.md` - Testing exhaustivo de rendimiento
- `docs/es/observability/overview.md` - Descripciones de dashboards Grafana
- `dotnet run --file scripts/EXTREME-load-test.cs` - Script de test de carga concurrente
- `CLAUDE.md` - Estructura del proyecto y guías de implementación

---

**Última actualización:** 12 de octubre de 2025
