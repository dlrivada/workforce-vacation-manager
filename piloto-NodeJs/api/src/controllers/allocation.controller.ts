/**
 * EN: HTTP controllers for vacation allocation endpoints
 * EN: Handles request validation, service invocation, and response formatting
 *
 * ES: Controladores HTTP para endpoints de asignación de vacaciones
 * ES: Maneja validación de solicitudes, invocación de servicios y formateo de respuestas
 */

import { Request, Response } from 'express';
import { AllocationService } from '../services/allocation.service.js';
import { dayRequestSchema, weekRequestSchema } from '../validation/request.schemas.js';
import type { CorrelationLocals } from '../middleware/correlation.middleware.js';
import { incrementDbOperations } from '../middleware/metrics.middleware.js';

/**
 * EN: Controller class for vacation allocation endpoints
 * ES: Clase controladora para endpoints de asignación de vacaciones
 */
export class AllocationController {
  /**
   * EN: Handles single day vacation allocation requests
   * EN: POST /requests/day
   * EN: Validates request, converts hex IDs to binary, invokes service, returns HTTP response
   *
   * ES: Maneja solicitudes de asignación de vacaciones de un día
   * ES: POST /requests/day
   * ES: Valida solicitud, convierte IDs hex a binario, invoca servicio, retorna respuesta HTTP
   */
  static async allocateDay(req: Request, res: Response) {
    // EN: Validate request body against schema
    // ES: Validar cuerpo de solicitud contra schema
    const parsed = dayRequestSchema.safeParse(req.body);
    if (!parsed.success) {
      return res.status(400).json({ error: parsed.error.issues });
    }

    try {
      // EN: Extract correlation IDs from middleware
      // ES: Extraer IDs de correlación desde middleware
      const locals = (res as any).locals as CorrelationLocals;

      // EN: Extract optional idempotency key from headers
      // ES: Extraer clave de idempotencia opcional desde headers
      const idemKey = (req.headers['idempotency-key'] as string) || undefined;

      // EN: Convert hex IDs to binary buffers for database
      // ES: Convertir IDs hex a buffers binarios para base de datos
      const result = await AllocationService.allocateDay({
        periodId: Buffer.from(req.body.periodIdHex, 'hex'),
        deptId: Buffer.from(req.body.deptIdHex, 'hex'),
        employeeId: Buffer.from(req.body.employeeIdHex, 'hex'),
        day: req.body.day,
        idemKey,
        traceId: locals.traceId,
        requestId: locals.requestId,
      });

      // EN: Map service result to HTTP status code
      // ES: Mapear resultado de servicio a código de estado HTTP
      const statusCode = result.status === 'SUCCESS' ? 200 : 409;

      // EN: Record metrics
      // ES: Registrar métricas
      incrementDbOperations(
        result.status === 'SUCCESS' ? 'vacation_request_success' : 'vacation_request_conflict'
      );

      res.status(statusCode).json(result);
    } catch (error: any) {
      incrementDbOperations('vacation_request_error');
      res.status(500).json({ error: error.message });
    }
  }

  /**
   * EN: Handles week vacation allocation requests
   * EN: POST /requests/week
   * EN: Allocates 7 consecutive days atomically
   *
   * ES: Maneja solicitudes de asignación de vacaciones de semana
   * ES: POST /requests/week
   * ES: Asigna 7 días consecutivos atómicamente
   */
  static async allocateWeek(req: Request, res: Response) {
    const parsed = weekRequestSchema.safeParse(req.body);
    if (!parsed.success) {
      return res.status(400).json({ error: parsed.error.issues });
    }

    try {
      const locals = (res as any).locals as CorrelationLocals;

      const result = await AllocationService.allocateWeek({
        periodId: Buffer.from(req.body.periodIdHex, 'hex'),
        deptId: Buffer.from(req.body.deptIdHex, 'hex'),
        employeeId: Buffer.from(req.body.employeeIdHex, 'hex'),
        startDay: req.body.startDay,
        traceId: locals.traceId,
        requestId: locals.requestId,
      });

      const statusCode = result.status === 'SUCCESS' ? 200 : 409;
      res.status(statusCode).json(result);
    } catch (error: any) {
      incrementDbOperations('vacation_request_error');
      res.status(500).json({ error: error.message });
    }
  }

  /**
   * EN: Health check endpoint
   * EN: Returns service availability status
   * ES: Endpoint de verificación de salud
   * ES: Retorna estado de disponibilidad del servicio
   */
  static async healthCheck(_req: Request, res: Response) {
    res.json({ ok: true });
  }
}
