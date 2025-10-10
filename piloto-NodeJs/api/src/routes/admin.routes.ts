/**
 * EN: Admin routes for HR and system operations
 * ES: Rutas de administración para operaciones de RRHH y sistema
 */

import { Router } from 'express';
import { AdminController } from '../controllers/admin.controller.js';

export const adminRouter = Router();

/**
 * EN: Get all allocations for a specific day
 * ES: Obtener todas las asignaciones para un día específico
 * @route GET /admin/day-allocations?day=2025-12-25&deptIdHex=bbbb...
 */
adminRouter.get('/admin/day-allocations', AdminController.getDayAllocations);

/**
 * EN: Check for duplicate allocations
 * ES: Verificar asignaciones duplicadas
 * @route GET /admin/check-duplicates?deptIdHex=bbbb...
 */
adminRouter.get('/admin/check-duplicates', AdminController.checkDuplicates);

/**
 * EN: Get audit trail for investigation
 * ES: Obtener rastro de auditoría para investigación
 * @route GET /admin/audit-trail?correlationId=xxx&employeeIdHex=ccc...&day=2025-12-25&limit=50
 */
adminRouter.get('/admin/audit-trail', AdminController.getAuditTrail);

/**
 * EN: Check constraint violations (more than 3 slots per day)
 * ES: Verificar violaciones de restricciones (más de 3 slots por día)
 * @route GET /admin/check-constraints?deptIdHex=bbbb...
 */
adminRouter.get('/admin/check-constraints', AdminController.checkConstraintViolations);

/**
 * EN: Get system statistics
 * ES: Obtener estadísticas del sistema
 * @route GET /admin/stats
 */
adminRouter.get('/admin/stats', AdminController.getSystemStats);
