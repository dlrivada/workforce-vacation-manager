/**
 * MIDDLEWARE DE LOGGING (logging.middleware.ts)
 * ============================================
 *
 * Este middleware registra todas las peticiones HTTP que llegan a nuestra API.
 * Es esencial para debugging, monitoreo y auditoría.
 *
 * CONCEPTOS PARA JUNIORS:
 * - Middleware: Función que se ejecuta antes de procesar cada petición
 * - Structured Logging: Logs en formato JSON para facilitar análisis
 * - Development vs Production: Comportamientos diferentes según entorno
 */

import pino from 'pino'; // Librería de logging rápida y eficiente
import pinoHttp from 'pino-http'; // Middleware de pino para Express
import { APP_CONFIG } from '../config/app.config.js';

// ============================
// LOGGER BASE
// ============================
// Creamos el logger principal con el nivel configurado
// Niveles: 'debug' < 'info' < 'warn' < 'error'
const logger = pino({ level: APP_CONFIG.logLevel });

/**
 * FUNCIÓN FACTORY PARA CREAR EL MIDDLEWARE HTTP
 * ============================================
 *
 * Esta función crea el middleware de logging apropiado para el entorno.
 * En desarrollo usa formato "pretty" (colores y formato legible),
 * en producción usa JSON estructurado para herramientas de monitoreo.
 */
export function createHttpLogger() {
  // ============================
  // MODO DESARROLLO
  // ============================
  if (APP_CONFIG.isDevelopment) {
    try {
      // Intentar usar pino-pretty para logs más legibles en desarrollo
      // pino-pretty colorea y formatea los logs para hacerlos más fáciles de leer
      const prettyTransport = pino.transport({
        target: 'pino-pretty',
        options: {
          colorize: true, // Agregar colores
          translateTime: 'SYS:standard', // Formato de tiempo legible
        },
      });
      const devLogger = pino({ level: logger.level }, prettyTransport);
      return pinoHttp({ logger: devLogger });
    } catch {
      // Si pino-pretty no está instalado, usar el logger básico
      // Esto evita que la app se rompa si falta la dependencia opcional
      console.warn('⚠️ pino-pretty no disponible, usando logger básico');
      return pinoHttp({ logger: logger });
    }
  }

  // ============================
  // MODO PRODUCCIÓN
  // ============================
  // En producción usamos JSON puro para que herramientas como
  // Grafana, Elasticsearch, o CloudWatch puedan procesarlo fácilmente
  return pinoHttp({ logger: logger });
}
