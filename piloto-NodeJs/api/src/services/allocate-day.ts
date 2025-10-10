import AppDataSource from '../data-source.js';
import { DaySlot, SlotStatus } from '../entities/day-slot.entity.js';
import { IdempotencyKey } from '../entities/idempotency-key.entity.js';
import { AuditService } from './audit.service.js';

export type AllocateDayRequest = {
  periodId: Buffer;
  deptId: Buffer;
  day: string;
  employeeId: Buffer;
  idemKey?: string;
  traceId: string;
  requestId: string;
};

export type AllocateDayResult = {
  status: 'SUCCESS' | 'FULL';
  day: string;
  slotId?: string | number;
};

export class AllocationService {
  static async allocateDay(request: AllocateDayRequest): Promise<AllocateDayResult> {
    const r = AppDataSource.createQueryRunner();
    await r.connect();
    await r.startTransaction();
    try {
      // Idempotencia
      if (request.idemKey) {
        const idemRepo = r.manager.getRepository(IdempotencyKey);
        const hit = await idemRepo.findOne({ where: { scope: 'alloc-day', key: request.idemKey } });
        if (hit?.responseJson) {
          await r.rollbackTransaction();
          return JSON.parse(String(hit.responseJson)) as AllocateDayResult;
        }
      }

      // Auditoría intento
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

      // Buscar slot libre usando TypeORM repository
      console.log('=== ALLOCATION DEBUG ===');
      console.log('Period ID buffer:', request.periodId.toString('hex'));
      console.log('Dept ID buffer:', request.deptId.toString('hex'));
      console.log('Day:', request.day);

      // Primero probar con SQL raw para ver si encuentra slots
      const rawResults = await r.query(
        `
        SELECT id, HEX(period_id) as period_hex, HEX(dept_id) as dept_hex, day, status
        FROM day_slots 
        WHERE period_id = ? AND dept_id = ? AND day = ? AND status = 'AVAILABLE'
        LIMIT 5
      `,
        [request.periodId, request.deptId, request.day]
      );

      console.log('Raw SQL results:', rawResults);

      const daySlotRepo = r.manager.getRepository(DaySlot);
      const availableSlot = await daySlotRepo.findOne({
        where: {
          periodId: request.periodId,
          deptId: request.deptId,
          day: request.day,
          status: SlotStatus.AVAILABLE,
        },
        order: { slotNo: 'ASC' },
      });

      console.log('TypeORM findOne result:', availableSlot);

      if (!availableSlot) {
        const payload: AllocateDayResult = { status: 'FULL', day: request.day };
        if (request.idemKey) {
          const idemRepo = r.manager.getRepository(IdempotencyKey);
          await idemRepo.insert({
            scope: 'alloc-day',
            key: request.idemKey,
            responseJson: JSON.stringify(payload) as any,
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

      const slotId = availableSlot.id;

      // Marcar slot como ALLOCATED (usando el enum y el nombre físico en el WHERE)
      const upd = await r.manager
        .createQueryBuilder()
        .update(DaySlot)
        .set({ status: SlotStatus.ALLOCATED, employeeId: request.employeeId, heldUntil: null }) // 👈 enum
        .where(
          "id = :id AND (status = 'AVAILABLE' OR (status = 'HELD' AND held_until < NOW(3)))", // 👈 held_until en DB
          { id: slotId }
        )
        .execute();

      if ((upd.affected ?? 0) !== 1) {
        await r.rollbackTransaction();
        return { status: 'FULL', day: request.day };
      }

      const payload: AllocateDayResult = { status: 'SUCCESS', day: request.day, slotId };
      const statusCode = payload.status === 'SUCCESS' ? 200 : 409;

      if (request.idemKey) {
        const idemRepo = r.manager.getRepository(IdempotencyKey);
        await idemRepo.insert({
          scope: 'alloc-day',
          key: request.idemKey,
          statusCode,
          responseJson: JSON.stringify(payload) as any,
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
}
