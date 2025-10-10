using Npgsql;
using VacationApi.Models;

namespace VacationApi.Data;

/// <summary>
/// EN: Database initialization service for schema creation and data bootstrapping
/// EN: Creates tables with indexes and populates initial vacation slots
///
/// ES: Servicio de inicialización de base de datos para creación de schema y bootstrap de datos
/// ES: Crea tablas con índices y puebla slots de vacaciones iniciales
/// </summary>
public class DatabaseInitializer
{
    private readonly string _connectionString;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(string connectionString, ILogger<DatabaseInitializer> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    /// <summary>
    /// EN: Initializes database schema and bootstraps vacation slots
    /// EN: Creates tables if they don't exist and populates slots for current and next year
    ///
    /// ES: Inicializa schema de base de datos y bootstrapea slots de vacaciones
    /// ES: Crea tablas si no existen y puebla slots para año actual y siguiente
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            // EN: Create database schema
            // ES: Crear schema de base de datos
            await CreateTablesAsync(connection);

            // EN: Bootstrap vacation slots for current and next year
            // ES: Bootstrap de slots de vacaciones para año actual y siguiente
            await BootstrapSlotsAsync(connection);

            _logger.LogInformation("Database initialized successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize database");
            throw;
        }
    }

    /// <summary>
    /// EN: Creates database tables and indexes
    /// EN: Schema is compatible with Node.js pilot for cross-platform testing
    ///
    /// ES: Crea tablas e índices de base de datos
    /// ES: Schema es compatible con piloto Node.js para pruebas multi-plataforma
    /// </summary>
    private static async Task CreateTablesAsync(NpgsqlConnection connection)
    {
        // EN: day_slots table - stores vacation slot allocations
        // ES: tabla day_slots - almacena asignaciones de slots de vacaciones
        await ExecuteNonQueryAsync(connection, @"
            CREATE TABLE IF NOT EXISTS day_slots (
                id SERIAL PRIMARY KEY,
                period_id TEXT NOT NULL,
                dept_id TEXT NOT NULL,
                day TEXT NOT NULL,
                slot_no INTEGER NOT NULL DEFAULT 1,
                status TEXT NOT NULL DEFAULT 'AVAILABLE',
                employee_id TEXT NULL,
                held_until TIMESTAMP NULL,
                created_at TIMESTAMP NOT NULL DEFAULT NOW(),
                updated_at TIMESTAMP NOT NULL DEFAULT NOW()
            );");

        // EN: Unique index prevents duplicate slots for same day/slot_no
        // ES: Índice único previene slots duplicados para mismo día/slot_no
        await ExecuteNonQueryAsync(connection, @"
            CREATE UNIQUE INDEX IF NOT EXISTS idx_day_slots_unique
            ON day_slots(period_id, dept_id, day, slot_no);");

        // EN: Index for fast day lookups
        // ES: Índice para búsquedas rápidas por día
        await ExecuteNonQueryAsync(connection, @"
            CREATE INDEX IF NOT EXISTS idx_day_slots_day
            ON day_slots(day);");

        // EN: Index for status filtering
        // ES: Índice para filtrado por estado
        await ExecuteNonQueryAsync(connection, @"
            CREATE INDEX IF NOT EXISTS idx_day_slots_status
            ON day_slots(status);");

        // EN: Composite index optimizes availability queries
        // ES: Índice compuesto optimiza consultas de disponibilidad
        await ExecuteNonQueryAsync(connection, @"
            CREATE INDEX IF NOT EXISTS idx_day_slots_availability
            ON day_slots(period_id, dept_id, day, status);");

        // EN: Covering index to speed up ORDER BY slot_no after availability filtering
        // ES: Índice cubriente para acelerar ORDER BY slot_no tras filtrar disponibilidad
        await ExecuteNonQueryAsync(connection, @"
            CREATE INDEX IF NOT EXISTS idx_day_slots_availability_slotno
            ON day_slots(period_id, dept_id, day, status, slot_no);");

        // EN: Partial index for the most common query (available slots only)
        // ES: Índice parcial para la consulta más común (solo slots AVAILABLE)
        await ExecuteNonQueryAsync(connection, @"
            CREATE INDEX IF NOT EXISTS idx_day_slots_available_partial
            ON day_slots(period_id, dept_id, day)
            WHERE status = 'AVAILABLE';");

        // EN: audit_events table - immutable audit log
        // ES: tabla audit_events - log de auditoría inmutable
        await ExecuteNonQueryAsync(connection, @"
            CREATE TABLE IF NOT EXISTS audit_events (
                id SERIAL PRIMARY KEY,
                trace_id TEXT NOT NULL,
                request_id TEXT NOT NULL,
                type TEXT NOT NULL,
                period_id TEXT,
                dept_id TEXT,
                day TEXT,
                data TEXT,
                created_at TIMESTAMP NOT NULL DEFAULT NOW()
            );");

        // EN: Index for distributed tracing queries
        // ES: Índice para consultas de rastreo distribuido
        await ExecuteNonQueryAsync(connection, @"
            CREATE INDEX IF NOT EXISTS idx_audit_trace
            ON audit_events(trace_id);");

        // EN: Index to speed up time-range queries on audit log
        // ES: Índice para acelerar consultas por rango de tiempo en el log de auditoría
        await ExecuteNonQueryAsync(connection, @"
            CREATE INDEX IF NOT EXISTS idx_audit_created_at
            ON audit_events(created_at);");

        // EN: Index to filter by event type quickly
        // ES: Índice para filtrar rápidamente por tipo de evento
        await ExecuteNonQueryAsync(connection, @"
            CREATE INDEX IF NOT EXISTS idx_audit_type
            ON audit_events(type);");

        // EN: idempotency_keys table - prevents duplicate processing on retry
        // ES: tabla idempotency_keys - previene procesamiento duplicado en reintento
        await ExecuteNonQueryAsync(connection, @"
            CREATE TABLE IF NOT EXISTS idempotency_keys (
                id SERIAL PRIMARY KEY,
                scope TEXT NOT NULL,
                key TEXT NOT NULL,
                status_code INTEGER,
                response_json TEXT,
                created_at TIMESTAMP NOT NULL DEFAULT NOW()
            );");

        // EN: Unique index enforces idempotency constraint
        // ES: Índice único fuerza constraint de idempotencia
        await ExecuteNonQueryAsync(connection, @"
            CREATE UNIQUE INDEX IF NOT EXISTS idx_idempotency_unique
            ON idempotency_keys(scope, key);");

        // EN: Index to allow efficient purge of old idempotency records
        // ES: Índice para permitir purga eficiente de claves de idempotencia antiguas
        await ExecuteNonQueryAsync(connection, @"
            CREATE INDEX IF NOT EXISTS idx_idempotency_created_at
            ON idempotency_keys(created_at);");
    }

    /// <summary>
    /// EN: Bootstraps vacation slots for current and next year
    /// EN: Creates 3 slots per day for fair distribution among employees
    ///
    /// ES: Bootstrapea slots de vacaciones para año actual y siguiente
    /// ES: Crea 3 slots por día para distribución justa entre empleados
    /// </summary>
    private async Task BootstrapSlotsAsync(NpgsqlConnection connection)
    {
        var currentYear = DateTime.Now.Year;
        var nextYear = currentYear + 1;

        _logger.LogInformation("Bootstrapping vacation slots for years {CurrentYear} and {NextYear}", currentYear, nextYear);

        // EN: Use transaction for atomic slot creation
        // ES: Usar transacción para creación atómica de slots
        using var transaction = await connection.BeginTransactionAsync();
        try
        {
            // EN: Check if slots already exist to avoid duplicates
            // ES: Verificar si slots ya existen para evitar duplicados
            var countQuery = "SELECT COUNT(*) FROM day_slots WHERE day LIKE @yearPattern";

            using var countCmd = new NpgsqlCommand(countQuery, connection, transaction);
            countCmd.Parameters.AddWithValue("yearPattern", $"{currentYear}-%");
            var existingCount = Convert.ToInt64(await countCmd.ExecuteScalarAsync());

            if (existingCount > 0)
            {
                _logger.LogInformation("Slots already exist for year {Year}, skipping bootstrap", currentYear);
                await transaction.RollbackAsync();
                return;
            }

            // EN: Configuration: 3 slots per day
            // ES: Configuración: 3 slots por día
            var slotsPerDay = 3;
            var standardPeriodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
            var standardDeptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

            var totalDays = 0;
            foreach (var year in new[] { currentYear, nextYear })
            {
                var startDate = new DateTime(year, 1, 1);
                var endDate = new DateTime(year, 12, 31);

                for (var date = startDate; date <= endDate; date = date.AddDays(1))
                {
                    var dayString = date.ToString("yyyy-MM-dd");
                    var now = DateTime.UtcNow;

                    for (var slotNo = 1; slotNo <= slotsPerDay; slotNo++)
                    {
                        var insertQuery = @"
                            INSERT INTO day_slots
                            (period_id, dept_id, day, slot_no, status, employee_id, held_until, created_at, updated_at)
                            VALUES (@periodId, @deptId, @day, @slotNo, 'AVAILABLE', NULL, NULL, @now, @now)
                            ON CONFLICT (period_id, dept_id, day, slot_no) DO NOTHING";

                        using var cmd = new NpgsqlCommand(insertQuery, connection, transaction);
                        cmd.Parameters.AddWithValue("periodId", standardPeriodId);
                        cmd.Parameters.AddWithValue("deptId", standardDeptId);
                        cmd.Parameters.AddWithValue("day", dayString);
                        cmd.Parameters.AddWithValue("slotNo", slotNo);
                        cmd.Parameters.AddWithValue("now", now);

                        await cmd.ExecuteNonQueryAsync();
                    }
                    totalDays++;
                }
            }

            await transaction.CommitAsync();

            var totalSlots = totalDays * slotsPerDay;
            _logger.LogInformation("Successfully bootstrapped {TotalSlots} vacation slots for {TotalDays} days ({CurrentYear}-{NextYear})",
                totalSlots, totalDays, currentYear, nextYear);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Failed to bootstrap vacation slots");
            throw;
        }
    }

    /// <summary>
    /// EN: Executes non-query SQL statement
    /// ES: Ejecuta sentencia SQL que no retorna datos
    /// </summary>
    private static async Task ExecuteNonQueryAsync(NpgsqlConnection connection, string sql)
    {
        using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
