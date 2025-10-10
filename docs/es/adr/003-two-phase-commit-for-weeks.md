# ADR-003: Usar Confirmación de Dos Fases para Asignaciones de Semana

**Estado:** ✅ Aceptado

**Fecha:** 2025-10-01

**Decisores:** Equipo de Arquitectura, Equipo de Desarrollo

**Historia Técnica:** El Piloto-0 permitía asignaciones parciales de semana cuando algunos días no estaban disponibles, dejando a los empleados con semanas incompletas y violando reglas de negocio.

---

## Contexto

En el Piloto-0, las asignaciones de semana usaban un enfoque de bucle ingenuo:

```typescript
// Enfoque del Piloto-0 (FALLÓ)
async function allocateWeek(employeeId: string, days: string[]) {
  const allocated = [];

  for (const day of days) {
    const slot = await findAvailableSlot(day);
    if (slot) {
      await allocateSlot(slot.id, employeeId);
      allocated.push(slot);
    }
  }

  return { allocated }; // ¡Devuelve asignación PARCIAL!
}
```

**Escenario del Problema:**
```mermaid
sequenceDiagram
    participant E as Empleado
    participant API as Servidor API
    participant DB as Base de Datos

    Note over E: Solicitar semana: 23-27 Dic (Lun-Vie)

    E->>API: POST /requests/week
    activate API

    API->>DB: Asignar Lun 23 Dic
    DB-->>API: ✅ Éxito (slot_1)

    API->>DB: Asignar Mar 24 Dic
    DB-->>API: ✅ Éxito (slot_2)

    API->>DB: Asignar Mié 25 Dic
    DB-->>API: ❌ No hay espacios disponibles

    Note over API: ¿Y ahora qué? ¡Asignación parcial!
    API->>DB: Mantener Lun y Mar asignados
    API-->>E: 200 OK {allocated: [Lun, Mar]}
    deactivate API

    Note over E,DB: Empleado tiene 2/5 días<br/>Semana incompleta<br/>No puede tomar vacaciones
```

**Impacto en el Negocio:**
- El empleado no puede realmente tomar vacaciones (necesita semana completa)
- Ocupa 2 espacios innecesariamente (bloqueando otros empleados)
- No hay forma de "deshacer" asignación parcial
- RH debe limpiar manualmente la base de datos
- Seguimiento de cuotas se vuelve inconsistente

**Regla de Negocio Violada:**
> "Una asignación de semana DEBE tener éxito completamente (los 5 días) o fallar completamente (0 días). No se permiten asignaciones parciales."

**Fuerzas en Juego:**
- **Atomicidad:** Requisito de todo o nada para asignaciones de 5 días
- **Concurrencia:** Múltiples empleados solicitando la misma semana simultáneamente
- **Consistencia de datos:** La base de datos siempre debe reflejar un estado válido
- **Claridad del usuario:** Éxito/fallo claro, sin estados parciales ambiguos
- **Complejidad de rollback:** ¿Cómo deshacer asignaciones parciales eficientemente?

---

## Decisión

Usaremos un **patrón de confirmación de dos fases con transición de estado HELD → ALLOCATED** para asignaciones atómicas de semana.

### Implementación

**Fase 1: Reservar (HELD)**
```typescript
// Bloquear los 5 espacios atómicamente, marcar como HELD
const queryRunner = this.connection.createQueryRunner();
await queryRunner.startTransaction();

const heldSlots = [];

for (const day of days) {
  const slot = await queryRunner.manager
    .createQueryBuilder(DaySlot, 'slot')
    .where('day = :day', { day })
    .andWhere('status = :status', { status: 'AVAILABLE' })
    .setLock('pessimistic_write_or_fail')
    .limit(1)
    .getOne();

  if (!slot) {
    // Revertir todos los espacios HELD
    await queryRunner.rollbackTransaction();
    throw new ConflictException(`No slots available for ${day}`);
  }

  slot.status = 'HELD'; // Estado temporal
  slot.employeeId = employeeId;
  slot.heldUntil = new Date(Date.now() + 60000); // Timeout de 1 minuto
  await queryRunner.manager.save(slot);

  heldSlots.push(slot);
}
```

**Fase 2: Confirmar (ALLOCATED)**
```typescript
// Los 5 espacios retenidos con éxito, ahora confirmar
for (const slot of heldSlots) {
  slot.status = 'ALLOCATED';
  slot.heldUntil = null;
  await queryRunner.manager.save(slot);
}

await queryRunner.commitTransaction();
return { slotIds: heldSlots.map(s => s.id) };
```

**Esquema de Base de Datos:**
```sql
CREATE TABLE day_slots (
    id INT AUTO_INCREMENT PRIMARY KEY,
    day DATE NOT NULL,
    slot_no INT NOT NULL,
    dept_id CHAR(36) NOT NULL,
    employee_id CHAR(36),
    status ENUM('AVAILABLE', 'HELD', 'ALLOCATED') DEFAULT 'AVAILABLE',
    held_until TIMESTAMP NULL,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,

    UNIQUE KEY unique_allocation (day, dept_id, employee_id, status),
    INDEX idx_held_cleanup (status, held_until)
);
```

**.NET Implementación:**
```csharp
[HttpPost("requests/week")]
public async Task<IActionResult> RequestWeek(
    [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
    [FromBody] WeekRequestDto dto)
{
    using var connection = _dbFactory.CreateConnection();
    await connection.OpenAsync();
    using var transaction = await connection.BeginTransactionAsync();

    try
    {
        var heldSlotIds = new List<int>();

        // Fase 1: RETENER todos los espacios
        foreach (var day in dto.Days)
        {
            var slotId = await connection.QueryFirstOrDefaultAsync<int?>(
                @"SELECT id FROM day_slots
                  WHERE day = @day AND status = 'AVAILABLE'
                  ORDER BY slot_no
                  LIMIT 1
                  FOR UPDATE SKIP LOCKED",
                new { day },
                transaction
            );

            if (slotId == null)
            {
                // Revertir toda la transacción
                await transaction.RollbackAsync();
                return Conflict(new { error = $"No slots available for {day}" });
            }

            await connection.ExecuteAsync(
                @"UPDATE day_slots
                  SET status = 'HELD',
                      employee_id = @employeeId,
                      held_until = @heldUntil
                  WHERE id = @slotId",
                new
                {
                    slotId,
                    employeeId = dto.EmployeeId,
                    heldUntil = DateTime.UtcNow.AddMinutes(1)
                },
                transaction
            );

            heldSlotIds.Add(slotId.Value);
        }

        // Fase 2: ASIGNAR todos los espacios HELD
        await connection.ExecuteAsync(
            @"UPDATE day_slots
              SET status = 'ALLOCATED', held_until = NULL
              WHERE id = ANY(@slotIds)",
            new { slotIds = heldSlotIds.ToArray() },
            transaction
        );

        await transaction.CommitAsync();
        return Ok(new { slotIds = heldSlotIds });
    }
    catch
    {
        await transaction.RollbackAsync();
        throw;
    }
}
```

### Máquina de Estados

```mermaid
stateDiagram-v2
    [*] --> AVAILABLE: Espacio creado
    AVAILABLE --> HELD: Fase 1: Reservar
    HELD --> ALLOCATED: Fase 2: Confirmar (éxito)
    HELD --> AVAILABLE: Rollback (fallo)<br/>o Timeout (1 min)
    ALLOCATED --> [*]: Empleado toma vacaciones

    note right of HELD
        Estado temporal
        Auto-revierte después de 1 minuto
        Previene otras asignaciones
    end note
```

### Mecanismo Clave

```mermaid
sequenceDiagram
    participant E as Empleado
    participant API as Servidor API
    participant DB as Base de Datos

    Note over E: Solicitar semana: 23-27 Dic

    E->>API: POST /requests/week
    activate API

    API->>DB: BEGIN TRANSACTION

    loop Por cada día (Lun-Vie)
        API->>DB: SELECT FOR UPDATE SKIP LOCKED
        alt Espacio disponible
            DB-->>API: slot_N
            API->>DB: UPDATE status='HELD'
        else Sin espacio
            API->>DB: ROLLBACK
            API-->>E: 409 Conflicto
            deactivate API
        end
    end

    Note over API,DB: Los 5 espacios HELD con éxito

    loop Por cada espacio HELD
        API->>DB: UPDATE status='ALLOCATED'
    end

    API->>DB: COMMIT
    DB-->>API: Éxito
    API-->>E: 200 OK {slotIds: [1,2,3,4,5]}
    deactivate API

    Note over E,DB: Asignación atómica:<br/>Los 5 días o nada
```

---

## Consecuencias

### Consecuencias Positivas

- ✅ **Asignación Atómica:** Los 5 días tienen éxito o los 5 fallan (sin estado parcial)
- ✅ **Aplicación de Regla de Negocio:** Imposible violar regla "semana completa o nada"
- ✅ **Resultados Claros:** El empleado obtiene éxito o fallo definitivo
- ✅ **Consistencia de Base de Datos:** Sin asignaciones parciales huérfanas que limpiar
- ✅ **Limpieza Automática:** Espacios HELD revierten automáticamente después de timeout de 1 minuto
- ✅ **Previene Interbloqueos:** SKIP LOCKED asegura que intentos fallidos no bloqueen a otros

### Consecuencias Negativas

- ⚠️ **Complejidad:** Lógica de dos fases más compleja que un solo UPDATE
  - **Mitigación:** Encapsulado en capa de servicio, oculto de controladores
- ⚠️ **Gestión de Timeout:** Necesita trabajo en segundo plano para limpiar espacios HELD expirados
  - **Mitigación:** Consulta programada simple ejecuta cada minuto
- ⚠️ **Duración de Bloqueo:** Mantiene bloqueos ligeramente más tiempo que asignación de un solo día
  - **Mitigación:** Impacto medido insignificante (transacción < 100ms)

### Consecuencias Neutrales

- 📊 **Impacto en Rendimiento:** Medido en pruebas:
  - Asignación de semana: ~50ms (Node.js), ~2ms (.NET)
  - Solo 2-3x más lento que asignación de un solo día
  - Aún bien dentro de límites aceptables (P99 < 100ms)
- 📊 **Almacenamiento:** Agrega enum `status` + columna de timestamp `held_until`

---

## Alternativas Consideradas

### Alternativa 1: Verificar-Luego-Asignar

**Enfoque:**
```typescript
// Verificar todos los días primero
for (const day of days) {
  const available = await countAvailableSlots(day);
  if (available === 0) {
    throw new ConflictException();
  }
}

// Si todos disponibles, asignar
for (const day of days) {
  await allocateSlot(day, employeeId);
}
```

**Pros:**
- Lógica simple
- No se necesita estado especial

**Contras:**
- **Condición de carrera:** Los espacios podrían quedar no disponibles entre verificación y asignación
- No atómico: Otro empleado podría tomar espacio durante bucle de asignación
- Falsos positivos: Verificación pasa, pero asignación falla

**Por qué se rechazó:** El patrón verificar-luego-actuar es fundamentalmente propenso a carreras en sistemas concurrentes. El estado HELD proporciona atomicidad verdadera.

---

### Alternativa 2: Bloqueo Pesimista Todo Por Adelantado

**Enfoque:**
```sql
SELECT * FROM day_slots
WHERE day IN ('2025-12-23', '2025-12-24', ..., '2025-12-27')
  AND status = 'AVAILABLE'
FOR UPDATE;
```

**Pros:**
- Bloquea todas las filas inmediatamente
- Previene modificaciones concurrentes

**Contras:**
- Bloquea MÁS filas de las necesarias (todos los espacios AVAILABLE para esos días, no solo 5)
- Alta contención de bloqueo (bloquea otros empleados solicitando esos días)
- No puede usar SKIP LOCKED (necesita 5 espacios específicos por empleado)
- Riesgo de interbloqueo si múltiples empleados solicitan semanas superpuestas

**Por qué se rechazó:** El sobre-bloqueo causa contención innecesaria. El estado HELD permite bloqueo de grano fino.

---

### Alternativa 3: Asignar Luego Revertir en Fallo

**Enfoque:**
```typescript
const allocated = [];
for (const day of days) {
  const slot = await allocateSlot(day); // Marcar ALLOCATED inmediatamente
  allocated.push(slot);
}

// Si algún día falló, revertir
if (allocated.length < 5) {
  for (const slot of allocated) {
    await deallocateSlot(slot.id); // Volver a AVAILABLE
  }
}
```

**Pros:**
- Máquina de estados simple (AVAILABLE ↔ ALLOCATED)
- Sin estado HELD temporal

**Contras:**
- Espacios asignados brevemente visibles para consultas de auditoría (engañoso)
- Rollback podría fallar (error de red, caída de DB) → asignaciones huérfanas
- Condición de carrera: Otra consulta podría ver asignación parcial antes del rollback
- Métricas muestran conteos de asignación incorrectos durante transacción

**Por qué se rechazó:** Viola principio de "siempre consistente". La base de datos nunca debe mostrar estados intermedios inválidos.

---

### Alternativa 4: Patrón Saga con Transacciones Compensatorias

**Enfoque:**
```typescript
const saga = new Saga();
saga.addStep({
  do: () => allocateSlot(day1),
  undo: () => deallocateSlot(day1),
});
saga.addStep({
  do: () => allocateSlot(day2),
  undo: () => deallocateSlot(day2),
});
// ... etc

await saga.execute();
```

**Pros:**
- Patrón de transacción distribuida estándar de la industria
- Lógica de compensación flexible

**Contras:**
- Excesivo para operaciones de una sola base de datos
- Transacciones compensatorias podrían fallar (requiere lógica de reintento)
- Más complejo de lo necesario
- Frameworks Saga agregan dependencias

**Por qué se rechazó:** Confirmación de dos fases con estado HELD logra la misma atomicidad con implementación más simple.

---

## Notas de Implementación

### Limpieza Automática de Espacios HELD

**MySQL (Planificador de Eventos):**
```sql
CREATE EVENT cleanup_held_slots
ON SCHEDULE EVERY 1 MINUTE
DO
  UPDATE day_slots
  SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
  WHERE status = 'HELD' AND held_until < NOW();
```

**PostgreSQL (pg_cron):**
```sql
SELECT cron.schedule(
  'cleanup-held-slots',
  '* * * * *', -- Cada minuto
  $$UPDATE day_slots
    SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
    WHERE status = 'HELD' AND held_until < NOW()$$
);
```

**Limpieza a Nivel de Aplicación (si planificador DB no disponible):**
```typescript
// Ejecutar cada 30 segundos
setInterval(async () => {
  await this.connection.query(`
    UPDATE day_slots
    SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
    WHERE status = 'HELD' AND held_until < NOW()
  `);
}, 30000);
```

### Monitoreo de Espacios HELD

**Métricas Prometheus:**
```typescript
// Rastrear conteo de espacios HELD
gauge_held_slots.set(
  await this.repository.count({ where: { status: 'HELD' } })
);

// Alertar si espacios HELD exceden umbral (indica transacciones atascadas)
// Regla de alerta Prometheus:
- alert: TooManyHeldSlots
  expr: gauge_held_slots > 100
  for: 5m
  annotations:
    summary: "Más de 100 espacios atascados en estado HELD"
```

### Trampas Comunes Evitadas

1. ❌ No olvidar timeout en estado HELD
   - Transacciones caídas dejan espacios HELD para siempre
   - **Solución:** Siempre establecer `held_until` con expiración de 1 minuto

2. ❌ No permitir que espacios HELD se consulten como "asignados"
   - Consultas de auditoría podrían mostrar datos incorrectos
   - **Solución:** WHERE status = 'ALLOCATED' (excluir HELD)

3. ❌ No usar timeouts de transacción largos
   - Mantiene bloqueos de base de datos más tiempo del necesario
   - **Solución:** Mantener transacción bajo 100ms

4. ❌ No olvidar idempotencia para solicitudes de semana
   - Reintento podría crear semanas duplicadas
   - **Solución:** Usar clave de idempotencia (ver ADR-002)

---

## Resultados de Validación

### Prueba: Asignación de Semana Exitosa

**Configuración:**
```bash
curl -X POST http://localhost:3000/requests/week \
  -H "Idempotency-Key: week-test-success" \
  -H "Content-Type: application/json" \
  -d '{
    "days": ["2025-12-23", "2025-12-24", "2025-12-25", "2025-12-26", "2025-12-27"],
    "employeeId": "EMP001",
    "deptId": "dept-test"
  }'
```

**Resultados:**
- ✅ HTTP 200 OK
- ✅ Respuesta: `{"slotIds": [1, 2, 3, 4, 5]}`
- ✅ Base de datos: 5 espacios ALLOCATED para EMP001
- ✅ Base de datos: 0 espacios en estado HELD (todos confirmados)
- ✅ Duración de transacción: 47ms

### Prueba: Asignación de Semana Fallida (Día 3 No Disponible)

**Configuración:**
```bash
# Pre-asignar 25 Dic a otro empleado
curl -X POST http://localhost:3000/requests/day \
  -H "Idempotency-Key: block-dec25" \
  -d '{"day": "2025-12-25", "employeeId": "EMP999", ...}'

# Intentar asignar semana incluyendo 25 Dic
curl -X POST http://localhost:3000/requests/week \
  -H "Idempotency-Key: week-test-failure" \
  -d '{
    "days": ["2025-12-23", "2025-12-24", "2025-12-25", "2025-12-26", "2025-12-27"],
    "employeeId": "EMP001",
    ...
  }'
```

**Resultados:**
- ✅ HTTP 409 Conflicto
- ✅ Respuesta: `{"error": "No slots available for 2025-12-25"}`
- ✅ Base de datos: 0 espacios asignados para EMP001 (rollback atómico)
- ✅ Base de datos: 0 espacios en estado HELD (transacción revertida)
- ✅ Base de datos: 23, 24, 26, 27 Dic permanecen AVAILABLE (no bloqueados)

**Piloto-0 (para comparación):**
- ❌ HTTP 200 OK (éxito engañoso)
- ❌ Respuesta: `{"allocated": ["2025-12-23", "2025-12-24"]}`
- ❌ Base de datos: 2 espacios parciales asignados (huérfanos)
- ❌ Empleado no puede tomar vacaciones (necesita semana completa)

### Prueba: Solicitudes Concurrentes de Semana (Última Semana)

**Configuración:**
```bash
# 10 empleados solicitan la última semana disponible simultáneamente
seq 1 10 | xargs -P 10 -I {} curl -X POST http://localhost:3000/requests/week \
  -H "Idempotency-Key: concurrent-week-{}" \
  -d '{
    "days": ["2025-12-23", ..., "2025-12-27"],
    "employeeId": "EMP00{}",
    ...
  }'
```

**Resultados:**
- ✅ HTTP 200: 1 solicitud (un ganador)
- ✅ HTTP 409: 9 solicitudes (fallos claros)
- ✅ Base de datos: Exactamente 5 espacios ALLOCATED (una semana completa)
- ✅ Base de datos: 0 espacios en estado HELD después de completar
- ✅ Todos los 9 perdedores pueden reintentar inmediatamente (sin bloqueos atascados)

---

## Decisiones Relacionadas

- [ADR-001](001-use-pessimistic-locking.md) - Usa el mismo mecanismo de bloqueo (FOR UPDATE SKIP LOCKED)
- [ADR-002](002-implement-idempotency-pattern.md) - Solicitudes de semana también requieren idempotencia
- [ADR-004](004-complete-audit-trail.md) - Pista de auditoría registra transiciones HELD → ALLOCATED

---

## Referencias

- [Protocolo de Confirmación de Dos Fases](https://en.wikipedia.org/wiki/Two-phase_commit_protocol)
- [Patrón Saga vs. Confirmación de Dos Fases](https://microservices.io/patterns/data/saga.html)
- [MySQL: Aislamiento de Transacciones](https://dev.mysql.com/doc/refman/8.0/en/innodb-transaction-isolation-levels.html)
- [Análisis de Problemas del Piloto-0](../architecture/PILOT0_PROBLEMS.md#problem-3-non-atomic-week-allocations)
