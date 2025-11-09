# ADR-013: Selección de TypeORM para piloto-NodeJs

**Estado:** Aceptado

**Fecha:** 2024-12-05

**Decisores:** Tech Lead, NodeJs Team Lead

**Historia Técnica:** Seleccionar capa de acceso a datos/ORM para piloto-NodeJs con seguridad de tipos TypeScript

---

## Contexto

La implementación piloto-NodeJs (TypeScript + MySQL) necesita una capa de acceso a datos para:

- Mapear tablas de base de datos a clases TypeScript
- Proporcionar consultas con seguridad de tipos
- Gestionar migraciones de base de datos
- Manejar transacciones y bloqueo pesimista
- Soportar consultas complejas (JOINs, agregaciones)

Fuerzas en juego:

- **Seguridad de tipos**: TypeScript requiere verificación de tipos en tiempo de compilación para consultas
- **Migraciones**: Necesita versionado de schema y gestión de migraciones
- **Bloqueo pesimista**: Debe soportar `FOR UPDATE SKIP LOCKED` para asignación de slots
- **Familiaridad del equipo**: Equipo familiarizado con ORMs (Sequelize, Mongoose)
- **Integración con TypeScript**: ORM debe proporcionar excelente soporte TypeScript
- **Rendimiento**: Overhead de ORM aceptable si no es excesivo (~20ms vs 1ms para SQL puro)

---

## Decisión

Usar TypeORM 0.3+ como capa de acceso a datos específicamente para piloto-NodeJs:

**Características Clave:**

1. **Decoradores de Entidad**: Definir schema en clases TypeScript

   ```typescript
   @Entity('day_slots')
   export class DaySlot {
     @PrimaryGeneratedColumn()
     id: number;

     @Column('date')
     day: string;

     @Column({ name: 'dept_id_hex', length: 32 })
     deptIdHex: string;

     @Column({ name: 'slot_index' })
     slotIndex: number;

     @Column({ default: false })
     allocated: boolean;

     @Column({ name: 'employee_id', nullable: true, length: 32 })
     employeeId: string | null;
   }
   ```

2. **Migraciones**: Cambios de schema controlados por versión

   ```typescript
   // migrations/1638000000000-CreateDaySlots.ts
   export class CreateDaySlots1638000000000 implements MigrationInterface {
     async up(queryRunner: QueryRunner): Promise<void> {
       await queryRunner.createTable(new Table({
         name: 'day_slots',
         columns: [
           { name: 'id', type: 'int', isPrimary: true, isGenerated: true },
           { name: 'day', type: 'date' },
           { name: 'dept_id_hex', type: 'varchar', length: '32' },
           // ...
         ],
       }));
     }
   }
   ```

3. **QueryBuilder**: Consultas complejas con seguridad de tipos

   ```typescript
   const allocatedCount = await this.daySlotRepo
     .createQueryBuilder('slot')
     .where('slot.day = :day', { day })
     .andWhere('slot.dept_id_hex = :deptIdHex', { deptIdHex })
     .andWhere('slot.allocated = true')
     .getCount();
   ```

4. **Bloqueo Pesimista**: Soporte para `FOR UPDATE SKIP LOCKED`

   ```typescript
   const slot = await queryRunner.manager
     .createQueryBuilder(DaySlot, 'slot')
     .where('slot.day = :day', { day })
     .andWhere('slot.dept_id_hex = :deptIdHex', { deptIdHex })
     .andWhere('slot.allocated = false')
     .setLock('pessimistic_write_or_fail') // FOR UPDATE SKIP LOCKED
     .getOne();
   ```

5. **Transacciones**: Control de transacciones explícito

   ```typescript
   const queryRunner = this.dataSource.createQueryRunner();
   await queryRunner.connect();
   await queryRunner.startTransaction();
   try {
     // Múltiples operaciones
     await queryRunner.commitTransaction();
   } catch (err) {
     await queryRunner.rollbackTransaction();
     throw err;
   } finally {
     await queryRunner.release();
   }
   ```

**Patrones Usados:**

- **Patrón Data Mapper** (no Active Record): Separa entidades de lógica de persistencia
- **Patrón Repository**: `Repository<DaySlot>` para operaciones CRUD
- **Query Runner**: Control de transacciones de bajo nivel

---

## Consecuencias

### Consecuencias Positivas

- **Seguridad de tipos**: El compilador TypeScript detecta errores de consulta en tiempo de build
- **Gestión de migraciones**: Generación automática desde cambios de entidad + control manual
- **Productividad del desarrollador**: Menos boilerplate que SQL puro
- **Relaciones de entidades**: Fácil de definir y consultar (si se necesita en futuro)
- **Múltiples bases de datos**: Se puede cambiar a PostgreSQL/SQL Server con cambios mínimos
- **Desarrollo activo**: TypeORM 0.3+ se mantiene activamente

### Consecuencias Negativas

- **Overhead de rendimiento**: ~20ms por consulta vs ~1ms para Dapper (SQL puro)
  - Aceptable para esta carga de trabajo (máx 100 req/s)
  - Mitigado por connection pooling y optimización de consultas
- **Complejidad**: Curva de aprendizaje para QueryBuilder y migraciones
- **Bugs de migración**: Migraciones auto-generadas a veces necesitan correcciones manuales
- **Tamaño de bundle**: Añade ~500KB a node_modules (no es preocupación para backend)

### Consecuencias Neutrales

- **Dos patrones**: Soporta tanto Active Record como Data Mapper (usamos Data Mapper)
- **Eager/Lazy loading**: Debe ser explícito para evitar consultas N+1 (buena práctica)

---

## Alternativas Consideradas

### Alternativa 1: Prisma

**Pros:**

- ORM moderno TypeScript-first
- Cliente type-safe auto-generado desde schema
- Excelente flujo de trabajo de migraciones
- Gran experiencia de desarrollador

**Contras:**

- Sin soporte para `FOR UPDATE SKIP LOCKED` en Prisma 4.x
- Menos control sobre consultas SQL puras
- Formato de schema opinado (lenguaje schema Prisma)

**Por qué se rechazó:** Falta de `FOR UPDATE SKIP LOCKED` es un dealbreaker para asignación de slots.

### Alternativa 2: Sequelize

**Pros:**

- ORM popular y maduro
- Soporta MySQL, PostgreSQL, SQL Server
- Buen soporte de migraciones

**Contras:**

- Soporte TypeScript más débil que TypeORM (añadido después)
- Solo patrón Active Record (sin Data Mapper)
- API menos intuitiva para consultas complejas

**Por qué se rechazó:** TypeORM tiene mejor integración TypeScript y patrones más flexibles.

### Alternativa 3: Knex.js (Query Builder, no ORM)

**Pros:**

- Query builder ligero
- Excelente soporte de migraciones
- Sin overhead de ORM
- Control fino sobre SQL

**Contras:**

- Sin modelos de entidad (mapeo manual)
- Sin seguridad de tipos para consultas (a menos que use wrapper Kysely)
- Más código boilerplate

**Por qué se rechazó para piloto-NodeJs:** Preferir ORM por productividad (enfoque Dapper usado en piloto-Net, ver [ADR-020](020-split-dapper-for-dotnet.md)).

### Alternativa 4: Driver MySQL Puro (mysql2)

**Pros:**

- Máximo rendimiento (~1ms consultas)
- Control total sobre SQL
- Dependencias mínimas

**Contras:**

- Sin seguridad de tipos (tipado manual requerido)
- Sin framework de migraciones (debe escribir scripts)
- Mucho más boilerplate

**Por qué se rechazó:** Demasiado bajo nivel para proyecto TypeScript (usado en piloto-Net con Dapper).

---

## Notas de Implementación

**Configuración del Proyecto:**

```bash
npm install typeorm mysql2 reflect-metadata
```

**Configuración:**

```typescript
// ormconfig.ts
import { DataSource } from 'typeorm';

export const AppDataSource = new DataSource({
  type: 'mysql',
  host: process.env.DB_HOST || 'localhost',
  port: parseInt(process.env.DB_PORT || '3306'),
  username: process.env.DB_USER || 'app',
  password: process.env.DB_PASS || 'app',
  database: process.env.DB_NAME || 'vacations',
  entities: ['src/models/**/*.ts'],
  migrations: ['src/migrations/**/*.ts'],
  synchronize: false, // NUNCA usar en producción
  logging: process.env.NODE_ENV === 'development',
  extra: {
    connectionLimit: 10,
  },
});
```

**Flujo de Trabajo de Migraciones:**

```bash
# Generar migración desde cambios de entidad
npm run typeorm:migration:generate -- -n CreateDaySlots

# Ejecutar migraciones pendientes
npm run typeorm:migration:run

# Revertir última migración
npm run typeorm:migration:revert
```

**Ejemplo de Servicio (Patrón Data Mapper):**

```typescript
import { Repository } from 'typeorm';
import { DaySlot } from '../models/DaySlot';

export class VacationService {
  constructor(
    private daySlotRepo: Repository<DaySlot>,
    private auditRepo: Repository<AuditEvent>
  ) {}

  async allocateDay(employeeId: string, day: string, deptIdHex: string): Promise<DaySlot> {
    const queryRunner = this.daySlotRepo.manager.connection.createQueryRunner();
    await queryRunner.connect();
    await queryRunner.startTransaction();

    try {
      // Encontrar slot disponible con bloqueo pesimista
      const slot = await queryRunner.manager
        .createQueryBuilder(DaySlot, 'slot')
        .where('slot.day = :day', { day })
        .andWhere('slot.dept_id_hex = :deptIdHex', { deptIdHex })
        .andWhere('slot.allocated = false')
        .setLock('pessimistic_write_or_fail')
        .getOne();

      if (!slot) throw new Error('No slots available');

      // Asignar slot
      slot.allocated = true;
      slot.employeeId = employeeId;
      await queryRunner.manager.save(slot);

      // Insertar evento de auditoría
      await queryRunner.manager.insert(AuditEvent, {
        correlationId: uuidv4(),
        action: 'allocate_day',
        payload: { employeeId, day, deptIdHex },
      });

      await queryRunner.commitTransaction();
      return slot;
    } catch (err) {
      await queryRunner.rollbackTransaction();
      throw err;
    } finally {
      await queryRunner.release();
    }
  }
}
```

**Nota de Rendimiento:**

TypeORM añade ~15-20ms overhead por consulta comparado con SQL puro. Para esta carga de trabajo (máx 100 req/s, objetivo p95 < 100ms), este es un trade-off aceptable por productividad del desarrollador.

**Cronograma:**

- Día 1: Instalar TypeORM, configurar data source
- Día 2: Definir modelos de entidad con decoradores
- Día 3: Generar y ejecutar migraciones iniciales
- Día 4: Implementar patrón repository en servicios
- Día 5: Añadir consultas de bloqueo pesimista
- Día 6: Testear transacciones y manejo de errores

**Dependencias:**

- [ADR-012](012-split-mysql-for-nodejs.md) - MySQL como base de datos para piloto-NodeJs

---

## Decisiones Relacionadas

- [ADR-012](012-split-mysql-for-nodejs.md) - Selección de base de datos MySQL
- [ADR-020](020-split-dapper-for-dotnet.md) - Micro-ORM Dapper para piloto-Net
- [ADR-005](005-use-pessimistic-locking.md) - Estrategia de bloqueo pesimista

---

## Referencias

- [Documentación de TypeORM](https://typeorm.io/)
- [Guía de Migraciones de TypeORM](https://typeorm.io/#/migrations)
- [Bloqueo Pesimista de TypeORM](https://typeorm.io/#/select-query-builder/locking)
- [Patrón Data Mapper de TypeORM](https://typeorm.io/#/active-record-data-mapper/what-is-the-data-mapper-pattern)
