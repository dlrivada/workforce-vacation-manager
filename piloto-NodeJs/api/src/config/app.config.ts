/**
 * EN: Application configuration settings
 * EN: Centralizes environment variables and default values
 *
 * ES: Ajustes de configuración de aplicación
 * ES: Centraliza variables de entorno y valores por defecto
 */

// EN: Demo constants for pilot project
// ES: Constantes de demo para proyecto piloto
export const DEMO_PERIOD_ID = 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa';
export const DEMO_DEPT_ID = 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb';

/**
 * EN: Main application configuration object
 * ES: Objeto de configuración principal de aplicación
 */
export const APP_CONFIG = {
  // EN: HTTP server port
  // ES: Puerto de servidor HTTP
  port: Number(process.env.PORT || 3000),

  // EN: Logging level
  // ES: Nivel de logging
  logLevel: process.env.LOG_LEVEL || 'info',

  // EN: Runtime environment
  // ES: Entorno de ejecución
  nodeEnv: process.env.NODE_ENV || 'development',

  // EN: Development mode flag
  // ES: Bandera de modo desarrollo
  isDevelopment: process.env.NODE_ENV !== 'production',
} as const;
