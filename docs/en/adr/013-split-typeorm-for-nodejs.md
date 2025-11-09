# ADR-013: TypeORM Selection for piloto-NodeJs

**Status:** Accepted

**Date:** 2024-12-05

**Deciders:** Tech Lead, NodeJs Team Lead

**Technical Story:** Selecting ORM/data access layer for piloto-NodeJs with TypeScript type safety

---

## Context

The piloto-NodeJs implementation (TypeScript + MySQL) needs a data access layer to:

- Map database tables to TypeScript classes
- Provide type-safe queries
- Manage database migrations
- Handle transactions and pessimistic locking
- Support complex queries (JOINs, aggregations)

Forces at play:

- **Type safety**: TypeScript requires compile-time type checking for queries
- **Migrations**: Need schema versioning and migration management
- **Pessimistic locking**: Must support `FOR UPDATE SKIP LOCKED` for slot allocation
- **Team familiarity**: Team familiar with ORMs (Sequelize, Mongoose)
- **TypeScript integration**: ORM must provide excellent TypeScript support
- **Performance**: ORM overhead acceptable if not excessive (~20ms vs 1ms for raw SQL)

---

## Decision

Use TypeORM 0.3+ as the data access layer specifically for piloto-NodeJs:

**Key Features:**

1. **Entity Decorators**: Define schema in TypeScript classes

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

2. **Migrations**: Version-controlled schema changes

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

3. **QueryBuilder**: Type-safe complex queries

   ```typescript
   const allocatedCount = await this.daySlotRepo
     .createQueryBuilder('slot')
     .where('slot.day = :day', { day })
     .andWhere('slot.dept_id_hex = :deptIdHex', { deptIdHex })
     .andWhere('slot.allocated = true')
     .getCount();
   ```

4. **Pessimistic Locking**: `FOR UPDATE SKIP LOCKED` support

   ```typescript
   const slot = await queryRunner.manager
     .createQueryBuilder(DaySlot, 'slot')
     .where('slot.day = :day', { day })
     .andWhere('slot.dept_id_hex = :deptIdHex', { deptIdHex })
     .andWhere('slot.allocated = false')
     .setLock('pessimistic_write_or_fail') // FOR UPDATE SKIP LOCKED
     .getOne();
   ```

5. **Transactions**: Explicit transaction control

   ```typescript
   const queryRunner = this.dataSource.createQueryRunner();
   await queryRunner.connect();
   await queryRunner.startTransaction();
   try {
     // Multiple operations
     await queryRunner.commitTransaction();
   } catch (err) {
     await queryRunner.rollbackTransaction();
     throw err;
   } finally {
     await queryRunner.release();
   }
   ```

**Patterns Used:**

- **Data Mapper Pattern** (not Active Record): Separates entities from persistence logic
- **Repository Pattern**: `Repository<DaySlot>` for CRUD operations
- **Query Runner**: Low-level transaction control

---

## Consequences

### Positive Consequences

- **Type safety**: TypeScript compiler catches query errors at build time
- **Migration management**: Automatic generation from entity changes + manual control
- **Developer productivity**: Less boilerplate than raw SQL
- **Entity relationships**: Easy to define and query (if needed in future)
- **Multiple databases**: Can switch to PostgreSQL/SQL Server with minimal changes
- **Active development**: TypeORM 0.3+ is actively maintained

### Negative Consequences

- **Performance overhead**: ~20ms per query vs ~1ms for Dapper (raw SQL)
  - Acceptable for this workload (max 100 req/s)
  - Mitigated by connection pooling and query optimization
- **Complexity**: Learning curve for QueryBuilder and migrations
- **Migration bugs**: Auto-generated migrations sometimes need manual fixes
- **Bundle size**: Adds ~500KB to node_modules (not a concern for backend)

### Neutral Consequences

- **Two patterns**: Supports both Active Record and Data Mapper (we use Data Mapper)
- **Eager/Lazy loading**: Must be explicit to avoid N+1 queries (good practice)

---

## Alternatives Considered

### Alternative 1: Prisma

**Pros:**

- Modern TypeScript-first ORM
- Auto-generated type-safe client from schema
- Excellent migrations workflow
- Great developer experience

**Cons:**

- No support for `FOR UPDATE SKIP LOCKED` in Prisma 4.x
- Less control over raw SQL queries
- Opinionated schema format (Prisma schema language)

**Why rejected:** Lack of `FOR UPDATE SKIP LOCKED` is a dealbreaker for slot allocation.

### Alternative 2: Sequelize

**Pros:**

- Popular, mature ORM
- Supports MySQL, PostgreSQL, SQL Server
- Good migration support

**Cons:**

- Weaker TypeScript support than TypeORM (added later)
- Active Record pattern only (no Data Mapper)
- Less intuitive API for complex queries

**Why rejected:** TypeORM has better TypeScript integration and more flexible patterns.

### Alternative 3: Knex.js (Query Builder, not ORM)

**Pros:**

- Lightweight query builder
- Excellent migration support
- No ORM overhead
- Fine-grained control over SQL

**Cons:**

- No entity models (manual mapping)
- No type safety for queries (unless using Kysely wrapper)
- More boilerplate code

**Why rejected for piloto-NodeJs:** Prefer ORM for productivity (Dapper approach used in piloto-Net, see [ADR-020](020-split-dapper-for-dotnet.md)).

### Alternative 4: Raw MySQL Driver (mysql2)

**Pros:**

- Maximum performance (~1ms queries)
- Full control over SQL
- Minimal dependencies

**Cons:**

- No type safety (manual typing required)
- No migration framework (must write scripts)
- Much more boilerplate

**Why rejected:** Too low-level for TypeScript project (used in piloto-Net with Dapper).

---

## Implementation Notes

**Project Setup:**

```bash
npm install typeorm mysql2 reflect-metadata
```

**Configuration:**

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
  synchronize: false, // NEVER use in production
  logging: process.env.NODE_ENV === 'development',
  extra: {
    connectionLimit: 10,
  },
});
```

**Migration Workflow:**

```bash
# Generate migration from entity changes
npm run typeorm:migration:generate -- -n CreateDaySlots

# Run pending migrations
npm run typeorm:migration:run

# Revert last migration
npm run typeorm:migration:revert
```

**Service Example (Data Mapper Pattern):**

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
      // Find available slot with pessimistic lock
      const slot = await queryRunner.manager
        .createQueryBuilder(DaySlot, 'slot')
        .where('slot.day = :day', { day })
        .andWhere('slot.dept_id_hex = :deptIdHex', { deptIdHex })
        .andWhere('slot.allocated = false')
        .setLock('pessimistic_write_or_fail')
        .getOne();

      if (!slot) throw new Error('No slots available');

      // Allocate slot
      slot.allocated = true;
      slot.employeeId = employeeId;
      await queryRunner.manager.save(slot);

      // Insert audit event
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

**Performance Note:**

TypeORM adds ~15-20ms overhead per query compared to raw SQL. For this workload (max 100 req/s, p95 < 100ms target), this is acceptable trade-off for developer productivity.

**Timeline:**

- Day 1: Install TypeORM, configure data source
- Day 2: Define entity models with decorators
- Day 3: Generate and run initial migrations
- Day 4: Implement repository pattern in services
- Day 5: Add pessimistic locking queries
- Day 6: Test transactions and error handling

**Dependencies:**

- [ADR-012](012-split-mysql-for-nodejs.md) - MySQL as database for piloto-NodeJs

---

## Related Decisions

- [ADR-012](012-split-mysql-for-nodejs.md) - MySQL database selection
- [ADR-020](020-split-dapper-for-dotnet.md) - Dapper micro-ORM for piloto-Net
- [ADR-005](005-use-pessimistic-locking.md) - Pessimistic locking strategy

---

## References

- [TypeORM Documentation](https://typeorm.io/)
- [TypeORM Migrations Guide](https://typeorm.io/#/migrations)
- [TypeORM Pessimistic Locking](https://typeorm.io/#/select-query-builder/locking)
- [TypeORM Data Mapper Pattern](https://typeorm.io/#/active-record-data-mapper/what-is-the-data-mapper-pattern)
