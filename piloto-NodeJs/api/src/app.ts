// Separated from server initialization to enable integration testing
import express from 'express';
import cors from 'cors';
import swaggerUi from 'swagger-ui-express';
import { readFileSync } from 'fs';
import { join } from 'path';
import { createHttpLogger } from './middleware/logging.middleware.js';
import { correlationMiddleware } from './middleware/correlation.middleware.js';
import { metricsMiddleware, metricsHandler } from './middleware/metrics.middleware.js';
import { allocationRouter } from './routes/allocation.routes.js';
import { adminRouter } from './routes/admin.routes.js';

export function createApp() {
  const app = express();

  app.set('trust proxy', true);
  // Hide Express version for security
  app.set('x-powered-by', false);

  // Use vanilla body parsers (no custom limits or flags)
  app.use(express.json());
  app.use(express.urlencoded({ extended: true }));

  app.use(cors({ origin: '*', credentials: true }));

  // Skip logging in tests to reduce noise
  if (process.env.NODE_ENV !== 'test') {
    app.use(createHttpLogger());
  }

  app.use(correlationMiddleware);
  app.use(metricsMiddleware);

  app.get('/health', (_req, res) => {
    res.json({
      ok: true,
      service: 'vacation-api',
      uptime: process.uptime().toFixed(0) + ' seconds',
    });
  });

  app.get('/metrics', metricsHandler);

  // Swagger UI setup - only in non-test environments
  // Skip in test mode to avoid ES modules issues with Jest
  if (process.env.NODE_ENV !== 'test') {
    try {
      // In Docker: ../../api-specification.json (from /app/dist/src to /app)
      // In dev: ../../api-specification.json (from api/src to piloto-NodeJs)
      const swaggerDocPath = join(process.cwd(), 'api-specification.json');
      const swaggerDocument = JSON.parse(readFileSync(swaggerDocPath, 'utf8'));

      // Serve Swagger UI at /api-docs
      app.use('/api-docs', swaggerUi.serve);
      app.get(
        '/api-docs',
        swaggerUi.setup(swaggerDocument, {
          customSiteTitle: 'Vacation API - Piloto-NodeJs',
          customCss: '.swagger-ui .topbar { display: none }',
        })
      );

      // Serve raw OpenAPI spec at /api-docs/json
      app.get('/api-docs/json', (_req, res) => {
        res.json(swaggerDocument);
      });
    } catch (error) {
      console.warn(
        'Swagger UI not available:',
        error instanceof Error ? error.message : String(error)
      );
    }
  }

  app.post('/admin/bootstrap', async (_req, res) => {
    try {
      const AppDataSourceModule = await import('./data-source.js');
      const AppDataSource = AppDataSourceModule.default;
      const ds = AppDataSource.isInitialized ? AppDataSource : await AppDataSource.initialize();

      await ds.query(`
        UPDATE day_slots
        SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
        WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA')
          AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB')
      `);

      await ds.query(`DELETE FROM idempotency_keys`);
      await ds.query(`DELETE FROM audit_events`);

      res.json({ success: true, message: 'Database reset for testing' });
    } catch (error) {
      res.status(500).json({
        success: false,
        message: 'Bootstrap failed',
        error: error instanceof Error ? error.message : String(error),
      });
    }
  });

  app.use(allocationRouter);
  app.use(adminRouter);

  return app;
}

export default createApp();
