/**
 * EN: Service for collecting business domain metrics
 * EN: Queries database for vacation slot statistics and updates Prometheus metrics
 *
 * ES: Servicio para recolectar métricas de dominio de negocio
 * ES: Consulta base de datos para estadísticas de slots de vacaciones y actualiza métricas de Prometheus
 */

import AppDataSource from '../data-source.js';
import {
  updateVacationSlotMetrics,
  recordDbQueryDuration,
  incrementDbOperations,
} from '../middleware/metrics.middleware.js';

export class MetricsService {
  /**
   * EN: Refreshes vacation slot metrics from database
   * EN: Counts slots by status (AVAILABLE, ALLOCATED, HELD) and updates Prometheus gauges
   *
   * ES: Refresca métricas de slots de vacaciones desde base de datos
   * ES: Cuenta slots por estado (AVAILABLE, ALLOCATED, HELD) y actualiza gauges de Prometheus
   */
  static async refreshVacationSlotMetrics(): Promise<{
    available: number;
    allocated: number;
    held: number;
  }> {
    const queryRunner = AppDataSource.createQueryRunner();
    await queryRunner.connect();

    try {
      // EN: Record start time for query duration measurement
      // ES: Registrar tiempo de inicio para medición de duración de consulta
      const startTime = process.hrtime();

      // EN: Query slot counts by status
      // ES: Consultar conteo de slots por estado
      const [availableResult] = await queryRunner.query(
        `SELECT COUNT(*) as count FROM day_slots WHERE status = 'AVAILABLE'`
      );
      incrementDbOperations('query_count_available');

      const [allocatedResult] = await queryRunner.query(
        `SELECT COUNT(*) as count FROM day_slots WHERE status = 'ALLOCATED'`
      );
      incrementDbOperations('query_count_allocated');

      const [heldResult] = await queryRunner.query(
        `SELECT COUNT(*) as count FROM day_slots WHERE status = 'HELD' AND held_until > NOW()`
      );
      incrementDbOperations('query_count_held');

      // EN: Record query duration
      // ES: Registrar duración de consulta
      const duration = process.hrtime(startTime);
      const durationInSeconds = duration[0] + duration[1] / 1e9;
      recordDbQueryDuration('vacation_slots_status', durationInSeconds);

      // EN: Convert results to numbers
      // ES: Convertir resultados a números
      const available = Number(availableResult?.count || 0);
      const allocated = Number(allocatedResult?.count || 0);
      const held = Number(heldResult?.count || 0);

      // EN: Update Prometheus metrics
      // ES: Actualizar métricas de Prometheus
      updateVacationSlotMetrics(allocated, available);

      // EN: Query database connection count
      // ES: Consultar conteo de conexiones a base de datos
      const dbQueryStartTime = process.hrtime();

      await queryRunner.query(`SELECT COUNT(*) as count FROM information_schema.processlist`);
      incrementDbOperations('query_connections');

      // EN: Connection count query for future metrics expansion (result currently unused)
      // ES: Consulta de conteo de conexiones para futura expansión de métricas (resultado actualmente no usado)

      // EN: Record connection query duration
      // ES: Registrar duración de consulta de conexiones
      const dbQueryDuration = process.hrtime(dbQueryStartTime);
      const dbQueryDurationInSeconds = dbQueryDuration[0] + dbQueryDuration[1] / 1e9;
      recordDbQueryDuration('db_connections', dbQueryDurationInSeconds);

      return { available, allocated, held };
    } finally {
      // EN: Always release query runner to avoid connection leaks
      // ES: Siempre liberar query runner para evitar fugas de conexiones
      await queryRunner.release();
    }
  }
}
