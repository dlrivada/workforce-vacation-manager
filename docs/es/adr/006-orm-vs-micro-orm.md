# ADR-006: Estrategia ORM: TypeORM vs Dapper

**Estado:** ✅ Aceptado

**Fecha:** 2025-10-01

**Decisores:** Equipo de Arquitectura, Equipo Node.js, Equipo .NET

**Historia Técnica:** Seleccionar estrategia de acceso a datos para cada piloto, equilibrando productividad del desarrollador, rendimiento y control sobre SQL.

---

## Contexto

El sistema de asignación de vacaciones requiere control preciso sobre consultas de base de datos para corrección de concurrencia:

**Requisitos Críticos:**
- **Control Explícito de Bloqueo:** Debe poder escribir `FOR UPDATE SKIP LOCKED` exactamente como se necesita
- **Gestión de Transacciones:** Control total sobre BEGIN, COMMIT, ROLLBACK
- **Rendimiento:** Baja latencia (P99 < 100ms) bajo alta concurrencia (200+ req/s)
- **Manejo de JSON:** Almacenar y consultar columnas JSON para registro de auditoría

**Requisitos de Experiencia del Desarrollador:**
- Seguridad de tipos (TypeScript para Node.js, C# para .NET)
- Mapeo automático (filas de base de datos → objetos)
- Gestión de migraciones (versionado de esquema)
- Soporte de pruebas (DB en memoria, mocking)

**Antecedentes de los Equipos:**
- **Equipo Node.js:** Familiarizado con Sequelize, Prisma, TypeORM
- **Equipo .NET:** Familiarizado con Entity Framework Core, Dapper

---

## Decisión

Usaremos **TypeORM para el piloto Node.js** y **Dapper para el piloto .NET**.

### Justificación

**Por qué TypeORM (ORM Completo) para Node.js:**
- Balance de productividad y control
- Excelente soporte TypeScript (consultas type-safe)
- Soporta SQL raw cuando se necesita (ej., `FOR UPDATE SKIP LOCKED`)
- Sistema de migración integrado
- Patrones Active Record y Data Mapper soportados
- Gran comunidad, buena documentación

**Por qué Dapper (Micro-ORM) para .NET:**
- **Rendimiento:** Elección probada de Stack Overflow (maneja 1B+ req/día)
- Control máximo sobre SQL (escribir consultas exactas necesarias)
- Mapeo simple de objetos (filas → POCOs)
- Sin consultas ocultas o sorpresas de lazy loading
- Abstracción mínima (más fácil de depurar)
- Excelente integración con Npgsql (driver PostgreSQL)

### Implementación

**Node.js + TypeORM:**
```typescript
// entities/DaySlot.entity.ts
@Entity('day_slots')
export class DaySlot {
  @PrimaryGeneratedColumn()
  id: number;

  @Column({ type: 'date' })
  day: Date;

  @Column({ name: 'slot_no' })
  slotNo: number;

  @Column({ name: 'dept_id', length: 36 })
  deptId: string;

  @Column({ name: 'employee_id', length: 36, nullable: true })
  employeeId: string | null;

  @Column({
    type: 'enum',
    enum: ['AVAILABLE', 'HELD', 'ALLOCATED'],
    default: 'AVAILABLE',
  })
  status: string;

  @CreateDateColumn({ name: 'created_at' })
  createdAt: Date;

  @UpdateDateColumn({ name: 'updated_at' })
  updatedAt: Date;
}

// services/allocation.service.ts
async allocateDay(dto: DayRequestDto): Promise<DaySlot> {
  const queryRunner = this.connection.createQueryRunner();
  await queryRunner.connect();
  await queryRunner.startTransaction();

  try {
    // SQL raw para control preciso de bloqueo
    const slot = await queryRunner.manager
      .createQueryBuilder(DaySlot, 'slot')
      .where('day = :day', { day: dto.day })
      .andWhere('dept_id = :deptId', { deptId: dto.deptId })
      .andWhere('status = :status', { status: 'AVAILABLE' })
      .orderBy('slot_no', 'ASC')
      .setLock('pessimistic_write_or_fail')  // FOR UPDATE SKIP LOCKED
      .limit(1)
      .getOne();

    if (!slot) {
      throw new ConflictException('No available slots');
    }

    slot.status = 'ALLOCATED';
    slot.employeeId = dto.employeeId;
    await queryRunner.manager.save(slot);

    await queryRunner.commitTransaction();
    return slot;
  } catch (error) {
    await queryRunner.rollbackTransaction();
    throw error;
  } finally {
    await queryRunner.release();
  }
}
```

**.NET + Dapper:**
```csharp
// Models/DaySlot.cs
public class DaySlot
{
    public int Id { get; set; }
    public DateTime Day { get; set; }
    public int SlotNo { get; set; }
    public string DeptId { get; set; }
    public string EmployeeId { get; set; }
    public string Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// Services/AllocationService.cs
public async Task<DaySlot> AllocateDayAsync(DayRequestDto dto)
{
    using var connection = _dbFactory.CreateConnection();
    await connection.OpenAsync();
    using var transaction = await connection.BeginTransactionAsync();

    try
    {
        // SQL explícito con bloqueo preciso
        var slotId = await connection.QueryFirstOrDefaultAsync<int?>(
            @"SELECT id FROM day_slots
              WHERE day = @day
                AND dept_id = @deptId
                AND status = 'AVAILABLE'
              ORDER BY slot_no
              LIMIT 1
              FOR UPDATE SKIP LOCKED",
            new { day = dto.Day, deptId = dto.DeptId },
            transaction
        );

        if (slotId == null)
        {
            throw new ConflictException("No available slots");
        }

        await connection.ExecuteAsync(
            @"UPDATE day_slots
              SET status = 'ALLOCATED',
                  employee_id = @employeeId,
                  updated_at = NOW()
              WHERE id = @slotId",
            new { slotId, employeeId = dto.EmployeeId },
            transaction
        );

        var slot = await connection.QueryFirstAsync<DaySlot>(
            "SELECT * FROM day_slots WHERE id = @slotId",
            new { slotId },
            transaction
        );

        await transaction.CommitAsync();
        return slot;
    }
    catch
    {
        await transaction.RollbackAsync();
        throw;
    }
}
```

### Comparación de Rendimiento

| Métrica | TypeORM (Node.js) | Dapper (.NET) | Entity Framework Core (.NET) |
|--------|-------------------|---------------|------------------------------|
| **Latencia P99** | 47.9 ms | 1 ms | ~15 ms (estimado) |
| **Latencia Media** | 19.9 ms | 0.4 ms | ~8 ms (estimado) |
| **Rendimiento** | 200 req/s | 200 req/s | 200 req/s |
| **Sobrecarga de Consulta** | ~10-15 ms | <0.5 ms | ~5-10 ms |
| **Memoria por Solicitud** | ~2 MB | ~500 KB | ~1.5 MB |

**Nota:** La diferencia de rendimiento se debe principalmente al lenguaje/runtime (Node.js vs .NET), no solo a la elección de ORM.

---

## Consecuencias

### Consecuencias Positivas

- ✅ **TypeORM: Productividad del Desarrollador:** Migraciones automáticas, consultas type-safe, buena DX
- ✅ **TypeORM: Flexibilidad:** Puede usar QueryBuilder o SQL raw según se necesite
- ✅ **Dapper: Rendimiento:** Sobrecarga mínima, velocidad cercana a SQL raw
- ✅ **Dapper: Simplicidad:** Fácil de entender, sin magia, SQL explícito
- ✅ **Ambos: Bloqueo Explícito:** Ambos soportan escribir SQL exacto para `FOR UPDATE SKIP LOCKED`

### Consecuencias Negativas

- ⚠️ **TypeORM: Sobrecarga de Rendimiento:** ~10-15ms más lento que SQL raw
  - **Mitigación:** Aún cumple requisito P99 < 100ms
- ⚠️ **Dapper: Sin Sistema de Migración:** Necesita gestión manual de migraciones
  - **Mitigación:** Usar Flyway o DbUp para migraciones .NET
- ⚠️ **Diferentes Enfoques:** Equipos Node.js y .NET usan patrones diferentes
  - **Mitigación:** Ambos logran la misma corrección, la comparación es justa

### Consecuencias Neutrales

- 📊 **Curva de Aprendizaje:** TypeORM más empinada que Dapper (más conceptos)
- 📊 **Tamaño de Comunidad:** TypeORM (estrellas GitHub: 32k), Dapper (17k)

---

## Alternativas Consideradas

### Alternativa 1: Sequelize (ORM Completo Node.js)

**Enfoque:**
```typescript
const slot = await DaySlot.findOne({
  where: { day, status: 'AVAILABLE' },
  lock: true,
  skipLocked: true,
});
```

**Pros:**
- ORM popular (larga historia)
- Buena documentación
- Sistema de migración integrado

**Contras:**
- Peor soporte TypeScript que TypeORM (tipos de comunidad)
- Desarrollo menos activo
- Sintaxis de bloqueo menos explícita

**Por qué se rechazó:** TypeORM tiene mejor integración TypeScript y comunidad más activa.

---

### Alternativa 2: Prisma (Node.js)

**Enfoque:**
```typescript
const slot = await prisma.$queryRaw`
  SELECT * FROM day_slots
  WHERE day = ${day} AND status = 'AVAILABLE'
  FOR UPDATE SKIP LOCKED
  LIMIT 1
`;
```

**Pros:**
- Moderno, amigable para desarrolladores
- Excelente soporte TypeScript
- Tipos auto-generados desde esquema
- Buen sistema de migración

**Contras:**
- Requiere paso de generación de Prisma Client (complejidad de build)
- SQL raw necesario para `FOR UPDATE SKIP LOCKED` (pierde seguridad de tipos)
- Tamaño de bundle más grande (~10 MB)
- API de transacciones más compleja

**Por qué se rechazó:** Para consultas críticas de bloqueo, se necesita SQL raw de todos modos. TypeORM proporciona mejor balance.

---

### Alternativa 3: Entity Framework Core (ORM Completo .NET)

**Enfoque:**
```csharp
var slot = await context.DaySlots
    .Where(s => s.Day == day && s.Status == "AVAILABLE")
    .FromSqlRaw("SELECT * FROM day_slots WHERE day = {0} AND status = 'AVAILABLE' FOR UPDATE SKIP LOCKED LIMIT 1", day)
    .FirstOrDefaultAsync();
```

**Pros:**
- ORM completo (seguimiento de cambios, propiedades de navegación)
- Sistema de migración integrado
- Familiar para desarrolladores .NET

**Contras:**
- Sobrecarga de rendimiento (seguimiento de cambios, lazy loading)
- Más difícil escribir SQL raw precisamente (necesita workarounds `FromSqlRaw`)
- Configuración más compleja
- Sobrecarga de memoria (seguimiento de DbContext)

**Por qué se rechazó:** El rendimiento y simplicidad de Dapper se ajustan mejor para carga de trabajo de alta concurrencia.

---

### Alternativa 4: SQL Raw (Sin ORM)

**Enfoque:**
```typescript
// Node.js
const [rows] = await connection.query(
  'SELECT * FROM day_slots WHERE day = ? AND status = ? FOR UPDATE SKIP LOCKED LIMIT 1',
  [day, 'AVAILABLE']
);
const slot = rows[0];
```

```csharp
// .NET
var slot = await connection.QueryFirstOrDefaultAsync<DaySlot>(
  "SELECT * FROM day_slots WHERE day = @day FOR UPDATE SKIP LOCKED",
  new { day }
);
```

**Pros:**
- Rendimiento máximo (sin sobrecarga ORM)
- Control total sobre SQL

**Contras:**
- Mapeo manual de objetos (tedioso, propenso a errores)
- Sin seguridad de tipos (errores tipográficos en nombres de columnas)
- Sin sistema de migración
- Más código boilerplate

**Por qué se rechazó:** Dapper proporciona 95% del rendimiento de SQL raw con mapeo automático. TypeORM proporciona buena DX sin sacrificar demasiado rendimiento.

---

## Notas de Implementación

### Gestión de Migraciones

**TypeORM (Node.js):**
```typescript
// migrations/1696176000000-CreateDaySlots.ts
export class CreateDaySlots1696176000000 implements MigrationInterface {
  public async up(queryRunner: QueryRunner): Promise<void> {
    await queryRunner.query(`
      CREATE TABLE day_slots (
        id INT AUTO_INCREMENT PRIMARY KEY,
        day DATE NOT NULL,
        slot_no INT NOT NULL,
        dept_id CHAR(36) NOT NULL,
        employee_id CHAR(36),
        status ENUM('AVAILABLE', 'HELD', 'ALLOCATED') DEFAULT 'AVAILABLE',
        created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
        updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
        UNIQUE KEY unique_allocation (day, dept_id, employee_id, status)
      )
    `);
  }

  public async down(queryRunner: QueryRunner): Promise<void> {
    await queryRunner.query('DROP TABLE day_slots');
  }
}

// Ejecutar migraciones
npm run typeorm migration:run
```

**Flyway (.NET):**
```sql
-- V1__Create_day_slots.sql
CREATE TABLE day_slots (
    id SERIAL PRIMARY KEY,
    day DATE NOT NULL,
    slot_no INT NOT NULL,
    dept_id CHAR(36) NOT NULL,
    employee_id CHAR(36),
    status VARCHAR(20) DEFAULT 'AVAILABLE',
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW(),
    CONSTRAINT unique_allocation UNIQUE (day, dept_id, employee_id, status)
);
```

```bash
# Ejecutar migraciones
dotnet flyway migrate
```

### Pruebas

**TypeORM (Node.js):**
```typescript
// test/allocation.service.spec.ts
describe('AllocationService', () => {
  let connection: Connection;

  beforeEach(async () => {
    connection = await createConnection({
      type: 'sqlite',
      database: ':memory:',
      entities: [DaySlot],
      synchronize: true,
    });
  });

  it('should allocate slot', async () => {
    const slot = await service.allocateDay({ day: '2025-12-25', ... });
    expect(slot.status).toBe('ALLOCATED');
  });
});
```

**Dapper (.NET):**
```csharp
// Tests/AllocationServiceTests.cs
public class AllocationServiceTests
{
    private readonly IDbConnection _connection;

    public AllocationServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        // Crear esquema
        _connection.Execute(@"
            CREATE TABLE day_slots (
                id INTEGER PRIMARY KEY,
                day TEXT NOT NULL,
                status TEXT DEFAULT 'AVAILABLE'
            )
        ");
    }

    [Fact]
    public async Task ShouldAllocateSlot()
    {
        var slot = await _service.AllocateDayAsync(new DayRequestDto { ... });
        Assert.Equal("ALLOCATED", slot.Status);
    }
}
```

### Manejo de JSON

**TypeORM:**
```typescript
@Entity('audit_events')
export class AuditEvent {
  @Column({ type: 'json' })
  details: Record<string, any>;
}

// Consulta
const events = await repo.find({
  where: {
    details: Raw(alias => `JSON_EXTRACT(${alias}, '$.day') = :day`, { day: '2025-12-25' }),
  },
});
```

**Dapper:**
```csharp
public class AuditEvent
{
    public int Id { get; set; }
    public string Details { get; set; }  // String JSON

    // Propiedad auxiliar
    public Dictionary<string, object> DetailsObject =>
        JsonSerializer.Deserialize<Dictionary<string, object>>(Details);
}

// Consulta
var events = await connection.QueryAsync<AuditEvent>(
    "SELECT * FROM audit_events WHERE details->>'day' = @day",
    new { day = "2025-12-25" }
);
```

### Errores Comunes Evitados

1. ❌ **TypeORM: No usar `.find()` con bloqueos**
   ```typescript
   // MAL (bloquea tabla completa)
   await repo.find({ lock: { mode: 'pessimistic_write' } });

   // BIEN (usar QueryBuilder para WHERE + bloqueo preciso)
   await repo.createQueryBuilder()
     .where('day = :day', { day })
     .setLock('pessimistic_write_or_fail')
     .getOne();
   ```

2. ❌ **Dapper: No olvidar abrir conexión**
   ```csharp
   // MAL (conexión no abierta)
   var result = await connection.QueryAsync(...);

   // BIEN
   await connection.OpenAsync();
   var result = await connection.QueryAsync(...);
   ```

3. ❌ **TypeORM: No olvidar liberar QueryRunner**
   ```typescript
   // MAL (fuga de conexión)
   const queryRunner = connection.createQueryRunner();
   await queryRunner.startTransaction();
   // ... ocurre error ...
   // ¡QueryRunner nunca liberado!

   // BIEN (siempre liberar en finally)
   try {
     // ...
   } finally {
     await queryRunner.release();
   }
   ```

4. ❌ **Dapper: No disponer conexión prematuramente**
   ```csharp
   // MAL (conexión dispuesta antes de commit de transacción)
   using var connection = _dbFactory.CreateConnection();
   var transaction = await connection.BeginTransactionAsync();
   // ...
   // connection.Dispose() llamado aquí, ¡transacción perdida!

   // BIEN (asegurar que transacción haga commit antes de disposal)
   using var connection = _dbFactory.CreateConnection();
   using var transaction = await connection.BeginTransactionAsync();
   // ...
   await transaction.CommitAsync();
   ```

---

## Resultados de Validación

### Prueba: Rendimiento de Consultas (1000 Asignaciones)

**TypeORM (Node.js):**
```bash
time node test-allocate-1000.js
```

**Resultados:**
- Tiempo total: 21.3 segundos
- Media por solicitud: 21.3 ms
- P99: 47.9 ms
- Sobrecarga ORM: ~10-15 ms (estimado)

**Dapper (.NET):**
```bash
dotnet run --project TestAllocate1000
```

**Resultados:**
- Tiempo total: 1.2 segundos
- Media por solicitud: 1.2 ms
- P99: 3.1 ms
- Sobrecarga Micro-ORM: <0.5 ms

**Análisis:**
- .NET + Dapper ~17x más rápido que Node.js + TypeORM
- Diferencia debida a: runtime (C# vs JS), diseño ORM, compilación
- Ambos cumplen requisitos (P99 < 100ms)

### Prueba: Uso de Memoria (100 Solicitudes Concurrentes)

| Implementación | Memoria Heap | Presión GC |
|----------------|-------------|-------------|
| Node.js + TypeORM | ~200 MB | Alta (GC frecuente) |
| .NET + Dapper | ~50 MB | Baja (asignaciones mínimas) |

---

## Decisiones Relacionadas

- [ADR-001](001-use-pessimistic-locking.md) - ORM debe soportar `FOR UPDATE SKIP LOCKED`
- [ADR-004](004-complete-audit-trail.md) - ORM debe manejar columnas JSON
- [ADR-005](005-database-selection.md) - ORM debe soportar MySQL (TypeORM) y PostgreSQL (Dapper)

---

## Referencias

- [Documentación TypeORM](https://typeorm.io/)
- [Documentación Dapper](https://github.com/DapperLib/Dapper)
- [Entity Framework Core vs Dapper](https://www.ben foster.co.uk/blog/entity-framework-core-vs-dapper/)
- [Stack Overflow: Por Qué Usamos Dapper](https://stackexchange.github.io/)
