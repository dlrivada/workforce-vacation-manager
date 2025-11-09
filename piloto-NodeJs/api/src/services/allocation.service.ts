import AppDataSource from '../data-source.js';
import { DaySlot, SlotStatus } from '../entities/day-slot.entity.js';
import { IdempotencyKey } from '../entities/idempotency-key.entity.js';
import { AuditService } from './audit.service.js';

/**
 * EN: Request structure for allocating a single vacation day
 * ES: Estructura de solicitud para asignar un único día de vacaciones
 */
export type AllocateDayRequest = {
  periodId: Buffer;
  deptId: Buffer;
  day: string;
  employeeId: Buffer;
  idemKey?: string;
  traceId: string;
  requestId: string;
};

/**
 * EN: Result of a day allocation attempt
 * ES: Resultado de un intento de asignación de día
 */
export type AllocateDayResult = {
  status: 'SUCCESS' | 'FULL';
  day: string;
  slotId?: string | number;
};

/**
 * EN: Request structure for allocating a full week (7 consecutive days)
 * ES: Estructura de solicitud para asignar una semana completa (7 días consecutivos)
 */
export type AllocateWeekRequest = {
  periodId: Buffer;
  deptId: Buffer;
  employeeId: Buffer;
  startDay: string;
  traceId: string;
  requestId: string;
};

/**
 * EN: Result of a week allocation attempt
 * ES: Resultado de un intento de asignación de semana
 */
export type AllocateWeekResult = {
  status: 'SUCCESS' | 'FULL';
  startDay: string;
  slots?: Array<{ day: string; slotId: string | number }>;
};

/**
 * EN: Generate array of 7 consecutive date strings starting from a given date
 * ES: Generar array de 7 strings de fecha consecutivos comenzando desde una fecha dada
 */
function weekDays(start: string): string[] {
  const base = new Date(start + 'T00:00:00Z');
  const out: string[] = [];
  for (let i = 0; i < 7; i++) {
    const d = new Date(base);
    d.setUTCDate(base.getUTCDate() + i);
    out.push(d.toISOString().slice(0, 10));
  }
  return out.sort();
}

/**
 * EN: Core service for handling vacation slot allocations with concurrency control
 * ES: Servicio core para manejar asignaciones de slots de vacaciones con control de concurrencia
 */
export class AllocationService {
  /**
   * EN: Allocates a single vacation day to an employee
   * EN: This operation is atomic and prevents race conditions using database-level locking
   * EN: If the same request is retried, the idempotency key ensures the same response
   *
   * ES: Asigna un único día de vacaciones a un empleado
   * ES: Esta operación es atómica y previene condiciones de carrera usando bloqueo a nivel de base de datos
   * ES: Si la misma solicitud se reintenta, la clave de idempotencia asegura la misma respuesta
   *
   * @param request - Allocation request containing period, department, employee, and day
   * @returns Promise resolving to SUCCESS if allocated, or FULL if no slots available
   */
  static async allocateDay(request: AllocateDayRequest): Promise<AllocateDayResult> {
    // EN: Create dedicated connection for this transaction to ensure isolation
    // ES: Crear conexión dedicada para esta transacción para asegurar aislamiento
    const r = AppDataSource.createQueryRunner();
    await r.connect();
    await r.startTransaction();

    try {
      // EN: Check if this exact request was already processed (idempotency)
      // EN: This prevents duplicate allocations if client retries due to network issues
      // ES: Verificar si esta solicitud exacta ya fue procesada (idempotencia)
      // ES: Esto previene asignaciones duplicadas si el cliente reintenta por problemas de red
      if (request.idemKey) {
        const idemRepo = r.manager.getRepository(IdempotencyKey);
        const hit = await idemRepo.findOne({ where: { scope: 'alloc-day', key: request.idemKey } });
        if (hit?.responseJson) {
          await r.rollbackTransaction();
          return hit.responseJson as AllocateDayResult;
        }
      }

      // EN: Record attempt in audit log for traceability and debugging
      // ES: Registrar intento en log de auditoría para trazabilidad y depuración
      await AuditService.audit(r, {
        traceId: request.traceId,
        requestId: request.requestId,
        type: 'allocation.attempt',
        periodId: request.periodId,
        deptId: request.deptId,
        day: request.day,
        data: { kind: 'day', employeeId: request.employeeId.toString('hex') },
        confidential: false,
      });

      // EN: Use row-level locking with COUNT validation to prevent race conditions
      // EN: Strategy: Lock ONE candidate slot first, THEN verify the allocation limit
      // EN: This ensures the count is checked AFTER the row is locked, preventing overshooting
      // ES: Usar bloqueo a nivel de fila con validación COUNT para prevenir condiciones de carrera
      // ES: Estrategia: Bloquear UN slot candidato primero, LUEGO verificar el límite de asignación
      // ES: Esto asegura que el conteo se verifique DESPUÉS de bloquear la fila, previniendo excesos

      // EN: Step 1: Find and lock ONE available slot atomically
      // ES: Paso 1: Encontrar y bloquear UN slot disponible atómicamente
      const candidateRows = await r.query(
        `SELECT id, period_id, dept_id, day
         FROM day_slots
         WHERE period_id = ? AND dept_id = ? AND day = ?
           AND (status = 'AVAILABLE' OR (status = 'HELD' AND held_until < NOW(3)))
         ORDER BY slot_no
         LIMIT 1
         FOR UPDATE SKIP LOCKED`,
        [request.periodId, request.deptId, request.day]
      );

      let rows: any[] = [];

      if (!candidateRows.length) {
        // EN: No available slots to lock
        // ES: No hay slots disponibles para bloquear
        rows = [];
      } else {
        // EN: Step 2: Verify allocation limit AFTER locking the candidate
        // EN: Count ALLOCATED slots (excluding the locked candidate which is still AVAILABLE/HELD)
        // ES: Paso 2: Verificar límite de asignación DESPUÉS de bloquear el candidato
        // ES: Contar slots ALLOCATED (excluyendo el candidato bloqueado que aún está AVAILABLE/HELD)
        const countRows = await r.query(
          `SELECT
             (SELECT COUNT(*) FROM day_slots WHERE period_id = ? AND dept_id = ? AND day = ? AND status = 'ALLOCATED') as allocated_count,
             (SELECT COUNT(*) FROM day_slots WHERE period_id = ? AND dept_id = ? AND day = ?) as max_slots`,
          [
            request.periodId, request.deptId, request.day,
            request.periodId, request.deptId, request.day
          ]
        );

        const allocatedCount = parseInt(countRows[0].allocated_count, 10);
        const maxSlots = parseInt(countRows[0].max_slots, 10);

        // EN: Only proceed with allocation if limit not exceeded
        // ES: Solo proceder con asignación si no se excedió el límite
        rows = allocatedCount < maxSlots ? candidateRows : [];
      }

      // EN: No available slots found for this day
      // ES: No se encontraron slots disponibles para este día
      if (!rows.length) {
        const payload: AllocateDayResult = { status: 'FULL', day: request.day };

        // EN: Save FULL result for idempotency (client can safely retry)
        // ES: Guardar resultado FULL para idempotencia (cliente puede reintentar de forma segura)
        if (request.idemKey) {
          const idemRepo = r.manager.getRepository(IdempotencyKey);
          await idemRepo.insert({
            scope: 'alloc-day',
            key: request.idemKey,
            responseJson: payload as any,
          });
        }

        await AuditService.audit(r, {
          traceId: request.traceId,
          requestId: request.requestId,
          periodId: request.periodId,
          deptId: request.deptId,
          day: request.day,
          type: 'allocation.result',
          data: payload,
          confidential: false,
        });

        await r.commitTransaction();
        return payload;
      }

      const slotId = rows[0].id;

      // EN: Mark slot as ALLOCATED (final state, cannot be changed)
      // EN: Re-check status in WHERE clause to prevent race conditions if lock was released
      // ES: Marcar slot como ALLOCATED (estado final, no puede cambiarse)
      // ES: Re-verificar estado en cláusula WHERE para prevenir condiciones de carrera si el bloqueo fue liberado
      const upd = await r.manager
        .createQueryBuilder()
        .update(DaySlot)
        .set({ status: SlotStatus.ALLOCATED, employeeId: request.employeeId, heldUntil: null })
        .where("id = :id AND (status = 'AVAILABLE' OR (status = 'HELD' AND held_until < NOW(3)))", {
          id: slotId,
        })
        .execute();

      // EN: If update affected 0 rows, another transaction grabbed this slot first
      // ES: Si la actualización afectó 0 filas, otra transacción tomó este slot primero
      if ((upd.affected ?? 0) !== 1) {
        await r.rollbackTransaction();
        return { status: 'FULL', day: request.day };
      }

      const payload: AllocateDayResult = { status: 'SUCCESS', day: request.day, slotId };
      const statusCode = payload.status === 'SUCCESS' ? 200 : 409;

      // EN: Save successful result for idempotency
      // ES: Guardar resultado exitoso para idempotencia
      if (request.idemKey) {
        const idemRepo = r.manager.getRepository(IdempotencyKey);
        await idemRepo.insert({
          scope: 'alloc-day',
          key: request.idemKey,
          statusCode,
          responseJson: payload as any,
          createdAt: new Date(),
        });
      }

      await AuditService.audit(r, {
        traceId: request.traceId,
        requestId: request.requestId,
        type: 'allocation.result',
        periodId: request.periodId,
        deptId: request.deptId,
        day: request.day,
        data: payload,
        confidential: false,
      });

      await r.commitTransaction();
      return payload;
    } catch (e) {
      await r.rollbackTransaction();
      throw e;
    } finally {
      await r.release();
    }
  }

  /**
   * EN: Allocates 7 consecutive vacation days (a full week) to an employee
   * EN: Uses two-phase commit: first mark all days as HELD, then convert to ALLOCATED
   * EN: If any day is unavailable, the entire week allocation fails atomically
   *
   * ES: Asigna 7 días consecutivos de vacaciones (una semana completa) a un empleado
   * ES: Usa commit en dos fases: primero marcar todos los días como HELD, luego convertir a ALLOCATED
   * ES: Si cualquier día no está disponible, toda la asignación de semana falla atómicamente
   *
   * @param request - Week allocation request containing start day and employee
   * @returns Promise resolving to SUCCESS with all 7 slot IDs, or FULL if week not available
   */
  static async allocateWeek(request: AllocateWeekRequest): Promise<AllocateWeekResult> {
    const days = weekDays(request.startDay);
    const r = AppDataSource.createQueryRunner();
    await r.connect();
    await r.startTransaction();

    try {
      await AuditService.audit(r, {
        traceId: request.traceId,
        requestId: request.requestId,
        type: 'allocation.attempt',
        periodId: request.periodId,
        deptId: request.deptId,
        day: days[0],
        data: { kind: 'week', days, employeeId: request.employeeId.toString('hex') },
        confidential: false,
      });

      // EN: Phase 1: Temporarily reserve all 7 days as HELD
      // EN: HELD status expires after 60 seconds as a safety mechanism
      // EN: This prevents partial week allocations if process crashes mid-way
      // ES: Fase 1: Reservar temporalmente los 7 días como HELD
      // ES: El estado HELD expira después de 60 segundos como mecanismo de seguridad
      // ES: Esto previene asignaciones de semana parciales si el proceso falla a mitad de camino
      const heldIds: number[] = [];
      for (const day of days) {
        const rows = await r.query(
          `SELECT id FROM day_slots
             WHERE period_id=? AND dept_id=? AND day=? AND
                   (status='AVAILABLE' OR (status='HELD' AND held_until < NOW(3)))
             ORDER BY slot_no
             LIMIT 1
             FOR UPDATE SKIP LOCKED`,
          [request.periodId, request.deptId, day]
        );

        // EN: If any single day is unavailable, rollback entire week
        // ES: Si cualquier día individual no está disponible, revertir semana completa
        if (!rows.length) {
          await r.rollbackTransaction();
          return { status: 'FULL', startDay: request.startDay };
        }

        const slotId = rows[0].id;

        // EN: Mark as HELD temporarily (60 second timeout)
        // ES: Marcar como HELD temporalmente (timeout de 60 segundos)
        const upd = await r.manager
          .createQueryBuilder()
          .update(DaySlot)
          .set({
            status: 'HELD',
            employeeId: request.employeeId,
            heldUntil: new Date(Date.now() + 60_000),
          })
          .where("id = :id AND (status='AVAILABLE' OR (status='HELD' AND heldUntil < NOW(3)))", {
            id: slotId,
          })
          .execute();

        if ((upd.affected ?? 0) !== 1) {
          await r.rollbackTransaction();
          return { status: 'FULL', startDay: request.startDay };
        }

        heldIds.push(slotId);
      }

      // EN: Phase 2: Convert all HELD slots to final ALLOCATED state atomically
      // EN: This ensures all 7 days succeed together or fail together
      // ES: Fase 2: Convertir todos los slots HELD a estado final ALLOCATED atómicamente
      // ES: Esto asegura que los 7 días tengan éxito juntos o fallen juntos
      const upd2 = await r.manager
        .createQueryBuilder()
        .update(DaySlot)
        .set({ status: 'ALLOCATED', heldUntil: null })
        .where("id IN (:...ids) AND status='HELD' AND employeeId = :emp", {
          ids: heldIds,
          emp: request.employeeId,
        })
        .execute();

      // EN: Verify all 7 slots were successfully converted
      // ES: Verificar que los 7 slots fueron convertidos exitosamente
      if ((upd2.affected ?? 0) !== heldIds.length) {
        await r.rollbackTransaction();
        return { status: 'FULL', startDay: request.startDay };
      }

      const payload: AllocateWeekResult = {
        status: 'SUCCESS',
        startDay: request.startDay,
        slots: heldIds.map((id, index) => ({ day: days[index], slotId: id })),
      };

      await AuditService.audit(r, {
        traceId: request.traceId,
        requestId: request.requestId,
        type: 'allocation.result',
        periodId: request.periodId,
        deptId: request.deptId,
        day: days[0],
        data: payload,
        confidential: false,
      });

      await r.commitTransaction();
      return payload;
    } catch (e) {
      await r.rollbackTransaction();
      throw e;
    } finally {
      await r.release();
    }
  }
}
