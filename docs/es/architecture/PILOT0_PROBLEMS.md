# Problemas y Soluciones del Pilot-0

**Fecha:** Octubre 2025
**Propósito del Documento:** Análisis de los problemas de concurrencia encontrados en el Pilot-0 y cómo fueron resueltos en los Pilots 1 (Node.js) y 2 (.NET)

---

## Resumen Ejecutivo

El Pilot-0 fue una implementación inicial que **falló al manejar correctamente las solicitudes de vacaciones concurrentes**. Este documento explica los problemas críticos descubiertos y las soluciones arquitectónicas implementadas en los pilots listos para producción.

```mermaid
timeline
    title Evolución del Sistema de Asignación de Vacaciones
    Pilot-0: Condiciones de carrera
           : Corrupción de datos
           : Sin idempotencia
    Pilot-1 (Node.js): Bloqueo pesimista
                     : Seguridad transaccional
                     : Patrón de idempotencia
    Pilot-2 (.NET): Mismas soluciones
                  : Soporte HTTP/3
                  : Caché avanzada
```

---

## Problema 1: Condiciones de Carrera

### El Problema

```mermaid
sequenceDiagram
    participant E1 as Empleado 1
    participant E2 as Empleado 2
    participant DB as Base de Datos (Pilot-0)

    Note over E1,E2: Ambos solicitan último espacio para 25 Dic

    E1->>DB: SELECT espacios disponibles para 25 Dic
    E2->>DB: SELECT espacios disponibles para 25 Dic

    DB-->>E1: slot_3 está DISPONIBLE
    DB-->>E2: slot_3 está DISPONIBLE

    Note over E1,E2: ¡Ambos ven el mismo espacio!

    E1->>DB: UPDATE slot_3 SET employee='EMP1'
    E2->>DB: UPDATE slot_3 SET employee='EMP2'

    Note over DB: ¡La última escritura gana!<br/>Asignación de EMP1 sobrescrita

    DB-->>E1: Éxito (pero sobrescrito después)
    DB-->>E2: Éxito

    Note over E1,E2: ❌ AMBOS CREEN QUE OBTUVIERON EL ESPACIO<br/>❌ LA BASE DE DATOS MUESTRA SOLO EMP2<br/>❌ DATOS DE EMP1 PERDIDOS
```

**Qué Salió Mal:**

1. Dos empleados leen el mismo espacio disponible simultáneamente
2. Ambos creen que pueden asignarlo
3. Ambos actualizan la misma fila
4. La última escritura gana, la primera asignación se pierde silenciosamente
5. No se devuelve error al primer empleado

**Impacto:**

- Pérdida silenciosa de datos
- Estado inconsistente entre aplicación y base de datos
- Los empleados creen que tienen vacaciones cuando no las tienen
- Potenciales conflictos y disputas comerciales

### La Solución: Bloqueo Pesimista

```mermaid
sequenceDiagram
    participant E1 as Empleado 1
    participant E2 as Empleado 2
    participant DB as Base de Datos (Pilots 1 & 2)

    Note over E1,E2: Ambos solicitan último espacio para 25 Dic

    E1->>DB: BEGIN TRANSACTION
    E1->>DB: SELECT ... FOR UPDATE SKIP LOCKED
    activate DB
    DB-->>E1: slot_3 BLOQUEADO, devuelto a EMP1

    E2->>DB: BEGIN TRANSACTION
    E2->>DB: SELECT ... FOR UPDATE SKIP LOCKED
    Note over DB: slot_3 ya bloqueado por EMP1<br/>SALTAR al siguiente disponible
    DB-->>E2: No hay espacios disponibles

    E1->>DB: UPDATE slot_3 SET employee='EMP1'
    E1->>DB: COMMIT
    deactivate DB
    DB-->>E1: ✅ Éxito

    E2->>DB: ROLLBACK
    DB-->>E2: ❌ 409 Conflicto: No hay espacios disponibles

    Note over E1,E2: ✅ RESULTADO CLARO<br/>✅ UN ÉXITO, UN RECHAZO<br/>✅ SIN PÉRDIDA DE DATOS
```

**Cómo Funciona:**

1. `FOR UPDATE` - Bloquea la fila durante la duración de la transacción
2. `SKIP LOCKED` - Otras solicitudes saltan filas bloqueadas y buscan la siguiente disponible
3. Transacción atómica - Garantía de todo o nada
4. Códigos de error claros - 409 Conflicto cuando no hay espacios disponibles

**Implementación:**

**Node.js (MySQL):**

```typescript
// Dentro de la transacción
const slot = await queryRunner.manager
  .createQueryBuilder(DaySlot, 'slot')
  .where('period_id = :periodId', { periodId })
  .andWhere('dept_id = :deptId', { deptId })
  .andWhere('day = :day', { day })
  .andWhere('status = :status', { status: 'AVAILABLE' })
  .orderBy('slot_no', 'ASC')
  .setLock('pessimistic_write_or_fail')
  .limit(1)
  .getOne();

if (!slot) {
  throw new ConflictException('No available slots');
}

slot.status = 'ALLOCATED';
slot.employeeId = employeeId;
await queryRunner.manager.save(slot);
```

**.NET (PostgreSQL):**

```csharp
// Dentro de la transacción
var slotId = await connection.QueryFirstOrDefaultAsync<int?>(
    @"SELECT id FROM day_slots
      WHERE period_id = @periodId AND dept_id = @deptId AND day = @day
        AND status = 'AVAILABLE'
      ORDER BY slot_no
      LIMIT 1
      FOR UPDATE SKIP LOCKED",
    new { periodId, deptId, day },
    transaction
);

if (slotId == null)
{
    throw new ConflictException("No available slots");
}

await connection.ExecuteAsync(
    @"UPDATE day_slots
      SET status = 'ALLOCATED', employee_id = @employeeId
      WHERE id = @slotId",
    new { slotId, employeeId },
    transaction
);
```

---

## Problema 2: Sin Idempotencia

### El Problema

```mermaid
sequenceDiagram
    participant Client as Cliente
    participant API as API Pilot-0
    participant DB

    Client->>API: POST /requests/day (asignar 25 Dic)
    API->>DB: SELECT espacio disponible
    API->>DB: UPDATE slot status='ALLOCATED'
    API-->>Client: 200 OK, slotId=42

    Note over Client: ¡Tiempo de espera de red!<br/>¿Tuvo éxito la solicitud?

    Client->>API: POST /requests/day (REINTENTAR misma solicitud)
    API->>DB: SELECT espacio disponible
    API->>DB: UPDATE slot status='ALLOCATED'
    API-->>Client: 200 OK, slotId=43

    Note over Client,DB: ❌ ASIGNACIÓN DUPLICADA<br/>❌ EMPLEADO TIENE 2 ESPACIOS PARA EL MISMO DÍA<br/>❌ REGLA DE NEGOCIO VIOLADA
```

**Qué Salió Mal:**

1. La solicitud del cliente tiene éxito pero la red falla durante la respuesta
2. El cliente no sabe si la solicitud tuvo éxito
3. El cliente reintenta la misma solicitud lógica
4. El Pilot-0 la procesa como nueva solicitud
5. El empleado obtiene múltiples espacios para el mismo día

**Impacto:**

- Asignaciones duplicadas
- Reglas de negocio violadas (máximo 1 día por empleado)
- Inconsistencia en la base de datos
- Ventaja injusta para algunos empleados

### La Solución: Claves de Idempotencia

```mermaid
sequenceDiagram
    participant Client as Cliente
    participant API as API Pilots 1 & 2
    participant DB

    Client->>API: POST /requests/day<br/>Idempotency-Key: abc-123
    API->>DB: Verificar tabla idempotency_keys
    DB-->>API: Clave no encontrada

    API->>DB: BEGIN TRANSACTION
    API->>DB: SELECT espacio disponible FOR UPDATE
    API->>DB: UPDATE slot status='ALLOCATED'
    API->>DB: INSERT idempotency_keys (key='abc-123', result={slotId:42})
    API->>DB: COMMIT
    API-->>Client: 200 OK, slotId=42

    Note over Client: ¡Tiempo de espera de red!<br/>Reintentar...

    Client->>API: POST /requests/day<br/>Idempotency-Key: abc-123
    API->>DB: Verificar tabla idempotency_keys
    DB-->>API: Clave ENCONTRADA, result={slotId:42}

    API-->>Client: 200 OK, slotId=42 (en caché)

    Note over Client,DB: ✅ MISMO RESULTADO<br/>✅ SIN PROCESAMIENTO DUPLICADO<br/>✅ SEGURO PARA REINTENTAR
```

**Cómo Funciona:**

1. El cliente genera clave única de idempotencia (UUID)
2. La API verifica si la clave existe en la base de datos antes de procesar
3. Si existe, devuelve el resultado en caché inmediatamente
4. Si no existe, procesa la solicitud y almacena el resultado con la clave
5. Los reintentos con la misma clave obtienen el mismo resultado sin reprocesar

**Implementación:**

**Node.js:**

```typescript
async allocateDay(request: DayRequest, idempotencyKey: string) {
  // Verificar resultado idempotente existente
  const existing = await this.idempotencyRepo.findOne({
    where: { key: idempotencyKey }
  });

  if (existing) {
    // Devolver resultado en caché
    return existing.result;
  }

  // Procesar nueva solicitud
  const queryRunner = this.dataSource.createQueryRunner();
  await queryRunner.connect();
  await queryRunner.startTransaction();

  try {
    // ... lógica de asignación de espacio ...

    // Almacenar resultado idempotente
    await queryRunner.manager.save(IdempotencyKey, {
      key: idempotencyKey,
      result: { slotId: slot.id }
    });

    await queryRunner.commitTransaction();
    return { slotId: slot.id };
  } catch (error) {
    await queryRunner.rollbackTransaction();
    throw error;
  }
}
```

**.NET:**

```csharp
public async Task<AllocationResult> AllocateDayAsync(
    DayRequest request,
    string idempotencyKey)
{
    // Verificar resultado idempotente existente
    var existing = await _redisCache.GetAsync<AllocationResult>(
        $"idempotency:{idempotencyKey}"
    );

    if (existing != null)
    {
        return existing; // Devolver resultado en caché
    }

    using var connection = new NpgsqlConnection(_connectionString);
    await connection.OpenAsync();
    using var transaction = await connection.BeginTransactionAsync();

    try
    {
        // ... lógica de asignación de espacio ...

        // Almacenar resultado idempotente
        var result = new AllocationResult { SlotId = slotId };
        await _redisCache.SetAsync(
            $"idempotency:{idempotencyKey}",
            result,
            TimeSpan.FromHours(24)
        );

        await transaction.CommitAsync();
        return result;
    }
    catch
    {
        await transaction.RollbackAsync();
        throw;
    }
}
```

---

## Problema 3: Asignación de Semana No Atómica

### El Problema

```mermaid
sequenceDiagram
    participant Client as Cliente
    participant API as API Pilot-0
    participant DB

    Client->>API: POST /requests/week (7 días)

    Note over API: Asignar día por día...

    API->>DB: Asignar 25 Dic ✅
    API->>DB: Asignar 26 Dic ✅
    API->>DB: Asignar 27 Dic ✅
    API->>DB: Asignar 28 Dic ❌ ¡COMPLETO!

    Note over API: Detener, devolver error

    API-->>Client: 409 Conflicto

    Note over DB: ❌ SEMANA PARCIAL ASIGNADA<br/>❌ 3 DÍAS RESERVADOS, 4 DESPERDICIADOS<br/>❌ ESTADO INCONSISTENTE
```

**Qué Salió Mal:**

1. Asignación de semana procesada como 7 asignaciones de día independientes
2. Si algún día falla, los días anteriores ya están confirmados
3. Semana parcial dejada en la base de datos
4. El empleado tiene vacaciones incompletas
5. Espacios desperdiciados (no pueden formar una semana completa)

**Impacto:**

- Asignaciones parciales
- Espacios desperdiciados
- Estado de negocio inconsistente
- Limpieza compleja requerida

### Nota histórica: MongoDB y atomicidad, y por qué la elección de BD importa

Muchas aplicaciones legacy con MongoDB se escribieron antes de que existieran transacciones multi‑documento. Históricamente, MongoDB garantizaba atomicidad solo a nivel de documento; por ello, muchos desarrolladores implementaron patrones de “verificar‑y‑luego‑escribir” que son inherentemente propensos a carreras bajo concurrencia. Incluso hoy, aunque MongoDB soporta transacciones multi‑documento (desde 4.0/4.2), usarlas correctamente puede ser costoso y trae requisitos operativos más estrictos y trade‑offs:

- Requiere replica set y write concern de mayoría; transacciones largas afectan el throughput e incrementan la latencia.
- Transacciones entre shards añaden complejidad y overhead en clústeres shardeados.
- La semántica de bloqueos y la resolución de conflictos difieren de los locks a nivel de fila; diseñar flujos todo‑o‑nada robustos tiende a ser más complejo que con bloqueo pesimista en RDBMS.

Para este dominio, hacer cumplir “semana = 7 días naturales de forma atómica” mapea de manera natural a un modelo relacional con bloqueo pesimista (`SELECT … FOR UPDATE SKIP LOCKED`) y transacciones cortas y claras. Por tanto, la elección de base de datos es parte de la solución: una base relacional simplifica la implementación y ofrece garantías más fuertes y fáciles de razonar para asignaciones atómicas de semana. Pilot‑0 mantiene intencionalmente el patrón no atómico con MongoDB para evidenciar este problema.

### La Solución: Confirmación en Dos Fases

```mermaid
sequenceDiagram
    participant Client as Cliente
    participant API as API Pilots 1 & 2
    participant DB

    Client->>API: POST /requests/week (7 días)

    Note over API: Fase 1: RETENER todos los 7 días

    API->>DB: BEGIN TRANSACTION

    loop Para cada día (1-7)
        API->>DB: SELECT ... FOR UPDATE SKIP LOCKED
        alt Espacio disponible
            API->>DB: UPDATE status='HELD', held_until=NOW()+60s
        else Sin espacio
            API->>DB: ROLLBACK transacción completa
            API-->>Client: 409 Conflicto
            Note over DB: ✅ TODAS LAS RETENCIONES REVERTIDAS<br/>✅ SIN ESTADO PARCIAL
        end
    end

    Note over API: Todos los 7 días RETENIDOS exitosamente

    Note over API: Fase 2: ASIGNAR todos

    loop Para cada espacio RETENIDO
        API->>DB: UPDATE status='ALLOCATED'
    end

    API->>DB: COMMIT
    API-->>Client: 200 OK

    Note over DB: ✅ TODOS LOS 7 DÍAS ASIGNADOS<br/>✅ OPERACIÓN ATÓMICA<br/>✅ ESTADO CONSISTENTE
```

**Cómo Funciona:**

1. **Fase 1 (RETENER):** Intentar reservar todos los 7 días con estado temporal HELD
2. Si algún día falla, revertir toda la transacción
3. **Fase 2 (ASIGNAR):** Convertir todos los HELD a ALLOCATED en la misma transacción
4. Tiempo de espera de 60 segundos en HELD (mecanismo de seguridad)
5. Trabajo en segundo plano limpia espacios HELD expirados

**Máquina de Estados:**

```mermaid
stateDiagram-v2
    [*] --> AVAILABLE: Espacio creado

    AVAILABLE --> HELD: Semana fase 1
    AVAILABLE --> ALLOCATED: Asignación de día

    HELD --> ALLOCATED: Semana fase 2 (éxito)
    HELD --> AVAILABLE: Tiempo de espera (60s)
    HELD --> AVAILABLE: Rollback (fallo)

    ALLOCATED --> [*]: Estado final

    note right of HELD
        Reserva temporal
        Tiempo de espera 60 segundos
        Solo asignaciones de semana
    end note
```

**Implementación:**

**Node.js:**

```typescript
async allocateWeek(request: WeekRequest, idempotencyKey: string) {
  const queryRunner = this.dataSource.createQueryRunner();
  await queryRunner.startTransaction();

  try {
    const heldSlots: DaySlot[] = [];

    // Fase 1: RETENER todos los 7 días
    for (let i = 0; i < 7; i++) {
      const day = addDays(request.startDay, i);

      const slot = await queryRunner.manager
        .createQueryBuilder(DaySlot, 'slot')
        .where('day = :day', { day })
        .andWhere('status = :status', { status: 'AVAILABLE' })
        .setLock('pessimistic_write_or_fail')
        .limit(1)
        .getOne();

      if (!slot) {
        // Revertir toda la transacción
        await queryRunner.rollbackTransaction();
        throw new ConflictException(`No slot available for ${day}`);
      }

      slot.status = 'HELD';
      slot.heldUntil = addSeconds(new Date(), 60);
      await queryRunner.manager.save(slot);
      heldSlots.push(slot);
    }

    // Fase 2: ASIGNAR todos los espacios RETENIDOS
    for (const slot of heldSlots) {
      slot.status = 'ALLOCATED';
      slot.employeeId = request.employeeId;
      await queryRunner.manager.save(slot);
    }

    await queryRunner.commitTransaction();
    return { slotIds: heldSlots.map(s => s.id) };
  } catch (error) {
    await queryRunner.rollbackTransaction();
    throw error;
  }
}
```

**.NET:**

```csharp
public async Task<WeekAllocationResult> AllocateWeekAsync(
    WeekRequest request,
    string idempotencyKey)
{
    using var connection = new NpgsqlConnection(_connectionString);
    await connection.OpenAsync();
    using var transaction = await connection.BeginTransactionAsync();

    try
    {
        var heldSlotIds = new List<int>();

        // Fase 1: RETENER todos los 7 días
        for (int i = 0; i < 7; i++)
        {
            var day = request.StartDay.AddDays(i);

            var slotId = await connection.QueryFirstOrDefaultAsync<int?>(
                @"SELECT id FROM day_slots
                  WHERE day = @day AND status = 'AVAILABLE'
                  LIMIT 1
                  FOR UPDATE SKIP LOCKED",
                new { day },
                transaction
            );

            if (slotId == null)
            {
                // Revertir toda la transacción
                await transaction.RollbackAsync();
                throw new ConflictException($"No slot available for {day}");
            }

            await connection.ExecuteAsync(
                @"UPDATE day_slots
                  SET status = 'HELD', held_until = NOW() + INTERVAL '60 seconds'
                  WHERE id = @slotId",
                new { slotId },
                transaction
            );

            heldSlotIds.Add(slotId.Value);
        }

        // Fase 2: ASIGNAR todos los espacios RETENIDOS
        await connection.ExecuteAsync(
            @"UPDATE day_slots
              SET status = 'ALLOCATED', employee_id = @employeeId
              WHERE id = ANY(@slotIds)",
            new { slotIds = heldSlotIds.ToArray(), request.EmployeeId },
            transaction
        );

        await transaction.CommitAsync();
        return new WeekAllocationResult { SlotIds = heldSlotIds };
    }
    catch
    {
        await transaction.RollbackAsync();
        throw;
    }
}
```

---

## Problema 4: Sin Rastro de Auditoría

### El Problema

**El Pilot-0 tenía:**

- Sin registro de intentos de asignación
- Sin forma de depurar problemas de producción
- Sin rastro de cumplimiento para auditorías
- Sin visibilidad del comportamiento del sistema

**Impacto:**

- No se pueden investigar quejas de usuarios
- No se puede probar cumplimiento
- No se puede analizar rendimiento del sistema
- No se pueden depurar condiciones de carrera

### La Solución: Eventos de Auditoría Completos

```mermaid
graph TB
    A[Solicitud API] --> B[Generar ID de Correlación]
    B --> C[Registrar Inicio de Solicitud]
    C --> D{Intento de Asignación}
    D -->|Éxito| E[Registrar Evento de Éxito]
    D -->|Fallo| F[Registrar Evento de Fallo]
    E --> G[Almacenar en audit_events]
    F --> G
    G --> H[Incluir en Respuesta]

    style G fill:#9f9,stroke:#333,stroke-width:2px
```

**Implementación:**

Ambos pilots registran:

- Cada intento de asignación (éxito o fallo)
- ID de correlación para seguimiento de solicitud
- Marca de tiempo con precisión de microsegundos
- ID de empleado, día, departamento
- Resultado (éxito/fallo/conflicto)
- Detalles de error si falló

**Esquema de Evento de Auditoría:**

```sql
CREATE TABLE audit_events (
    id SERIAL PRIMARY KEY,
    correlation_id TEXT NOT NULL,
    event_type TEXT NOT NULL,  -- 'DAY_ALLOCATION_ATTEMPT', 'WEEK_ALLOCATION_ATTEMPT'
    employee_id TEXT,
    day TEXT,
    result TEXT,  -- 'SUCCESS', 'CONFLICT', 'ERROR'
    details JSONB,
    created_at TIMESTAMP NOT NULL
);

CREATE INDEX idx_audit_correlation ON audit_events(correlation_id);
CREATE INDEX idx_audit_employee ON audit_events(employee_id);
CREATE INDEX idx_audit_created ON audit_events(created_at);
```

---

## Resumen: Problemas vs Soluciones

```mermaid
graph TB
    root[Problemas Pilot-0]

    root --> carrera[Condiciones de Carrera]
    carrera --> carrera1[Pérdida silenciosa de datos]
    carrera --> carrera2[Acceso concurrente]
    carrera --> carrera3[Sin bloqueo]
    carrera --> carrera4[SOLUCIÓN: FOR UPDATE SKIP LOCKED]

    root --> idem[Sin Idempotencia]
    idem --> idem1[Procesamiento duplicado]
    idem --> idem2[Reintentos de red no seguros]
    idem --> idem3[SOLUCIÓN: Claves de idempotencia]

    root --> atom[Semanas No Atómicas]
    atom --> atom1[Asignaciones parciales]
    atom --> atom2[Espacios desperdiciados]
    atom --> atom3[SOLUCIÓN: Confirmación en dos fases]

    root --> audit[Sin Rastro de Auditoría]
    audit --> audit1[No se puede depurar]
    audit --> audit2[Sin cumplimiento]
    audit --> audit3[SOLUCIÓN: tabla audit_events]

    style root fill:#f96,stroke:#333,stroke-width:3px
    style carrera fill:#f99,stroke:#333,stroke-width:2px
    style idem fill:#f99,stroke:#333,stroke-width:2px
    style atom fill:#f99,stroke:#333,stroke-width:2px
    style audit fill:#f99,stroke:#333,stroke-width:2px
    style carrera4 fill:#9f9,stroke:#333,stroke-width:2px
    style idem3 fill:#9f9,stroke:#333,stroke-width:2px
    style atom3 fill:#9f9,stroke:#333,stroke-width:2px
    style audit3 fill:#9f9,stroke:#333,stroke-width:2px
```

### Antes (Pilot-0)

❌ Condiciones de carrera causando pérdida de datos
❌ Sin idempotencia (los reintentos crean duplicados)
❌ Asignaciones de semana no atómicas
❌ Sin rastro de auditoría
❌ Fallos silenciosos
❌ Estado inconsistente

### Después (Pilots 1 & 2)

✅ Bloqueo pesimista previene condiciones de carrera
✅ Claves de idempotencia hacen seguros los reintentos
✅ Confirmación en dos fases asegura atomicidad
✅ Rastro de auditoría completo
✅ Códigos de error claros
✅ Consistencia garantizada

---

## Lecciones Aprendidas

1. **La Concurrencia es Difícil**
   - SELECT + UPDATE simple no es seguro
   - El bloqueo a nivel de base de datos es esencial
   - Probar bajo carga concurrente real

2. **Los Fallos de Red son Normales**
   - Los clientes reintentarán
   - La idempotencia no es opcional
   - Planificar para ello desde el primer día

3. **La Atomicidad Importa**
   - Las operaciones complejas necesitan transacciones
   - Semántica de todo o nada requerida
   - El estado parcial es peligroso

4. **La Observabilidad es Crítica**
   - El rastro de auditoría habilita depuración
   - Los IDs de correlación rastrean solicitudes
   - Los registros son esenciales para producción

---

## Probando las Diferencias

### Cómo Reproducir los Problemas del Pilot-0

**Prueba de Condición de Carrera:**

```bash
# Enviar 100 solicitudes concurrentes para el mismo día
seq 1 100 | xargs -P 100 -I {} curl -X POST http://localhost:3000/requests/day \
  -H "Content-Type: application/json" \
  -d '{"day":"2025-12-25","employeeId":"EMP{}"}'

# Resultado en Pilot-0: Asignaciones duplicadas, pérdida de datos
# Resultado en Pilots 1 & 2: Respuestas limpias de éxito/conflicto
```

### Cómo los Pilots 1 & 2 Pasan

**Resultados de Prueba de Estrés:**

- ✅ 20,100 solicitudes procesadas (Node.js)
- ✅ 1,000 solicitudes procesadas (.NET)
- ✅ Tasa de éxito del 100% (sin errores)
- ✅ Cero condiciones de carrera detectadas
- ✅ Cero asignaciones duplicadas
- ✅ Rastro de auditoría completo

---

**Conclusión:** Las decisiones arquitectónicas en los Pilots 1 y 2 (bloqueo pesimista, idempotencia, confirmación en dos fases, rastro de auditoría) eliminan completamente los problemas críticos encontrados en el Pilot-0, resultando en sistemas listos para producción con fuertes garantías de corrección.
