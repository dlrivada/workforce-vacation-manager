/**
 * MIDDLEWARE DE MÉTRICAS PROMETHEUS (metrics.middleware.ts)
 * =============================================
 *
 * Configuración mejorada para la recolección y exposición de métricas para Prometheus.
 * Este archivo centraliza todas las métricas para monitoreo en Grafana.
 */

import { Request, Response, NextFunction } from 'express';
import * as client from 'prom-client';

// Crear un registro personalizado
const register = new client.Registry();

// Añadir métricas por defecto al registro (CPU, memoria, etc.)
client.collectDefaultMetrics({ register });

// Métrica específica de estado de la API (para el panel "API Health Status")
const apiUp = new client.Gauge({
  name: 'vacation_api_up',
  help: 'Estado de la API de vacaciones: 1 si está activa, 0 si está caída',
  registers: [register],
});

// Inicializar estado como activo
apiUp.set(1);

// Crear métricas personalizadas
const httpRequestsTotal = new client.Counter({
  name: 'http_requests_total',
  help: 'Total de peticiones HTTP',
  labelNames: ['method', 'endpoint', 'status_code'],
  registers: [register],
});

const httpRequestDurationMicroseconds = new client.Histogram({
  name: 'http_request_duration_seconds',
  help: 'Duración de las peticiones HTTP en segundos',
  labelNames: ['method', 'endpoint', 'status_code'],
  buckets: [0.01, 0.05, 0.1, 0.5, 1, 3, 5, 10],
  registers: [register],
});

// Métricas personalizadas para slots de vacaciones
const vacationSlotsTotal = new client.Gauge({
  name: 'vacation_slots_total',
  help: 'Número total de slots de vacaciones',
  labelNames: ['status'],
  registers: [register],
}); // Métrica específica para monitorear el rendimiento de la base de datos
const dbQueryDurationSeconds = new client.Histogram({
  name: 'db_query_duration_seconds',
  help: 'Duración de consultas a la base de datos en segundos',
  labelNames: ['query_type'],
  buckets: [0.001, 0.005, 0.01, 0.05, 0.1, 0.5, 1],
  registers: [register],
});

// Métricas para operaciones de la base de datos
const dbOperationsTotal = new client.Counter({
  name: 'db_operations_total',
  help: 'Total de operaciones de base de datos',
  labelNames: ['operation_type'],
  registers: [register],
}); // Configuramos el middleware para Express
const metricsMiddleware = (req: Request, res: Response, next: NextFunction) => {
  const start = process.hrtime();

  res.on('finish', () => {
    const duration = process.hrtime(start);
    const durationInSeconds = duration[0] + duration[1] / 1e9;

    // Registrar la duración y contar la petición
    httpRequestDurationMicroseconds
      .labels(req.method, req.path, res.statusCode.toString())
      .observe(durationInSeconds);

    httpRequestsTotal.labels(req.method, req.path, res.statusCode.toString()).inc();
  });

  next();
};

// Manejador para exponer las métricas
const metricsHandler = async (_req: Request, res: Response) => {
  try {
    res.set('Content-Type', register.contentType);
    res.end(await register.metrics());
  } catch (err) {
    res.status(500).end(err);
  }
};

// Función para actualizar métricas de slots de vacaciones
const updateVacationSlotMetrics = (assigned: number, available: number) => {
  vacationSlotsTotal.labels('allocated').set(assigned);
  vacationSlotsTotal.labels('available').set(available);
}; // Función para registrar la duración de consultas a la base de datos
const recordDbQueryDuration = (queryType: string, durationSeconds: number) => {
  dbQueryDurationSeconds.labels(queryType).observe(durationSeconds);
};

// Función para contar operaciones de base de datos
const incrementDbOperations = (operationType: string) => {
  dbOperationsTotal.labels(operationType).inc();
};

// Función para actualizar el estado de la API
const updateApiStatus = (isUp: boolean) => {
  apiUp.set(isUp ? 1 : 0);
};

// Exportamos todas las funciones y el registro para uso en otras partes de la aplicación
export {
  metricsMiddleware,
  metricsHandler,
  updateVacationSlotMetrics,
  recordDbQueryDuration,
  incrementDbOperations,
  updateApiStatus,
  register,
};
