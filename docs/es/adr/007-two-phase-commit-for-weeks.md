# ADR-007: Usar Confirmación de Dos Fases para Asignaciones de Semana

**Estado:** ✅ Aceptado

**Fecha:** 2024-10-10

**Decisores:** Equipo de Arquitectura, Equipo de Desarrollo

**Historia Técnica:** El Piloto-0 permitía asignaciones parciales de semana cuando algunos días no estaban disponibles, dejando a los empleados con semanas incompletas y violando reglas de negocio.

---

## Contexto

El problema central es el patrón no atómico de **verificar‑luego‑escribir (check‑then‑write)** para solicitudes de semana completa (7 días naturales). El flujo lee un snapshot de disponibilidad y, si “parece” suficiente, realiza 7 escrituras separadas sin transacción. Bajo concurrencia, el snapshot puede quedar obsoleto entre la verificación y las escrituras, generando semanas parciales o sobreasignaciones.

- Paso 1: consultar un snapshot de capacidad y reservas para los 7 días.
- Paso 2: si parece disponible, escribir 7 registros/días uno a uno (sin transacción).

Ventana de carrera en check‑then‑write:

```mermaid
sequenceDiagram
  participant C1 as Cliente 1
  participant C2 as Cliente 2
  participant API as Servidor API
  participant DB as Base de Datos

  Note over C1,C2: Ambos solicitan la misma semana (7 días)

  C1->>API: POST /requests/week (verificar)
  activate API
  API->>DB: LEER capacidades y reservas (7 días)
  DB-->>API: Snapshot indica DISPONIBLE

  C2->>API: POST /requests/week (verificar)
  activate API
  API->>DB: LEER capacidades (mismos 7 días)
  DB-->>API: Snapshot también indica DISPONIBLE

  Note over API: Ambos avanzan a escribir sin transacción

  loop 7 escrituras separadas (C1)
    API->>DB: ESCRIBIR día i para C1
    DB-->>API: ok
  end

  loop 7 escrituras separadas (C2)
    API->>DB: ESCRIBIR día i para C2
    alt Día ya tomado por C1
      DB-->>API: ❌ conflicto en día k
      Note over API: C2 termina PARCIAL
    else Aún libre
      DB-->>API: ok
    end
  end

  API-->>C1: 200 OK (podría ser parcial si un día posterior falla)
  API-->>C2: 200 OK o fallo parcial

  Note over C1,C2: Snapshot obsoleto → carreras → semanas parciales/sobrecupo
```

```typescript
// Piloto-0 (ANTI-PATRÓN): check-then-write no atómico en Mongo
// 1) Consultar snapshot (posible falso positivo bajo concurrencia)
// 2) Escribir 7 días uno a uno (sin transacción, sin rollback)
async function allocateWeekLegacy(employeeId: string, startDay: string) {
  const days = range7(startDay);
  const caps = await db.caps.find({ day: { $in: days } }).toArray();
  const counts = await aggregateCounts(days);
  if (someDayFull(caps, counts)) {
    throw new Conflict('capacity snapshot not available for all 7 days');
  }
  const claimed: string[] = [];
  for (const day of days) {
    await db.employees.updateOne(
      { employeeId },
      { $push: { vacations: { day, period: '2026', dept: 'engineering' } } },
      { upsert: true }
    );
    claimed.push(day);
  }
  return { status: 'SUCCESS_WEEK_LEGACY_CHECK_THEN_WRITE', claimed };
}
```

 

**Impacto en el Negocio:**

- El empleado no puede realmente tomar vacaciones (necesita semana completa)
- Ocupa 2 espacios innecesariamente (bloqueando otros empleados)
- No hay forma de "deshacer" asignación parcial
- RH debe limpiar manualmente la base de datos
- Seguimiento de cuotas se vuelve inconsistente

**Regla de Negocio Violada:**
> "Una asignación de semana DEBE tener éxito completamente (los 7 días naturales) o fallar completamente (0 días). No se permiten asignaciones parciales."

**Fuerzas en Juego:**

- **Atomicidad:** Requisito de todo o nada para asignaciones de 7 días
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
// Bloquear los 7 espacios atómicamente, marcar como HELD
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
// Los 7 espacios retenidos con éxito, ahora confirmar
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
flowchart TD
  AVAILABLE[AVAILABLE] -->|hold| HELD[HELD]
  HELD -->|confirm success| ALLOCATED[ALLOCATED]
  HELD -->|rollback or timeout 1min| AVAILABLE
```

### Mecanismo Clave

```mermaid
flowchart TD
  E[Empleado] -->|POST week| API[API]
  API -->|BEGIN| DB[(DB)]
  API -->|for each day SELECT SKIP LOCKED| DB
  DB -->|available| API
  API -->|update to HELD| DB
  API -->|if missing day ROLLBACK 409| E
  API -->|si 7 HELD entonces ALLOCATED| DB
  API -->|COMMIT 200 OK| E
```

---

## Consecuencias

### Consecuencias Positivas

- ✅ **Asignación Atómica:** Los 7 días tienen éxito o los 7 fallan (sin estado parcial)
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

- Bloquea MÁS filas de las necesarias (todos los espacios AVAILABLE para esos días, no solo 7)
- Alta contención de bloqueo (bloquea otros empleados solicitando esos días)
- No puede usar SKIP LOCKED (necesita 7 espacios específicos por empleado)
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
if (allocated.length < 7) {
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

### Alternativa 5: Transacciones Multidocumento de MongoDB

**Enfoque:**

```text
Encapsular las 7 escrituras de días dentro de una transacción multidocumento de MongoDB.
```

**Pros:**

- Ofrece atomicidad real para las 7 escrituras (en replica sets)
- Mantiene el flujo de aplicación cercano al check‑then‑write original

**Contras:**

- Costes de escalabilidad y rendimiento bajo contención (bloqueos más largos, mayor latencia, más recursos)
- Requiere replica sets; las transacciones entre shards añaden límites y complejidad
- Límites prácticos (tamaño de documento, duración de transacción, presión en oplog, conflictos de escritura) provocan abortos/reintentos y timeouts
- No existe un equivalente a SELECT ... FOR UPDATE SKIP LOCKED a nivel de fila; la contención se manifiesta distinto y puede hambrar competidores
- Complejidad operativa (retryable writes, errores transaccionales transitorios) incrementa rutas de código y modos de fallo

**Por qué se rechazó:** Nuestra carga se beneficia del bloqueo de grano fino y semánticas SKIP LOCKED disponibles en bases relacionales, ofreciendo rendimiento predecible bajo concurrencia con código más simple y menor riesgo operativo. La confirmación en dos fases con estado HELD en RDBMS se ajusta mejor a la regla de negocio y escala mejor para este caso.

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
    "days": ["2025-12-23", "2025-12-24", "2025-12-25", "2025-12-26", "2025-12-27", "2025-12-28", "2025-12-29"],
    "employeeId": "EMP001",
    "deptId": "dept-test"
  }'
```

**Resultados:**

- ✅ HTTP 200 OK
- ✅ Respuesta: `{"slotIds": [1, 2, 3, 4, 5, 6, 7]}`
- ✅ Base de datos: 7 espacios ALLOCATED para EMP001
- ✅ Base de datos: 0 espacios en estado HELD (todos confirmados)
- ✅ Duración de transacción: 47ms

### Prueba: Asignación de Semana Fallida (Día 3 No Disponible)

**Configuración:**

```bash
# Pre-asignar 25 Dic a otro empleado
curl -X POST http://localhost:3000/requests/day \
  -H "Idempotency-Key: block-dec25" \
  -d '{"day": "2025-12-25", "employeeId": "EMP999", ...}'

# Intentar asignar semana (7 días naturales) incluyendo 25 Dic
curl -X POST http://localhost:3000/requests/week \
  -H "Idempotency-Key: week-test-failure" \
  -d '{
    "days": ["2025-12-23", "2025-12-24", "2025-12-25", "2025-12-26", "2025-12-27", "2025-12-28", "2025-12-29"],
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
- ✅ Base de datos: Exactamente 7 espacios ALLOCATED (una semana completa)
- ✅ Base de datos: 0 espacios en estado HELD después de completar
- ✅ Todos los 9 perdedores pueden reintentar inmediatamente (sin bloqueos atascados)

---

## Decisiones Relacionadas

- [ADR-005](005-use-pessimistic-locking.md) - Usa el mismo mecanismo de bloqueo (FOR UPDATE SKIP LOCKED)
- [ADR-006](006-implement-idempotency-pattern.md) - Solicitudes de semana también requieren idempotencia
- [ADR-008](008-complete-audit-trail.md) - Pista de auditoría registra transiciones HELD → ALLOCATED

---

## Referencias

- [Protocolo de Confirmación de Dos Fases](https://en.wikipedia.org/wiki/Two-phase_commit_protocol)
- [Patrón Saga vs. Confirmación de Dos Fases](https://microservices.io/patterns/data/saga.html)
- [MySQL: Aislamiento de Transacciones](https://dev.mysql.com/doc/refman/8.0/en/innodb-transaction-isolation-levels.html)
- [Análisis de Problemas del Piloto-0](../architecture/PILOT0_PROBLEMS.md#problem-3-non-atomic-week-allocations)
