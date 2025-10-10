# ADR-001: Usar Bloqueo Pesimista para Control de Concurrencia

**Estado:** ✅ Aceptado

**Fecha:** 2025-10-01

**Decisores:** Equipo de Arquitectura, Equipo de Desarrollo

**Historia Técnica:** El Piloto-0 sufrió condiciones de carrera que causaron pérdida de datos y asignaciones duplicadas cuando múltiples empleados solicitaban el mismo espacio de vacaciones simultáneamente.

---

## Contexto

En el Piloto-0, el sistema de asignación de vacaciones utilizaba control de concurrencia optimista (patrón leer-verificar-escribir):

```sql
-- Enfoque del Piloto-0 (FALLÓ)
BEGIN;
  SELECT id FROM day_slots WHERE day = '2025-12-25' AND status = 'AVAILABLE';
  -- Verificar en código de aplicación si existe el espacio
  UPDATE day_slots SET status = 'ALLOCATED', employee_id = 'EMP001' WHERE id = 42;
COMMIT;
```

**Problema:** Cuando 100 empleados solicitaron el último espacio simultáneamente:
- Las 100 consultas SELECT devolvieron el mismo espacio (id=42)
- Las 100 consultas UPDATE se ejecutaron
- La última escritura gana - 99 empleados perdieron silenciosamente sus asignaciones
- La base de datos mostraba solo 1 asignación, pero 100 empleados recibieron respuestas de éxito

**Impacto en el Negocio:**
- Pérdida silenciosa de datos
- Quejas y disputas de empleados
- RH incapaz de determinar quién realmente obtuvo el espacio
- Sin pista de auditoría de lo que salió mal

**Fuerzas en Juego:**
- **Alta concurrencia:** 1000+ empleados solicitan simultáneamente durante la ventana de apertura
- **Integridad de datos:** DEBE prevenir asignaciones duplicadas
- **Rendimiento:** Debe manejar 200+ req/s con latencia aceptable
- **Simplicidad:** La solución debe ser comprensible y mantenible

---

## Decisión

Usaremos **bloqueo pesimista con `FOR UPDATE SKIP LOCKED`** para todas las operaciones de asignación.

### Implementación

**Node.js (TypeORM + MySQL):**
```typescript
const slot = await queryRunner.manager
  .createQueryBuilder(DaySlot, 'slot')
  .where('day = :day', { day })
  .andWhere('status = :status', { status: 'AVAILABLE' })
  .orderBy('slot_no', 'ASC')
  .setLock('pessimistic_write_or_fail')  // FOR UPDATE SKIP LOCKED
  .limit(1)
  .getOne();

if (!slot) {
  throw new ConflictException('No available slots');
}

slot.status = 'ALLOCATED';
slot.employeeId = employeeId;
await queryRunner.manager.save(slot);
```

**.NET (Dapper + PostgreSQL):**
```csharp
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

### Mecanismo Clave

```mermaid
sequenceDiagram
    participant E1 as Empleado 1
    participant E2 as Empleado 2
    participant DB as Base de Datos

    Note over E1,E2: Ambos solicitan el último espacio simultáneamente

    E1->>DB: BEGIN; SELECT FOR UPDATE SKIP LOCKED
    activate DB
    DB-->>E1: Bloqueo adquirido, slot_3 devuelto

    E2->>DB: BEGIN; SELECT FOR UPDATE SKIP LOCKED
    Note over DB: slot_3 bloqueado por E1, saltarlo
    DB-->>E2: No hay espacios sin bloquear disponibles

    E1->>DB: UPDATE slot_3; COMMIT
    deactivate DB
    DB-->>E1: Éxito

    E2->>DB: ROLLBACK
    DB-->>E2: 409 Conflicto

    Note over E1,E2: Resultado claro: 1 éxito, 1 conflicto
```

---

## Consecuencias

### Consecuencias Positivas

- ✅ **Elimina Condiciones de Carrera:** Físicamente imposible que dos transacciones adquieran el mismo espacio
- ✅ **Integridad de Datos Garantizada:** La base de datos asegura solo un ganador por espacio
- ✅ **Respuestas de Error Claras:** Los perdedores obtienen inmediatamente 409 Conflicto (no fallo silencioso)
- ✅ **Precisión de Pista de Auditoría:** Coincide exactamente con la realidad (sin asignaciones fantasma)
- ✅ **Fácil de Razonar:** El patrón Bloquear → Modificar → Desbloquear es bien entendido
- ✅ **Garantía a Nivel de Base de Datos:** No depende de la corrección de la lógica de aplicación

### Consecuencias Negativas

- ⚠️ **Contención Potencial:** Bajo carga extrema, muchas solicitudes pueden esperar por bloqueos
  - **Mitigación:** `SKIP LOCKED` previene bloqueo - los perdedores fallan rápido
- ⚠️ **Soporte de Base de Datos Requerido:** No todas las bases de datos soportan `FOR UPDATE SKIP LOCKED`
  - **Mitigación:** Tanto MySQL 8.0+ como PostgreSQL 9.5+ lo soportan (nuestros objetivos)
- ⚠️ **Transacción Requerida:** Debe envolver en transacción explícita
  - **Mitigación:** Ya usamos transacciones para atomicidad

### Consecuencias Neutrales

- 📊 **Impacto en Rendimiento:** Medido en pruebas:
  - Latencia P99: 47.9ms (Node.js), 1ms (.NET) - bien dentro de límites aceptables
  - Rendimiento: 200 req/s sostenido sin errores
- 📊 **Contención de Bloqueo Mínima:** `SKIP LOCKED` significa que las solicitudes no se bloquean entre sí

---

## Alternativas Consideradas

### Alternativa 1: Bloqueo Optimista (Números de Versión)

**Enfoque:**
```sql
UPDATE day_slots
SET status = 'ALLOCATED', employee_id = 'EMP001', version = version + 1
WHERE id = 42 AND version = 5;
-- Verificar filas afectadas, reintentar si es 0
```

**Pros:**
- Menor contención de bloqueo
- Mejor para escenarios de bajo conflicto
- Funciona con cualquier base de datos

**Contras:**
- Requiere lógica de reintento en aplicación
- Bajo alta contención, muchos reintentos = bajo rendimiento
- Manejo de errores complejo (¿cuándo rendirse?)
- La condición de carrera aún existe, solo se maneja de manera diferente

**Por qué se rechazó:** Durante la ventana de apertura, SABEMOS que habrá contención extrema (1000+ empleados para 3 espacios). El bloqueo optimista causaría reintentos excesivos y complejidad.

---

### Alternativa 2: Nivel de Aislamiento de Transacción Serializable

**Enfoque:**
```sql
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
BEGIN;
  SELECT ... WHERE status = 'AVAILABLE';
  UPDATE ... SET status = 'ALLOCATED';
COMMIT;
```

**Pros:**
- Garantiza ejecución serializable
- Sin bloqueo explícito en consultas

**Contras:**
- Nivel de aislamiento más alto = más restrictivo
- Impacto de rendimiento significativo
- Se necesitan más abortos/reintentos de transacción
- Excesivo para nuestro caso de uso

**Por qué se rechazó:** Demasiado pesado. Solo necesitamos prevenir acceso concurrente al mismo espacio, no serializar todas las transacciones.

---

### Alternativa 3: Semáforo a Nivel de Aplicación

**Enfoque:**
```typescript
const semaphore = new Semaphore(1); // Uno a la vez
await semaphore.acquire();
try {
  // Asignar espacio
} finally {
  semaphore.release();
}
```

**Pros:**
- Funciona con cualquier base de datos
- Controlado por aplicación

**Contras:**
- Solo funciona para instancia única de aplicación (no escalable)
- No funciona con múltiples instancias de API
- Bloqueos perdidos si la aplicación falla
- No aprovecha las garantías ACID de la base de datos

**Por qué se rechazó:** No adecuado para sistema distribuido. Ejecutamos múltiples instancias de API.

---

### Alternativa 4: Bloqueo Distribuido (Redis)

**Enfoque:**
```typescript
const lock = await redis.lock('slot-allocation', 1000);
try {
  // Asignar espacio
} finally {
  await lock.unlock();
}
```

**Pros:**
- Funciona a través de múltiples instancias de aplicación
- Control fino

**Contras:**
- Dependencia de infraestructura adicional (Redis)
- Modos de fallo más complejos (servicio de bloqueo caído)
- Más lento que bloqueo a nivel de base de datos
- Aún necesita transacción de base de datos para atomicidad
- Complejidad de confirmación de dos fases

**Por qué se rechazó:** Agrega complejidad y dependencia sin beneficio claro. La base de datos ya proporciona el bloqueo que necesitamos.

---

## Notas de Implementación

### Específicos de MySQL

- MySQL 8.0+ soporta `FOR UPDATE SKIP LOCKED`
- TypeORM: Usar `setLock('pessimistic_write_or_fail')`
- Requiere motor InnoDB (predeterminado en MySQL 8.0)

### Específicos de PostgreSQL

- PostgreSQL 9.5+ soporta `FOR UPDATE SKIP LOCKED`
- Usar `NOWAIT` en lugar de `SKIP LOCKED` si quieres error inmediato (no lo hacemos)
- Funciona con cualquier nivel de aislamiento de transacción

### Trampas Comunes Evitadas

1. ❌ No usar `FOR UPDATE` sin `SKIP LOCKED`
   - Causa que las solicitudes se bloqueen esperando el bloqueo
   - Puede llevar a interbloqueos

2. ❌ No olvidar la transacción
   - Bloqueo liberado inmediatamente sin transacción
   - La condición de carrera regresa

3. ❌ No bloquear más filas de las necesarias
   - Usar `LIMIT 1` para minimizar el alcance del bloqueo
   - Mejora la concurrencia

---

## Resultados de Validación

### Prueba: 100 Solicitudes Concurrentes para el Último Espacio

**Configuración:**
```bash
seq 1 100 | xargs -P 100 -I {} curl -X POST http://localhost:3000/requests/day \
  -H "Idempotency-Key: test-{}" \
  -d '{"day":"2025-12-25",...}'
```

**Resultados:**
- ✅ HTTP 200: 1 solicitud (exactamente un ganador)
- ✅ HTTP 409: 99 solicitudes (fallos claros)
- ✅ HTTP 500: 0 solicitudes (sin errores)
- ✅ Base de datos: Exactamente 1 asignación
- ✅ Pista de auditoría: 100 eventos (1 ÉXITO, 99 CONFLICTO)

**Piloto-0 (para comparación):**
- ❌ HTTP 200: 100 solicitudes (todos pensaron que tuvieron éxito)
- ❌ Base de datos: 1 asignación (99 perdidos)
- ❌ Pista de auditoría: Ninguna

---

## Decisiones Relacionadas

- [ADR-002](002-implement-idempotency-pattern.md) - Idempotencia para reintentos seguros
- [ADR-003](003-two-phase-commit-for-weeks.md) - Confirmación de dos fases usa el mismo bloqueo
- [ADR-004](004-complete-audit-trail.md) - Pista de auditoría registra resultados de bloqueo

---

## Referencias

- [Documentación de PostgreSQL: Bloqueo de Filas](https://www.postgresql.org/docs/current/explicit-locking.html#LOCKING-ROWS)
- [Documentación de MySQL: Lecturas con Bloqueo](https://dev.mysql.com/doc/refman/8.0/en/innodb-locking-reads.html)
- [Investigación de SKIP LOCKED y FOR UPDATE](https://www.2ndquadrant.com/en/blog/what-is-select-skip-locked-for-in-postgresql-9-5/)
- [Análisis de Problemas del Piloto-0](../architecture/PILOT0_PROBLEMS.md#problem-1-race-conditions)
