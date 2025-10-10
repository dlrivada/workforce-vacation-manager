/**
 * EN: HTTP route definitions for vacation allocation API
 * EN: Maps URL endpoints to controller functions
 *
 * ES: Definiciones de rutas HTTP para API de asignación de vacaciones
 * ES: Mapea endpoints de URL a funciones controladoras
 */

import { Router } from 'express';
import { AllocationController } from '../controllers/allocation.controller.js';

/**
 * EN: Express router for grouping allocation-related endpoints
 * EN: Allows modular organization of API routes
 * ES: Router de Express para agrupar endpoints relacionados con asignación
 * ES: Permite organización modular de rutas de API
 */
export const allocationRouter = Router();

/**
 * EN: Health check endpoint for monitoring service availability
 * EN: Used by load balancers, monitoring tools, and deployment scripts
 * ES: Endpoint de verificación de salud para monitorear disponibilidad del servicio
 * ES: Usado por balanceadores de carga, herramientas de monitoreo y scripts de deployment
 *
 * @route GET /health
 * @returns 200 OK with service status
 */
allocationRouter.get('/health', AllocationController.healthCheck);

/**
 * EN: Allocate a single vacation day for an employee
 * EN: Supports idempotency via X-Idempotency-Key header for safe retries
 * ES: Asigna un único día de vacaciones para un empleado
 * ES: Soporta idempotencia vía header X-Idempotency-Key para reintentos seguros
 *
 * @route POST /requests/day
 * @body {periodIdHex, deptIdHex, employeeIdHex, day}
 * @header X-Idempotency-Key (optional) - Unique key for retry safety
 * @returns 200 OK with allocation result or 409 Conflict if no slots available
 *
 * @example
 * POST /requests/day
 * X-Idempotency-Key: abc-123-retry-1
 * {
 *   "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
 *   "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
 *   "employeeIdHex": "cccccccccccccccccccccccccccccccc",
 *   "day": "2025-12-25"
 * }
 */
allocationRouter.post('/requests/day', AllocationController.allocateDay);

/**
 * EN: Allocate a full week (7 consecutive days) for an employee
 * EN: Uses two-phase commit: all 7 days must be available or entire request fails
 * ES: Asigna una semana completa (7 días consecutivos) para un empleado
 * ES: Usa commit en dos fases: los 7 días deben estar disponibles o toda la solicitud falla
 *
 * @route POST /requests/week
 * @body {periodIdHex, deptIdHex, employeeIdHex, startDay}
 * @returns 200 OK with all 7 slot IDs or 409 Conflict if any day unavailable
 *
 * @example
 * POST /requests/week
 * {
 *   "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
 *   "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
 *   "employeeIdHex": "cccccccccccccccccccccccccccccccc",
 *   "startDay": "2025-12-23"
 * }
 */
allocationRouter.post('/requests/week', AllocationController.allocateWeek);
