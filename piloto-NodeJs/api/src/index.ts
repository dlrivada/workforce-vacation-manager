/**
 * EN: Main application entry point for vacation allocation API
 * EN: Configures Express server with middleware, routes, and database connection
 *
 * ES: Punto de entrada principal de la aplicación para API de asignación de vacaciones
 * ES: Configura servidor Express con middleware, rutas y conexión a base de datos
 */

import express from 'express';
import cors from 'cors';
import swaggerUi from 'swagger-ui-express';
import { readFileSync } from 'fs';
import { join, dirname } from 'path';
import { fileURLToPath } from 'url';

import AppDataSource from './data-source.js';
import { createHttpLogger } from './middleware/logging.middleware.js';
import { correlationMiddleware } from './middleware/correlation.middleware.js';
import { metricsMiddleware, metricsHandler } from './middleware/metrics.middleware.js';
import { allocationRouter } from './routes/allocation.routes.js';
import { bootstrapDemoData, bootstrapYearlySlots } from './utils/bootstrap.util.js';
import { MetricsService } from './services/metrics.service.js';

const __filename = fileURLToPath(import.meta.url);
const __dirname = dirname(__filename);

// EN: Create Express application instance
// ES: Crear instancia de aplicación Express
const app = express();

// EN: Basic Express middleware
// ES: Middleware básico de Express
app.use(express.json());
app.use(express.urlencoded({ extended: true }));

// EN: CORS middleware - Allows cross-origin requests from frontend
// ES: Middleware CORS - Permite peticiones cross-origin desde frontend
app.use(cors());

// EN: HTTP request logging middleware
// ES: Middleware de logging de peticiones HTTP
app.use(createHttpLogger());

// EN: Correlation ID middleware - Assigns unique IDs to each request for tracing
// ES: Middleware de correlation ID - Asigna IDs únicos a cada petición para rastreo
app.use(correlationMiddleware);

// EN: Prometheus metrics collection middleware
// ES: Middleware de recolección de métricas Prometheus
app.use(metricsMiddleware);

// EN: Metrics endpoint for Prometheus scraping
// ES: Endpoint de métricas para scraping de Prometheus
app.get('/metrics', metricsHandler);

// EN: Register vacation allocation routes
// ES: Registrar rutas de asignación de vacaciones
app.use(allocationRouter);

/**
 * EN: Health check endpoint
 * EN: Returns service status and uptime information
 * ES: Endpoint de verificación de salud
 * ES: Retorna estado del servicio e información de uptime
 */
app.get('/health', (_req, res) => {
  res.json({
    ok: true,
    service: 'vacation-api',
    uptime: process.uptime().toFixed(0) + ' seconds',
  });
});

// EN: Swagger UI setup for API documentation
// ES: Configuración de Swagger UI para documentación de API
const swaggerDocument = JSON.parse(
  readFileSync(join(__dirname, '../../api-specification.json'), 'utf8')
);

app.use('/api-docs', swaggerUi.serve);
app.get(
  '/api-docs',
  swaggerUi.setup(swaggerDocument, {
    customSiteTitle: 'Vacation API - Piloto-NodeJs',
    customCss: '.swagger-ui .topbar { display: none }',
  })
);

app.get('/api-docs/json', (_req, res) => {
  res.json(swaggerDocument);
});

/**
 * EN: Initializes and starts the Express server
 * EN: Handles database connection and optional demo data bootstrap
 *
 * ES: Inicializa y arranca el servidor Express
 * ES: Maneja conexión a base de datos y bootstrap opcional de datos de demo
 */
async function startServer() {
  try {
    // EN: Check for bootstrap mode argument
    // ES: Verificar argumento de modo bootstrap
    const arg = process.argv[2];
    if (arg === '--bootstrap-demo') {
      console.log('🔧 Bootstrap mode: creating demo data...');
      await bootstrapDemoData();
      console.log('✅ Demo data created successfully');
      process.exit(0);
    }

    // EN: Initialize database connection
    // ES: Inicializar conexión a base de datos
    console.log('🔌 Connecting to database...');
    await AppDataSource.initialize();
    console.log('✅ Database connected');

    // EN: Bootstrap vacation slots for current and next year
    // ES: Bootstrap de slots de vacaciones para año actual y siguiente
    await bootstrapYearlySlots();

    // EN: Get port from environment or use default
    // ES: Obtener puerto de entorno o usar por defecto
    const port = Number(process.env.PORT || 3000);

    // EN: Start HTTP server
    // ES: Iniciar servidor HTTP
    app.listen(port, () => {
      console.log(`🚀 Server running on port ${port}`);
      console.log(`📋 Health check available at: http://localhost:${port}/health`);

      // EN: Initialize vacation slot metrics
      // ES: Inicializar métricas de slots de vacaciones
      MetricsService.refreshVacationSlotMetrics();

      // EN: Refresh metrics periodically
      // ES: Refrescar métricas periódicamente
      setInterval(() => {
        MetricsService.refreshVacationSlotMetrics().catch((err) =>
          console.error('Error refreshing metrics:', err)
        );
      }, 10000);
    });
  } catch (error) {
    console.error('❌ Error during application startup:', error);
    process.exit(1);
  }
}

/**
 * EN: Main entry point
 * ES: Punto de entrada principal
 */
async function main() {
  await startServer();
}

// EN: Execute main function
// ES: Ejecutar función principal
main().catch((error) => {
  console.error('❌ Fatal error during startup:', error);
  process.exit(1);
});
