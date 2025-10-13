// ========================================
// OBSERVABILITY ADDITION - COMPLETE FILE
// Added for benchmarking purposes only
// This entire file was NOT in the original legacy code
// Purpose: Expose Prometheus metrics to measure pilot-0 performance and failures
// ========================================

const promClient = require('prom-client');

// EN: Create a Registry to hold all metrics
// ES: Crear un Registro para mantener todas las métricas
const register = new promClient.Registry();

// EN: Enable default metrics (CPU, memory, event loop, etc.)
// ES: Habilitar métricas por defecto (CPU, memoria, event loop, etc.)
promClient.collectDefaultMetrics({
  register,
  prefix: 'legacy_'
});

// ========================================
// Custom metrics for legacy pilot
// ========================================

// EN: HTTP request counter by endpoint and status code
// ES: Contador de peticiones HTTP por endpoint y código de estado
const httpRequestsTotal = new promClient.Counter({
  name: 'http_requests_total',
  help: 'Total number of HTTP requests',
  labelNames: ['method', 'endpoint', 'status_code', 'pilot', 'tech'],
  registers: [register]
});

// EN: HTTP request duration histogram
// ES: Histograma de duración de peticiones HTTP
const httpRequestDuration = new promClient.Histogram({
  name: 'http_request_duration_seconds',
  help: 'Duration of HTTP requests in seconds',
  labelNames: ['method', 'endpoint', 'pilot', 'tech'],
  buckets: [0.001, 0.005, 0.01, 0.05, 0.1, 0.5, 1, 5],
  registers: [register]
});

// EN: Counter for allocation errors (race conditions, overbookings)
// ES: Contador de errores de asignación (condiciones de carrera, sobrecupos)
const allocationErrors = new promClient.Counter({
  name: 'allocation_errors_total',
  help: 'Total number of allocation errors (race conditions, overbookings)',
  labelNames: ['type', 'pilot'],
  registers: [register]
});

// EN: Gauge for current overbookings detected
// ES: Gauge para sobrecupos actualmente detectados
const overbookingsDetected = new promClient.Gauge({
  name: 'overbookings_detected',
  help: 'Number of days currently in overbooked state',
  labelNames: ['pilot', 'period', 'dept'],
  registers: [register]
});

// EN: Gauge for quota violations (employees exceeding daily limit)
// ES: Gauge para violaciones de cuota (empleados excediendo límite diario)
const quotaViolations = new promClient.Gauge({
  name: 'quota_violations_total',
  help: 'Number of employees with quota violations',
  labelNames: ['pilot', 'period', 'dept'],
  registers: [register]
});

// EN: API health status (1 = up, 0 = down)
// ES: Estado de salud de la API (1 = arriba, 0 = abajo)
const apiUp = new promClient.Gauge({
  name: 'vacation_api_up',
  help: 'API health status (1 = up, 0 = down)',
  labelNames: ['pilot', 'tech'],
  registers: [register]
});

// EN: Set initial state as UP
// ES: Establecer estado inicial como ARRIBA
apiUp.set({ pilot: 'legacy', tech: 'node-mongo' }, 1);

// ========================================
// Middleware to track HTTP metrics
// ========================================

/**
 * EN: Express middleware to automatically track HTTP request metrics
 * ES: Middleware de Express para rastrear automáticamente métricas de peticiones HTTP
 *
 * EN: This wraps all requests and measures duration, status codes, etc.
 * ES: Esto envuelve todas las peticiones y mide duración, códigos de estado, etc.
 */
function metricsMiddleware(req, res, next) {
  const start = Date.now();

  // EN: Capture the original res.end to measure request completion
  // ES: Capturar el res.end original para medir la finalización de la petición
  const originalEnd = res.end;

  res.end = function(...args) {
    const duration = (Date.now() - start) / 1000; // convert to seconds
    const endpoint = req.path || req.url || 'unknown';
    const method = req.method || 'GET';
    const statusCode = res.statusCode || 500;

    // EN: Record metrics
    // ES: Registrar métricas
    httpRequestsTotal.inc({
      method,
      endpoint,
      status_code: statusCode,
      pilot: 'legacy',
      tech: 'node-mongo'
    });

    httpRequestDuration.observe({
      method,
      endpoint,
      pilot: 'legacy',
      tech: 'node-mongo'
    }, duration);

    // EN: Call original end function
    // ES: Llamar a la función end original
    originalEnd.apply(res, args);
  };

  next();
}

// ========================================
// Metrics endpoint
// ========================================

/**
 * EN: Handler for /metrics endpoint (Prometheus scraping target)
 * ES: Manejador para el endpoint /metrics (objetivo de scraping de Prometheus)
 */
async function metricsHandler(req, res) {
  try {
    res.set('Content-Type', register.contentType);
    const metrics = await register.metrics();
    res.end(metrics);
  } catch (err) {
    res.status(500).end(err);
  }
}

// ========================================
// Health check endpoint
// ========================================

/**
 * EN: Handler for /health endpoint
 * ES: Manejador para el endpoint /health
 */
function healthHandler(req, res) {
  res.status(200).json({
    status: 'UP',
    pilot: 'legacy',
    tech: 'node-mongo',
    timestamp: new Date().toISOString()
  });
}

// ========================================
// Export functions and metrics
// ========================================

module.exports = {
  register,
  metricsMiddleware,
  metricsHandler,
  healthHandler,
  metrics: {
    httpRequestsTotal,
    httpRequestDuration,
    allocationErrors,
    apiUp,
    overbookingsDetected,
    quotaViolations
  }
};

// ========================================
// OBSERVABILITY ADDITION - END OF FILE
// ========================================
