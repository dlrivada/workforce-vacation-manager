/**
 * EN: Admin controller for system operations and HR queries
 * ES: Controlador de administración para operaciones del sistema y consultas de RRHH
 */

import { Request, Response } from 'express';
import AppDataSource from '../data-source.js';
import { DaySlot, SlotStatus } from '../entities/day-slot.entity.js';
import { AuditEvent } from '../entities/audit-event.entity.js';

export class AdminController {
  /**
   * EN: Get all allocations for a specific day (HR integrity check)
   * ES: Obtener todas las asignaciones para un día específico (verificación de integridad RRHH)
   */
  static async getDayAllocations(req: Request, res: Response): Promise<void> {
    try {
      const { day, deptIdHex } = req.query;

      if (!day || !deptIdHex) {
        res.status(400).json({ error: 'Missing day or deptIdHex parameter' });
        return;
      }

      const slots = await AppDataSource.getRepository(DaySlot)
        .createQueryBuilder('slot')
        .where('slot.day = :day', { day })
        .andWhere('slot.dept_id = UNHEX(:deptId)', { deptId: (deptIdHex as string).toUpperCase() })
        .andWhere('slot.status = :status', { status: SlotStatus.ALLOCATED })
        .orderBy('slot.slot_no', 'ASC')
        .getMany();

      res.json({
        day,
        deptIdHex,
        count: slots.length,
        maxSlots: 3,
        slots: slots.map((s) => ({
          slotNo: s.slotNo,
          employeeId: s.employeeId?.toString('hex'),
          status: s.status,
        })),
      });
    } catch (error) {
      console.error('Error fetching day allocations:', error);
      res.status(500).json({
        error: 'Internal server error',
        message: error instanceof Error ? error.message : String(error),
      });
    }
  }

  /**
   * EN: Check for duplicate allocations (same employee, multiple slots, same day)
   * ES: Verificar asignaciones duplicadas (mismo empleado, múltiples slots, mismo día)
   */
  static async checkDuplicates(req: Request, res: Response): Promise<void> {
    try {
      const { deptIdHex } = req.query;

      let query = AppDataSource.getRepository(DaySlot)
        .createQueryBuilder('slot')
        .select('slot.employee_id', 'employee_id')
        .addSelect('slot.day', 'day')
        .addSelect('COUNT(*)', 'count')
        .where('slot.status = :status', { status: SlotStatus.ALLOCATED })
        .groupBy('slot.employee_id, slot.day')
        .having('COUNT(*) > 1');

      if (deptIdHex) {
        query = query.andWhere('slot.dept_id = UNHEX(:deptId)', {
          deptId: (deptIdHex as string).toUpperCase(),
        });
      }

      const duplicates = await query.getRawMany();

      res.json({
        duplicatesFound: duplicates.length,
        duplicates: duplicates.map((d) => ({
          employeeId: d.employee_id?.toString('hex'),
          day: d.day,
          count: parseInt(d.count),
        })),
      });
    } catch (error) {
      console.error('Error checking duplicates:', error);
      res.status(500).json({
        error: 'Internal server error',
        message: error instanceof Error ? error.message : String(error),
      });
    }
  }

  /**
   * EN: Get audit events for a specific trace ID or employee
   * ES: Obtener eventos de auditoría para un trace ID o empleado específico
   */
  static async getAuditTrail(req: Request, res: Response): Promise<void> {
    try {
      const { correlationId, employeeIdHex, day, limit = '50' } = req.query;

      let query = AppDataSource.getRepository(AuditEvent)
        .createQueryBuilder('audit')
        .orderBy('audit.ts', 'DESC')
        .limit(parseInt(limit as string));

      if (correlationId) {
        query = query.where('audit.traceId = :traceId', { traceId: correlationId });
      }

      if (employeeIdHex) {
        // Filter by employeeId stored inside JSON payload (audit.data.employeeId)
        // MySQL JSON_EXTRACT returns quoted string; use JSON_UNQUOTE for direct comparison
        query = query.andWhere(
          "JSON_UNQUOTE(JSON_EXTRACT(audit.data, '$.employeeId')) = :employeeHex",
          { employeeHex: (employeeIdHex as string).toLowerCase() }
        );
      }

      if (day) {
        query = query.andWhere('audit.day = :day', { day });
      }

      const events = await query.getMany();

      res.json({
        count: events.length,
        events: events.map((e) => ({
          traceId: e.traceId,
          requestId: e.requestId,
          eventType: e.type,
          periodId: e.periodId?.toString('hex'),
          deptId: e.deptId?.toString('hex'),
          day: e.day,
          data: e.data,
          ts: e.ts,
          prevHash: e.prevHash?.toString('hex'),
          entryHash: e.entryHash?.toString('hex'),
        })),
      });
    } catch (error) {
      console.error('Error fetching audit trail:', error);
      res.status(500).json({
        error: 'Internal server error',
        message: error instanceof Error ? error.message : String(error),
      });
    }
  }

  /**
   * EN: Check constraint violations (more than 3 slots per day)
   * ES: Verificar violaciones de restricciones (más de 3 slots por día)
   */
  static async checkConstraintViolations(req: Request, res: Response): Promise<void> {
    try {
      const { deptIdHex } = req.query;

      let query = AppDataSource.getRepository(DaySlot)
        .createQueryBuilder('slot')
        .select('slot.day', 'day')
        .addSelect('COUNT(*)', 'count')
        .where('slot.status = :status', { status: SlotStatus.ALLOCATED })
        .groupBy('slot.day, slot.dept_id')
        .having('COUNT(*) > 3');

      if (deptIdHex) {
        query = query.andWhere('slot.dept_id = UNHEX(:deptId)', {
          deptId: (deptIdHex as string).toUpperCase(),
        });
      }

      const violations = await query.getRawMany();

      res.json({
        violationsFound: violations.length,
        violations: violations.map((v) => ({
          day: v.day,
          allocated: parseInt(v.count),
          max: 3,
          excess: parseInt(v.count) - 3,
        })),
      });
    } catch (error) {
      console.error('Error checking constraint violations:', error);
      res.status(500).json({
        error: 'Internal server error',
        message: error instanceof Error ? error.message : String(error),
      });
    }
  }

  /**
   * EN: Get system statistics
   * ES: Obtener estadísticas del sistema
   */
  static async getSystemStats(req: Request, res: Response): Promise<void> {
    try {
      const totalSlots = await AppDataSource.getRepository(DaySlot).count();
      const allocatedSlots = await AppDataSource.getRepository(DaySlot).count({
        where: { status: SlotStatus.ALLOCATED },
      });
      const availableSlots = await AppDataSource.getRepository(DaySlot).count({
        where: { status: SlotStatus.AVAILABLE },
      });
      const totalAuditEvents = await AppDataSource.getRepository(AuditEvent).count();

      res.json({
        slots: {
          total: totalSlots,
          allocated: allocatedSlots,
          available: availableSlots,
          utilizationPercent: totalSlots > 0 ? ((allocatedSlots / totalSlots) * 100).toFixed(2) : 0,
        },
        audit: {
          totalEvents: totalAuditEvents,
        },
      });
    } catch (error) {
      console.error('Error fetching system stats:', error);
      res.status(500).json({
        error: 'Internal server error',
        message: error instanceof Error ? error.message : String(error),
      });
    }
  }
}
