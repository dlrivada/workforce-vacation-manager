/**
 * EN: Main application entry point for vacation allocation API
 * EN: Configures Express server with middleware, routes, and database connection
 *
 * ES: Punto de entrada principal de la aplicación para API de asignación de vacaciones
 * ES: Configura servidor Express con middleware, rutas y conexión a base de datos
 */

import AppDataSource from './data-source.js';
import createApp from './app.js';
import { bootstrapDemoData, bootstrapYearlySlots } from './utils/bootstrap.util.js';
import { MetricsService } from './services/metrics.service.js';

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
    const app = createApp();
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
