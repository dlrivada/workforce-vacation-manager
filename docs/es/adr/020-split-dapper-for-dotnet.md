# ADR-020: Micro-ORM Dapper para piloto-Net

**Estado:** Aceptado

**Fecha:** 2025-01-12

**Decisores:** Tech Lead, .NET Team Lead, Performance Engineer

**Historia Técnica:** Seleccionar capa de acceso a datos para piloto-Net con rendimiento como máxima prioridad

---

## Contexto

La implementación piloto-Net (.NET 9 + PostgreSQL) necesita una capa de acceso a datos para:

- Ejecutar consultas SQL y mapear resultados a objetos C#
- Proporcionar parámetros de consulta con seguridad de tipos
- Manejar transacciones y bloqueo pesimista
- Lograr máximo rendimiento (<5ms latencia de consulta en p95)
- Mantener control total sobre SQL generado

Fuerzas en juego:

- **Requisitos de rendimiento**: Objetivo <5ms latencia de consulta (vs ~20ms con EF Core)
- **Control**: Necesita control explícito sobre SQL para optimización
- **Simplicidad**: Evitar complejidad de ORM (lazy loading, change tracking, consultas N+1)
- **Seguridad de tipos**: El compilador C# debe detectar errores de mapeo
- **Preferencias del equipo**: Equipo .NET prefiere enfoque SQL-first
- **Sin migraciones**: Dispuesto a gestionar schema manualmente para mejor control

Para contexto general de evaluación de ORM en todos los pilotos, consultar documentación de arquitectura del proyecto.

---

## Decisión

Usar Dapper 2.1+ como micro-ORM específicamente para piloto-Net:

**Características Clave:**

- **Micro-ORM**: Abstracción mínima sobre ADO.NET
- **Escribir SQL, obtener objetos**: Desarrollador escribe SQL puro, Dapper mapea a POCOs C#
- **Sin framework de migraciones**: Schema gestionado manualmente (embebido en DatabaseInitializer.cs)
- **Sin change tracking**: Statements UPDATE explícitos requeridos
- **Rendimiento**: ~1ms latencia de consulta (igual que ADO.NET puro)

**Características Principales:**

1. **Mapeo Simple**: SQL a POCO

   ```csharp
   const string sql = "SELECT * FROM day_slots WHERE day = @Day AND dept_id_hex = @DeptIdHex";
   var slots = await connection.QueryAsync<DaySlot>(sql, new { Day = day, DeptIdHex = deptIdHex });
   ```

2. **Consultas Parametrizadas**: Prevención automática de inyección SQL

   ```csharp
   var slot = await connection.QuerySingleOrDefaultAsync<DaySlot>(
     "SELECT * FROM day_slots WHERE id = @Id",
     new { Id = slotId }
   );
   ```

3. **Transacciones**: Control de transacciones explícito

   ```csharp
   await using var connection = new NpgsqlConnection(_connectionString);
   await connection.OpenAsync();
   await using var transaction = await connection.BeginTransactionAsync();
   try {
     await connection.ExecuteAsync(insertSql, param, transaction);
     await connection.ExecuteAsync(updateSql, param, transaction);
     await transaction.CommitAsync();
   } catch {
     await transaction.RollbackAsync();
     throw;
   }
   ```

4. **Multi-mapping**: Consultas JOIN a múltiples objetos

   ```csharp
   const string sql = @"
     SELECT s.*, a.* FROM day_slots s
     INNER JOIN audit_events a ON s.id = a.slot_id
     WHERE s.day = @Day";

   var results = await connection.QueryAsync<DaySlot, AuditEvent, (DaySlot, AuditEvent)>(
     sql,
     (slot, audit) => (slot, audit),
     new { Day = day }
   );
   ```

5. **Operaciones Bulk**: Ejecutar múltiples statements eficientemente

   ```csharp
   const string sql = "INSERT INTO day_slots (day, dept_id_hex, slot_index) VALUES (@Day, @DeptIdHex, @SlotIndex)";
   await connection.ExecuteAsync(sql, slotsToInsert); // Batch automático
   ```

**Enfoque de Gestión de Schema:**

- **Sin framework de migraciones**: Schema definido en `src/Api/Data/DatabaseInitializer.cs`
- **SQL Idempotente**: Usar `CREATE TABLE IF NOT EXISTS`, `CREATE INDEX IF NOT EXISTS`
- **Ejecutar al inicio**: Tablas e índices creados automáticamente si faltan
- **Control de versiones**: Cambios de schema rastreados via commits git

```csharp
// src/Api/Data/DatabaseInitializer.cs
public static async Task InitializeSchemaAsync(string connectionString)
{
    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();

    const string createTablesSql = @"
      CREATE TABLE IF NOT EXISTS day_slots (
        id SERIAL PRIMARY KEY,
        day DATE NOT NULL,
        dept_id_hex VARCHAR(32) NOT NULL,
        slot_index INT NOT NULL,
        allocated BOOLEAN DEFAULT FALSE,
        employee_id VARCHAR(32),
        created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
      );

      CREATE INDEX IF NOT EXISTS idx_day_dept
        ON day_slots(day, dept_id_hex);

      CREATE INDEX IF NOT EXISTS idx_allocated
        ON day_slots(day, dept_id_hex)
        WHERE NOT allocated;
    ";

    await connection.ExecuteAsync(createTablesSql);
}
```

---

## Consecuencias

### Consecuencias Positivas

- **Excelente rendimiento**: ~1ms latencia de consulta (vs ~20ms con EF Core)
- **Control total de SQL**: Optimizar cada consulta para rendimiento
- **Simplicidad**: Sin magia de ORM, sin consultas ocultas, sin sorpresas
- **Ligero**: Dapper es ~150KB (vs ~10MB de EF Core)
- **Debugging fácil**: Ver SQL exacto siendo ejecutado
- **Sin consultas N+1**: Todas las consultas son explícitas
- **Seguridad de tipos**: Compilador verifica tipos de parámetros y mapeo POCO

### Consecuencias Negativas

- **SQL manual**: Más tipeo que ORM (escribir statements INSERT/UPDATE explícitamente)
- **Sin framework de migraciones**: Cambios de schema requieren SQL manual en DatabaseInitializer.cs
- **Sin tracking de relaciones**: Debe hacer JOIN manualmente de tablas relacionadas
- **Riesgo de drift de schema**: Base de datos y POCOs pueden desincronizarse (mitigado por tests de integración)
- **CRUD repetitivo**: Sin generación automática de CRUD (trade-off aceptable)

### Consecuencias Neutrales

- **SQL basado en strings**: SQL en strings (no verificado por tipos), pero parámetros son type-safe
- **Curva de aprendizaje**: Desarrolladores necesitan escribir buen SQL (equipo tiene habilidades SQL)

---

## Alternativas Consideradas

Para evaluación integral de ORM vs micro-ORM, consultar documentación de arquitectura del proyecto.

### Alternativa 1: Entity Framework Core 9

**Pros:**

- ORM completo con migraciones, change tracking, consultas LINQ
- Excelente tooling (migraciones, scaffolding, visualizadores de debugger)
- Soporte oficial de Microsoft
- Estándar de industria para .NET

**Contras:**

- ~20ms overhead por consulta (vs ~1ms para Dapper)
- Abstracción compleja (lazy loading, consultas N+1, overhead change tracking)
- Tamaño de bundle grande (~10MB vs 150KB)
- Puede generar SQL subóptimo

**Por qué se rechazó para piloto-Net:** Rendimiento es máxima prioridad; overhead de EF Core no es aceptable. Usado en muchas apps de producción, pero no aquí.

### Alternativa 2: NHibernate

**Pros:**

- ORM maduro con características avanzadas
- Buen soporte PostgreSQL
- Lenguaje de consulta potente (HQL)

**Contras:**

- Incluso más complejo que EF Core
- Curva de aprendizaje más pronunciada
- Menos .NET-idiomático que EF Core
- Overhead de rendimiento similar

**Por qué se rechazó:** Más complejo que EF Core sin beneficios de rendimiento.

### Alternativa 3: ADO.NET Puro (NpgsqlConnection + NpgsqlCommand)

**Pros:**

- Máximo rendimiento absoluto (~0.5ms consultas)
- Control total sobre todo
- Sin dependencias

**Contras:**

- Extremadamente verboso (loops manuales DataReader)
- Propenso a errores (conversión manual de tipos)
- Mucho más boilerplate

**Por qué se rechazó:** Dapper proporciona 99% del rendimiento de ADO.NET con 10% del boilerplate.

### Alternativa 4: RepoDB (ORM Híbrido)

**Pros:**

- Rendimiento similar a Dapper
- Algunas características de ORM (generación básica de CRUD)
- Patrón repository integrado

**Contras:**

- Menos maduro que Dapper
- Comunidad y ecosistema más pequeños
- Menos testeado en producción

**Por qué se rechazó:** Dapper es más maduro y ampliamente adoptado.

---

## Notas de Implementación

**Configuración del Proyecto:**

```bash
dotnet add package Dapper
dotnet add package Npgsql
```

**Ejemplo de Servicio:**

```csharp
public class VacationService
{
    private readonly string _connectionString;

    public VacationService(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("VacationsDb");
    }

    public async Task<DaySlot?> AllocateDayAsync(string employeeId, string day, string deptIdHex)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        try
        {
            // Encontrar slot disponible con bloqueo pesimista
            const string selectSql = @"
              SELECT * FROM day_slots
              WHERE day = @Day AND dept_id_hex = @DeptIdHex AND NOT allocated
              FOR UPDATE SKIP LOCKED
              LIMIT 1";

            var slot = await connection.QuerySingleOrDefaultAsync<DaySlot>(
                selectSql,
                new { Day = day, DeptIdHex = deptIdHex },
                transaction
            );

            if (slot == null) throw new NoSlotsAvailableException();

            // Actualizar slot
            const string updateSql = @"
              UPDATE day_slots
              SET allocated = true, employee_id = @EmployeeId
              WHERE id = @Id";

            await connection.ExecuteAsync(
                updateSql,
                new { EmployeeId = employeeId, Id = slot.Id },
                transaction
            );

            // Insertar evento de auditoría
            const string auditSql = @"
              INSERT INTO audit_events (correlation_id, action, payload)
              VALUES (@CorrelationId, @Action, @Payload::jsonb)";

            await connection.ExecuteAsync(
                auditSql,
                new {
                    CorrelationId = Guid.NewGuid().ToString(),
                    Action = "allocate_day",
                    Payload = JsonSerializer.Serialize(new { employeeId, day, deptIdHex })
                },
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
}
```

**Ejemplo de POCO:**

```csharp
public class DaySlot
{
    public int Id { get; set; }
    public DateTime Day { get; set; }
    public string DeptIdHex { get; set; } = "";
    public int SlotIndex { get; set; }
    public bool Allocated { get; set; }
    public string? EmployeeId { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

**Comparación de Rendimiento (tests de carga Artillery):**

- **Dapper (piloto-Net)**: latencia p95 ~3ms, throughput ~1000 req/s
- **TypeORM (piloto-NodeJs)**: latencia p95 ~25ms, throughput ~400 req/s
- **SQL Puro con Dapper**: Igual que Dapper (overhead negligible)

**Cronograma:**

- Día 1: Instalar Dapper y Npgsql
- Día 2: Crear DatabaseInitializer con SQL de schema
- Día 3: Implementar patrón repository con Dapper
- Día 4: Añadir manejo de transacciones y recuperación de errores
- Día 5: Implementar consultas FOR UPDATE SKIP LOCKED
- Día 6: Testing de rendimiento y optimización

**Dependencias:**

- [ADR-018](018-split-postgresql-for-dotnet.md) - PostgreSQL como base de datos
- Evaluación general de ORM (ver documentación de arquitectura)

---

## Decisiones Relacionadas

- Evaluación ORM vs micro-ORM en todos los pilotos (ver documentación de arquitectura)
- [ADR-018](018-split-postgresql-for-dotnet.md) - Selección de base de datos PostgreSQL
- [ADR-013](013-split-typeorm-for-nodejs.md) - TypeORM para piloto-NodeJs
- [ADR-005](005-use-pessimistic-locking.md) - Estrategia de bloqueo pesimista

---

## Referencias

- [Documentación de Dapper](https://github.com/DapperLib/Dapper)
- [Tutorial de Dapper](https://dapper-tutorial.net/)
- [Npgsql con Dapper](https://www.npgsql.org/doc/basic-usage.html)
- [Benchmarks de Rendimiento de Dapper](https://github.com/DapperLib/Dapper#performance)
- [Rendimiento Dapper vs EF Core](https://docs.microsoft.com/en-us/ef/core/performance/performance-diagnosis)
