# ADR-018: Selección de PostgreSQL para piloto-Net

**Estado:** Aceptado

**Fecha:** 2025-01-08

**Decisores:** Tech Lead, .NET Team Lead, Database Architect

**Historia Técnica:** Seleccionar base de datos relacional para implementación piloto-Net con características avanzadas

---

## Contexto

La implementación piloto-Net necesita un sistema de gestión de base de datos relacional (RDBMS) para almacenar:

- Day slots (capacidad por departamento y día)
- Eventos de auditoría (complete audit trail con datos estructurados)
- Claves de idempotencia (prevenir peticiones duplicadas)
- Datos de empleados (para testing)

Fuerzas en juego:

- **Oportunidad de aprendizaje**: El equipo quiere explorar base de datos open-source moderna
- **Bloqueo pesimista**: Debe soportar `FOR UPDATE SKIP LOCKED` para asignación de slots
- **Transacciones ACID**: Requerido para idempotencia y consistencia
- **Compatibilidad con Npgsql**: Debe funcionar bien con Npgsql (driver PostgreSQL .NET)
- **Características avanzadas**: Equipo interesado en JSONB, MVCC e indexación avanzada
- **Observabilidad**: Exporter de Prometheus disponible para monitoreo

Para contexto general de evaluación de bases de datos en todos los pilotos, consultar documentación de arquitectura del proyecto.

---

## Decisión

Usar PostgreSQL 16+ específicamente para piloto-Net:

**Versión:** PostgreSQL 16.0+ (última estable)

**Características Clave Aprovechadas:**

1. **FOR UPDATE SKIP LOCKED**: Bloqueo pesimista sin bloqueo para asignación concurrente de slots

   ```sql
   SELECT * FROM day_slots
   WHERE day = '2026-01-15' AND dept_id_hex = 'aaa...' AND allocated = false
   FOR UPDATE SKIP LOCKED
   LIMIT 1;
   ```

2. **Transacciones ACID**: Operaciones atómicas multi-statement

   ```csharp
   await using var transaction = await connection.BeginTransactionAsync();
   try {
     // Verificar clave idempotencia, asignar slot, insertar evento auditoría
     await transaction.CommitAsync();
   } catch {
     await transaction.RollbackAsync();
     throw;
   }
   ```

3. **Columnas JSONB**: Almacenamiento y consulta eficiente de datos estructurados

   ```sql
   CREATE TABLE audit_events (
     id SERIAL PRIMARY KEY,
     payload JSONB,
     -- Consultar con: WHERE payload @> '{"action": "allocate_day"}'
   );
   ```

4. **MVCC (Multi-Version Concurrency Control)**: Concurrencia de lectura superior
   - Los lectores nunca bloquean escritores
   - Los escritores nunca bloquean lectores
   - Mejor rendimiento bajo carga concurrente

5. **Indexación Avanzada**: Índices GIN para JSONB, índices parciales, índices de expresión

   ```sql
   CREATE INDEX idx_audit_action ON audit_events USING GIN (payload);
   CREATE INDEX idx_allocated ON day_slots(day, dept_id_hex) WHERE NOT allocated;
   ```

**Configuración Docker:**

```yaml
# docker-compose.yml
services:
  postgres:
    image: postgres:16
    environment:
      POSTGRES_DB: vacations
      POSTGRES_USER: app
      POSTGRES_PASSWORD: app
    ports:
      - "5432:5432"
    volumes:
      - postgres-data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U app -d vacations"]
      interval: 10s
      timeout: 5s
      retries: 5
```

**Observabilidad:**

- **Prometheus Exporter**: `prometheuscommunity/postgres-exporter` extrae métricas
- **Métricas expuestas**: Conexiones, transacciones/seg, tasa de aciertos de caché, tamaños de tabla, rendimiento de consultas

---

## Consecuencias

### Consecuencias Positivas

- **MVCC superior**: Mejor concurrencia de lectura que MySQL (sin bloqueos de lectura)
- **JSONB avanzado**: Consulta rápida de datos estructurados con índices GIN y operador `@>`
- **Índices parciales**: Indexar solo slots no asignados (`WHERE NOT allocated`) para eficiencia
- **Excelente driver Npgsql**: Soporte .NET de primera clase con async/await en todo
- **Oportunidad de aprendizaje**: Equipo aprende base de datos open-source moderna y popular
- **Licencia permisiva**: Licencia PostgreSQL (más permisiva que GPL de MySQL)
- **Mejor búsqueda full-text**: Superior a MySQL para escenarios de búsqueda de texto (si se necesita después)

### Consecuencias Negativas

- **Curva de aprendizaje del equipo**: Equipo menos familiarizado con PostgreSQL (mitigado por buena documentación)
- **Dialecto SQL diferente**: Diferencias menores de sintaxis con MySQL (ej., `SERIAL` vs `AUTO_INCREMENT`)
- **Complejidad de configuración**: Más opciones de ajuste que MySQL (puede ser abrumador)
- **Overhead de vacuum**: MVCC requiere VACUUM periódico para limpieza (automático pero vale la pena monitorear)

### Consecuencias Neutrales

- **Sensibilidad a mayúsculas**: PostgreSQL convierte identificadores sin comillas a minúsculas (usar comillas para mayúsculas mixtas)
- **Concepto de schema**: PostgreSQL tiene schemas (por defecto: `public`), MySQL usa databases
- **Connection pooling**: Necesita configurar pool en Npgsql (igual que MySQL con TypeORM)

---

## Alternativas Consideradas

Para evaluación integral de MongoDB vs MySQL vs PostgreSQL, consultar documentación de arquitectura del proyecto.

### Alternativa 1: MySQL 8.0+

**Pros:**

- Equipo muy familiarizado (sin curva de aprendizaje)
- Excelente soporte TypeORM
- Probado en producción

**Contras:**

- Características JSONB menos avanzadas
- Bloqueo tradicional (más bloqueo que MVCC)
- Licencia GPL

**Por qué se rechazó para piloto-Net:** Equipo quiere aprender características avanzadas de PostgreSQL. MySQL se usa en piloto-NodeJs en su lugar (ver [ADR-012](012-split-mysql-for-nodejs.md)).

### Alternativa 2: SQL Server (Microsoft SQL Server)

**Pros:**

- Integración nativa con .NET (SqlClient)
- Excelente tooling (SSMS, SQL Profiler)
- Equipo puede estar familiarizado desde trabajo enterprise

**Contras:**

- Licencia costosa (incluso Express tiene limitaciones)
- Mayor uso de recursos
- Sin equivalente a `FOR UPDATE SKIP LOCKED` (necesitaría bloqueo a nivel de aplicación)

**Por qué se rechazó:** No open-source, costos de licencia y falta de soporte `SKIP LOCKED`.

### Alternativa 3: SQLite

**Pros:**

- Embebido (sin servidor)
- Configuración cero
- Excelente para testing

**Contras:**

- Escritor único (terrible para asignación concurrente de slots)
- Sin acceso de red (no puede conectar desde múltiples contenedores)
- No listo para producción para esta carga de trabajo

**Por qué se rechazó:** No adecuado para escenario concurrente multi-usuario.

---

## Notas de Implementación

**Configuración Npgsql:**

```csharp
// appsettings.json
{
  "ConnectionStrings": {
    "VacationsDb": "Host=localhost;Port=5432;Database=vacations;Username=app;Password=app;Pooling=true;MinPoolSize=5;MaxPoolSize=20;"
  }
}

// Startup.cs (no usado, ya que usamos Dapper)
// Solo para referencia:
services.AddDbContext<VacationDbContext>(options =>
    options.UseNpgsql(Configuration.GetConnectionString("VacationsDb")));
```

**Dapper con Npgsql:**

```csharp
using Npgsql;

await using var connection = new NpgsqlConnection(_connectionString);
await connection.OpenAsync();

const string sql = @"
  SELECT * FROM day_slots
  WHERE day = @Day AND dept_id_hex = @DeptIdHex AND NOT allocated
  FOR UPDATE SKIP LOCKED
  LIMIT 1";

var slot = await connection.QuerySingleOrDefaultAsync<DaySlot>(sql, new { Day = day, DeptIdHex = deptIdHex });
```

**Inicialización de Schema (enfoque Dapper):**

```csharp
// src/Api/Data/DatabaseInitializer.cs
const string createTableSql = @"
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

await connection.ExecuteAsync(createTableSql);
```

**Auditoría JSONB:**

```sql
CREATE TABLE audit_events (
  id SERIAL PRIMARY KEY,
  correlation_id VARCHAR(64) NOT NULL,
  action VARCHAR(64) NOT NULL,
  payload JSONB NOT NULL,
  created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_correlation ON audit_events(correlation_id);
CREATE INDEX idx_payload ON audit_events USING GIN (payload);

-- Ejemplo de consulta: Encontrar todas las asignaciones para departamento 'aaa...'
SELECT * FROM audit_events
WHERE payload @> '{"deptIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}';
```

**Healthcheck de Docker:**

```yaml
api:
  depends_on:
    postgres:
      condition: service_healthy
```

**Cronograma:**

- Día 1: Configurar contenedor PostgreSQL y configuración Npgsql
- Día 2: Crear schema con DatabaseInitializer (enfoque Dapper)
- Día 3: Implementar consultas de bloqueo pesimista con `FOR UPDATE SKIP LOCKED`
- Día 4: Añadir auditoría JSONB con índices GIN
- Día 5: Configurar Prometheus exporter para métricas de PostgreSQL
- Día 6: Testear asignación concurrente de slots con Artillery

**Dependencias:**

- Evaluación general de base de datos (ver documentación de arquitectura)
- [ADR-020](020-split-dapper-for-dotnet.md) - Dapper como micro-ORM para acceso a PostgreSQL

---

## Decisiones Relacionadas

- Evaluación de selección de base de datos en todos los pilotos (ver documentación de arquitectura)
- [ADR-012](012-split-mysql-for-nodejs.md) - MySQL para piloto-NodeJs
- [ADR-020](020-split-dapper-for-dotnet.md) - Dapper para acceso a datos
- [ADR-005](005-use-pessimistic-locking.md) - Estrategia de bloqueo pesimista

---

## Referencias

- [Documentación de PostgreSQL 16](https://www.postgresql.org/docs/16/index.html)
- [PostgreSQL FOR UPDATE SKIP LOCKED](https://www.postgresql.org/docs/16/sql-select.html#SQL-FOR-UPDATE-SHARE)
- [Documentación de Npgsql](https://www.npgsql.org/doc/index.html)
- [Operadores JSONB de PostgreSQL](https://www.postgresql.org/docs/16/functions-json.html)
- [MVCC de PostgreSQL Explicado](https://www.postgresql.org/docs/16/mvcc-intro.html)
