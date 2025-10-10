/**
 * EN: Middleware for assigning unique correlation IDs to HTTP requests
 * EN: Enables distributed tracing and request tracking across logs and audit trail
 * ES: Middleware para asignar IDs de correlación únicos a peticiones HTTP
 * ES: Permite rastreo distribuido y seguimiento de peticiones a través de logs y auditoría
 */

import { Request, Response, NextFunction } from 'express';
import { randomUUID } from 'crypto';

/**
 * EN: Type definition for correlation IDs stored in Express res.locals
 * EN: Provides type safety and IDE autocomplete for correlation data
 * ES: Definición de tipo para IDs de correlación almacenados en res.locals de Express
 * ES: Provee type safety y autocompletado en IDE para datos de correlación
 */
export interface CorrelationLocals {
  /**
   * EN: Trace ID - Can span multiple requests/services in distributed system
   * EN: Client can provide to trace end-to-end flow across microservices
   * ES: Trace ID - Puede abarcar múltiples peticiones/servicios en sistema distribuido
   * ES: Cliente puede proveer para rastrear flujo completo entre microservicios
   */
  traceId: string;

  /**
   * EN: Request ID - Unique identifier for this specific HTTP request
   * EN: Always unique, used for debugging and audit trail
   * ES: Request ID - Identificador único para esta petición HTTP específica
   * ES: Siempre único, usado para depuración y registro de auditoría
   */
  requestId: string;
}

/**
 * EN: Express middleware that assigns correlation IDs to each request
 * EN: Why this is critical:
 * EN: - Debugging: Follow a specific request through all logs
 * EN: - Audit Trail: Link database changes to originating request
 * EN: - Distributed Tracing: Track requests across multiple services
 * EN: - Performance Monitoring: Measure end-to-end request duration
 *
 * ES: Middleware de Express que asigna IDs de correlación a cada petición
 * ES: Por qué esto es crítico:
 * ES: - Depuración: Seguir una petición específica a través de todos los logs
 * ES: - Registro de Auditoría: Vincular cambios en base de datos a petición originadora
 * ES: - Rastreo Distribuido: Rastrear peticiones entre múltiples servicios
 * ES: - Monitoreo de Rendimiento: Medir duración de petición de extremo a extremo
 *
 * @example
 * // Client sends request with trace ID
 * GET /requests/day
 * X-Trace-Id: trace-abc-123
 * X-Request-Id: req-xyz-789
 *
 * // Middleware extracts or generates IDs
 * // All logs for this request include: [trace-abc-123] [req-xyz-789]
 * // Audit events stored with same IDs for correlation
 */
export function correlationMiddleware(req: Request, res: Response, next: NextFunction) {
  // EN: Extract IDs from headers if client provided them, otherwise generate new UUIDs
  // EN: This allows clients to propagate trace IDs across multiple service calls
  // ES: Extraer IDs de headers si el cliente los proveyó, sino generar nuevos UUIDs
  // ES: Esto permite a clientes propagar trace IDs entre múltiples llamadas a servicios
  const traceId = (req.headers['x-trace-id'] as string) || randomUUID();
  const requestId = (req.headers['x-request-id'] as string) || randomUUID();

  // EN: Store in res.locals for access by downstream middleware and controllers
  // EN: res.locals persists throughout the request lifecycle
  // ES: Almacenar en res.locals para acceso por middleware y controladores subsecuentes
  // ES: res.locals persiste durante todo el ciclo de vida de la petición
  (res as any).locals = {
    traceId,
    requestId,
  } as CorrelationLocals;

  // EN: Continue to next middleware in chain
  // ES: Continuar al siguiente middleware en la cadena
  next();
}
