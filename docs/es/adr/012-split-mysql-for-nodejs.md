# ADR-012: Selección de MySQL para piloto-NodeJs

**Estado:** Aceptado

**Fecha:** 2024-11-10

**Decisores:** Tech Lead, Database Architect, NodeJs Team

**Historia Técnica:** Seleccionar base de datos relacional para implementación piloto-NodeJs

---

## Contexto

La implementación piloto-NodeJs necesita un sistema de gestión de base de datos relacional (RDBMS) para almacenar:

- Day slots (capacidad por departamento y día)
- Eventos de auditoría (complete audit trail)
- Claves de idempotencia (prevenir peticiones duplicadas)
- Datos de empleados (para testing)

Fuerzas en juego:

- **Familiaridad del equipo**: El equipo tiene amplia experiencia con MySQL
- **Bloqueo pesimista**: Debe soportar `FOR UPDATE SKIP LOCKED` para asignación de slots
- **Transacciones ACID**: Requerido para idempotencia y consistencia
- **Compatibilidad con TypeORM**: Debe funcionar bien con TypeORM (ORM de piloto-NodeJs)
- **Disponibilidad en Docker**: Fácil de ejecutar en Docker para desarrollo
- **Observabilidad**: Exporter de Prometheus disponible para monitoreo

---

## Decisión

Usar MySQL 8.0+ con motor de almacenamiento InnoDB específicamente para piloto-NodeJs:

**Versión:** MySQL 8.0.22+ (8.0.22 se usa en docker-compose por estabilidad)

**Motor de Almacenamiento:** InnoDB (por defecto, proporciona transacciones ACID y bloqueo a nivel de fila)

**Características Clave Aprovechadas:**

1. **FOR UPDATE SKIP LOCKED**: Previene contención durante asignación concurrente de slots

   ```sql
   SELECT * FROM day_slots
   WHERE day = '2026-01-15' AND dept_id_hex = 'aaa...' AND allocated = 0
   FOR UPDATE SKIP LOCKED
   LIMIT 1;
   ```

2. **Transacciones ACID**: Asegura idempotencia y consistencia

   ```typescript
   await queryRunner.startTransaction();
   try {
     // Verificar clave idempotencia, asignar slot, insertar evento auditoría
     await queryRunner.commitTransaction();
   } catch (err) {
     await queryRunner.rollbackTransaction();
     throw err;
   }
   ```

3. **Columnas JSON**: Almacenar datos estructurados en eventos de auditoría

   ```sql
   CREATE TABLE audit_events (
     id INT AUTO_INCREMENT PRIMARY KEY,
     payload JSON,
     -- ...
   );
   ```

4. **Índices**: Índices B-tree para búsquedas rápidas

   ```sql
   CREATE INDEX idx_day_dept ON day_slots(day, dept_id_hex);
   CREATE INDEX idx_correlation ON audit_events(correlation_id);
   ```

**Configuración Docker:**

```yaml
# docker-compose.yml
services:
  mysql:
    image: mysql:8.0.22
    environment:
      MYSQL_ROOT_PASSWORD: root
      MYSQL_DATABASE: vacations
      MYSQL_USER: app
      MYSQL_PASSWORD: app
    ports:
      - "3306:3306"
    volumes:
      - mysql-data:/var/lib/mysql
    healthcheck:
      test: ["CMD", "mysqladmin", "ping", "-h", "localhost"]
      interval: 10s
      timeout: 5s
      retries: 5
```

**Observabilidad:**

- **Prometheus Exporter**: `prom/mysqld-exporter` extrae métricas de MySQL
- **Métricas expuestas**: Conexiones, consultas/seg, consultas lentas, lag de replicación (si aplica)

---

## Consecuencias

### Consecuencias Positivas

- **Productividad del equipo**: Desarrolladores ya familiarizados con MySQL (sin curva de aprendizaje)
- **Ecosistema maduro**: Excelente documentación, tooling y soporte de comunidad
- **Compatibilidad con TypeORM**: Soporte de primera clase en TypeORM con driver MySQL
- **FOR UPDATE SKIP LOCKED**: Crítico para asignación de slots sin bloqueo
- **Rendimiento probado**: MySQL maneja miles de TPS en cargas de trabajo similares
- **Desarrollo local fácil**: Simple `docker-compose up` para base de datos
- **Buena observabilidad**: Exporter de Prometheus proporciona métricas detalladas

### Consecuencias Negativas

- **Indexación JSON limitada**: Indexación JSON de MySQL menos potente que PostgreSQL JSONB
- **Sensibilidad a mayúsculas**: Nombres de tabla sensibles a mayúsculas en Linux, no en Windows (requiere disciplina)
- **Complejidad de replicación**: Configuración de replicación MySQL más compleja que PostgreSQL
- **Preocupaciones de licencia**: MySQL es GPL (propiedad de Oracle), pero no es problema para herramienta interna

### Consecuencias Neutrales

- **Elección de motor de almacenamiento**: Debe usar InnoDB (MyISAM no soporta transacciones)
- **Connection pooling**: Necesita configurar tamaño de pool en TypeORM (no automático)

---

## Alternativas Consideradas

### Alternativa 1: PostgreSQL 16+

**Pros:**

- Indexación y consulta JSONB superior
- Mejor MVCC (Multi-Version Concurrency Control)
- Características más avanzadas (window functions, CTEs, full-text search)
- Licencia más permisiva (licencia PostgreSQL vs GPL)

**Contras:**

- Equipo menos familiarizado con PostgreSQL (curva de aprendizaje)
- Configuración Docker ligeramente más compleja
- Dialecto SQL diferente (diferencias menores)

**Por qué se rechazó para piloto-NodeJs:** Familiaridad del equipo con MySQL supera características avanzadas de PostgreSQL. PostgreSQL se usa en piloto-Net en su lugar (ver [ADR-018](018-split-postgresql-for-dotnet.md)).

### Alternativa 2: MongoDB (NoSQL)

**Pros:**

- Schema flexible (sin migraciones)
- Excelente para almacenamiento de documentos
- Fácil de escalar horizontalmente

**Contras:**

- Sin `FOR UPDATE SKIP LOCKED` (necesitaría bloqueo a nivel de aplicación)
- Transacciones añadidas solo en 4.0 (menos maduras)
- No ideal para datos relacionales (slots pertenecen a días y departamentos)

**Por qué se rechazó:** Asignación de slots es fundamentalmente relacional (usado en Pilot-0 para demostrar problemas).

### Alternativa 3: SQLite

**Pros:**

- Embebido (sin servidor separado)
- Configuración cero
- Perfecto para testing

**Contras:**

- Limitación de escritor único (malo para asignación concurrente de slots)
- Sin acceso de red (no puede conectar desde múltiples contenedores)
- No adecuado para producción

**Por qué se rechazó:** No adecuado para testing de carga de trabajo concurrente.

---

## Notas de Implementación

**Configuración TypeORM:**

```typescript
// ormconfig.ts
export default {
  type: 'mysql',
  host: process.env.DB_HOST || 'localhost',
  port: parseInt(process.env.DB_PORT || '3306'),
  username: process.env.DB_USER || 'app',
  password: process.env.DB_PASS || 'app',
  database: process.env.DB_NAME || 'vacations',
  entities: ['src/models/**/*.ts'],
  migrations: ['src/migrations/**/*.ts'],
  synchronize: false, // Usar migraciones en su lugar
  logging: process.env.NODE_ENV === 'development',
  extra: {
    connectionLimit: 10, // Tamaño de pool de conexiones
  },
};
```

**Migraciones:**

```bash
# Generar migración desde cambios de entidad
npm run typeorm:migration:generate -- -n CreateDaySlots

# Ejecutar migraciones pendientes
npm run typeorm:migration:run

# Revertir última migración
npm run typeorm:migration:revert
```

**Ejemplo FOR UPDATE SKIP LOCKED:**

```typescript
// Asignar slot atómicamente
const slot = await queryRunner.manager
  .createQueryBuilder(DaySlot, 'slot')
  .where('slot.day = :day', { day })
  .andWhere('slot.dept_id_hex = :deptIdHex', { deptIdHex })
  .andWhere('slot.allocated = 0')
  .setLock('pessimistic_write_or_fail') // FOR UPDATE SKIP LOCKED
  .getOne();
```

**Healthcheck de Docker:**

Asegura que API no inicie hasta que MySQL esté listo:

```yaml
api:
  depends_on:
    mysql:
      condition: service_healthy
```

**Cronograma:**

- Día 1: Configurar contenedor MySQL y configuración TypeORM
- Día 2: Crear modelos de entidad y migración inicial
- Día 3: Implementar consultas de bloqueo pesimista
- Día 4: Añadir Prometheus exporter para observabilidad
- Día 5: Testear asignación concurrente de slots con Artillery

**Dependencias:**

- [ADR-013](013-split-typeorm-for-nodejs.md) - TypeORM como capa de acceso a datos para MySQL

---

## Decisiones Relacionadas

- [ADR-018](018-split-postgresql-for-dotnet.md) - PostgreSQL para piloto-Net
- [ADR-013](013-split-typeorm-for-nodejs.md) - TypeORM para acceso a datos
- [ADR-005](005-use-pessimistic-locking.md) - Estrategia de bloqueo pesimista

---

## Referencias

- [Documentación de MySQL 8.0](https://dev.mysql.com/doc/refman/8.0/en/)
- [MySQL FOR UPDATE SKIP LOCKED](https://dev.mysql.com/doc/refman/8.0/en/innodb-locking-reads.html)
- [Soporte de MySQL en TypeORM](https://typeorm.io/#/connection-options/mysql--mariadb-connection-options)
- [Funciones JSON de MySQL](https://dev.mysql.com/doc/refman/8.0/en/json-functions.html)
