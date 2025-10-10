/**
 * EN: TypeORM DataSource configuration for MySQL database connection
 * EN: Defines connection settings and entity mappings
 *
 * ES: Configuración de DataSource de TypeORM para conexión a base de datos MySQL
 * ES: Define ajustes de conexión y mapeos de entidades
 */

import 'reflect-metadata';

import { DataSource } from 'typeorm';
import { DaySlot } from './entities/day-slot.entity.js';
import { IdempotencyKey } from './entities/idempotency-key.entity.js';
import { AuditEvent } from './entities/audit-event.entity.js';
import { CompetitionDay } from './entities/competition-day.entity.js';

const isDev = process.env.NODE_ENV !== 'production';
const sync = process.env.DB_SYNC === '1';

// EN: Entity classes for TypeORM to manage
// ES: Clases de entidad para que TypeORM gestione
const entities = [DaySlot, IdempotencyKey, AuditEvent, CompetitionDay];

// EN: Migration files (run manually for controlled schema changes)
// ES: Archivos de migración (ejecutar manualmente para cambios controlados de schema)
const migrations: any[] = [];

/**
 * EN: TypeORM DataSource instance
 * EN: Manages database connections and entity mappings
 *
 * ES: Instancia de DataSource de TypeORM
 * ES: Gestiona conexiones a base de datos y mapeos de entidades
 */
const AppDataSource = new DataSource({
  type: 'mysql',

  // EN: Connection settings from environment variables
  // ES: Ajustes de conexión desde variables de entorno
  host: process.env.DB_HOST ?? (process.env.NODE_ENV === 'test' ? 'localhost' : 'mysql'),
  port: +(process.env.DB_PORT ?? 3306),
  username: process.env.DB_USER ?? 'app',
  password: process.env.DB_PASSWORD ?? 'app',
  database: process.env.DB_NAME ?? 'vacations',

  entities: entities,
  migrations: migrations,

  // EN: Synchronize schema automatically (disabled in production for safety)
  // ES: Sincronizar schema automáticamente (deshabilitado en producción por seguridad)
  synchronize: sync,

  // EN: Logging level based on environment
  // ES: Nivel de logging basado en entorno
  logging: isDev ? ['query', 'error'] : ['error'],
});

export default AppDataSource;
