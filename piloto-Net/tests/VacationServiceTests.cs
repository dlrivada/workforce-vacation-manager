using System;
using System.Threading.Tasks;
using Npgsql;
using Dapper;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using VacationApi.Models;
using VacationApi.Services;
using VacationApi.Domain.Repositories;
using VacationApi.Infrastructure.Repositories;
using LanguageExt;
using static LanguageExt.Prelude;

namespace Tests;

[Collection("Database collection")]
public class VacationServiceTests : IDisposable
{
    private readonly string _connectionString;
    private readonly VacationService _service;
    private readonly Mock<IDistributedCache> _cacheMock;
    private readonly Mock<ILogger<VacationService>> _loggerMock;

    public VacationServiceTests()
    {
        // Usar PostgreSQL del contenedor para tests de integración
        _connectionString = "Host=localhost;Port=5432;Database=vacations;Username=app;Password=app;Maximum Pool Size=20;Minimum Pool Size=2";

        _cacheMock = new Mock<IDistributedCache>();
        _loggerMock = new Mock<ILogger<VacationService>>();

        // EN: Create core service with repository for unit testing (no decorators)
        // ES: Crear servicio core con repositorio para tests unitarios (sin decoradores)
        IVacationRepository repository = new VacationRepository(_connectionString);
        _service = new VacationService(repository);

        // Limpiar datos de tests anteriores
        CleanupTestData().Wait();
    }

    private async Task CleanupTestData()
    {
        try
        {
            using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            // Limpiar slots de tests (incluyendo 2025 y 2026)
            await connection.ExecuteAsync("DELETE FROM day_slots WHERE day >= '2025-01-01' AND day < '2027-01-01'");
            // Limpiar todas las claves de idempotencia de allocations
            await connection.ExecuteAsync("DELETE FROM idempotency_keys WHERE scope = 'alloc-day'");
            await connection.ExecuteAsync("DELETE FROM idempotency_keys WHERE scope LIKE 'test-%'");
            await connection.ExecuteAsync("DELETE FROM audit_events WHERE type LIKE 'test.%'");
        }
        catch
        {
            // Ignorar errores de limpieza (puede ser que no existan datos)
        }
    }

    private void SeedSlots(string periodId, string deptId, string day, int count)
    {
        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();

        for (int i = 1; i <= count; i++)
        {
            connection.Execute(@"
                INSERT INTO day_slots (period_id, dept_id, day, slot_no, status, employee_id, held_until, created_at, updated_at)
                VALUES (@periodId, @deptId, @day, @slotNo, 'AVAILABLE', NULL, NULL, NOW(), NOW())
                ON CONFLICT (period_id, dept_id, day, slot_no) DO NOTHING",
                new { periodId, deptId, day, slotNo = i });
        }
    }

    [Fact]
    public async Task AllocateDayAsync_WhenSlotAvailable_ReturnsSuccess()
    {
        // Arrange
        var periodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        var deptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        var employeeId = "cccccccccccccccccccccccccccccccc";
        var day = "2025-01-15";

        SeedSlots(periodId, deptId, day, 3);

        var request = new DayRequest(periodId, deptId, employeeId, day);

        // Act
        var either = await _service.AllocateDayAsync(request);

        // Assert
        Assert.True(either.IsRight, "Expected Right (success) but got Left (error)");
        var result = either.Match(
            Right: r => r,
            Left: err => throw new Exception($"Unexpected error: {err.Message}")
        );
        Assert.Equal("SUCCESS", result.Status);
        Assert.NotNull(result.SlotId);
    }

    [Fact]
    public async Task AllocateDayAsync_WhenAllSlotsFull_ReturnsFull()
    {
        // Arrange
        var periodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        var deptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        var day = "2026-05-16";

        SeedSlots(periodId, deptId, day, 3);

        // Llenar todos los slots
        for (int i = 1; i <= 3; i++)
        {
            var empId = $"{i:D32}";
            var req = new DayRequest(periodId, deptId, empId, day);
            await _service.AllocateDayAsync(req);
        }

        // Intentar asignar uno más
        var request = new DayRequest(periodId, deptId, "44444444444444444444444444444444", day);

        // Act
        var either = await _service.AllocateDayAsync(request);

        // Assert
        Assert.True(either.IsRight, "Expected Right (success with FULL status) but got Left (error)");
        var result = either.Match(
            Right: r => r,
            Left: err => throw new Exception($"Unexpected error: {err.Message}")
        );
        Assert.Equal("FULL", result.Status);
        Assert.False(result.Success);
    }

    [Fact]
    public async Task AllocateDayAsync_WithInvalidDate_ReturnsInvalidDate()
    {
        // Arrange
        var request = new DayRequest(
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            "cccccccccccccccccccccccccccccccc",
            "not-a-date");

        // Act
        var either = await _service.AllocateDayAsync(request);

        // Assert
        Assert.True(either.IsLeft, "Expected Left (validation error) but got Right (success)");
        either.Match(
            Right: _ => throw new Exception("Expected INVALID_DATE error but got success"),
            Left: err => Assert.Contains("INVALID_DATE", err.Message)
        );
    }

    [Fact]
    public async Task AllocateDayAsync_WithInvalidIds_ReturnsInvalidId()
    {
        // Arrange
        var request = new DayRequest(
            "short",
            "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            "cccccccccccccccccccccccccccccccc",
            "2025-01-15");

        // Act
        var either = await _service.AllocateDayAsync(request);

        // Assert
        Assert.True(either.IsLeft, "Expected Left (validation error) but got Right (success)");
        either.Match(
            Right: _ => throw new Exception("Expected INVALID_ID error but got success"),
            Left: err => Assert.Contains("INVALID_ID", err.Message)
        );
    }

    [Fact]
    public async Task AllocateDayAsync_WithOutOfRangeDateLow_ReturnsInvalidDate()
    {
        // Arrange: year < 2000 should be invalid
        var request = new DayRequest(
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            "cccccccccccccccccccccccccccccccc",
            "1999-12-31");

        // Act
        var either = await _service.AllocateDayAsync(request);

        // Assert
        Assert.True(either.IsLeft, "Expected Left (validation error) but got Right (success)");
        either.Match(
            Right: _ => throw new Exception("Expected INVALID_DATE error but got success"),
            Left: err => Assert.Contains("INVALID_DATE", err.Message)
        );
    }

    [Fact]
    public async Task AllocateDayAsync_WithOutOfRangeDateHigh_ReturnsInvalidDate()
    {
        // Arrange: year > 2100 should be invalid
        var request = new DayRequest(
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            "cccccccccccccccccccccccccccccccc",
            "2101-01-01");

        // Act
        var either = await _service.AllocateDayAsync(request);

        // Assert
        Assert.True(either.IsLeft, "Expected Left (validation error) but got Right (success)");
        either.Match(
            Right: _ => throw new Exception("Expected INVALID_DATE error but got success"),
            Left: err => Assert.Contains("INVALID_DATE", err.Message)
        );
    }

    [Fact]
    public async Task AllocateDayAsync_WithIdempotencyKey_ReturnsSameResult()
    {
        // Arrange
        var periodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        var deptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        var employeeId = "cccccccccccccccccccccccccccccccc";
        var day = "2025-01-17";
        var idempotencyKey = "test-idem-key-001";

        SeedSlots(periodId, deptId, day, 3);

        var request = new DayRequest(periodId, deptId, employeeId, day);

        // Act
        var either1 = await _service.AllocateDayAsync(request, idempotencyKey);
        var either2 = await _service.AllocateDayAsync(request, idempotencyKey);

        // Assert
        Assert.True(either1.IsRight && either2.IsRight, "Both calls should succeed");
        var result1 = either1.Match(Right: r => r, Left: err => throw new Exception(err.Message));
        var result2 = either2.Match(Right: r => r, Left: err => throw new Exception(err.Message));
        Assert.Equal(result1.Status, result2.Status);
        Assert.Equal(result1.SlotId, result2.SlotId);
    }

    [Fact]
    public async Task AllocateDayAsync_WhenEmployeeAlreadyHasDay_ReturnsExistingSlot()
    {
        // Arrange
        var periodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        var deptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        var employeeId = "cccccccccccccccccccccccccccccccc";
        var day = "2025-01-18";

        SeedSlots(periodId, deptId, day, 3);

        var request = new DayRequest(periodId, deptId, employeeId, day);

        // Act - Primera asignación
        var either1 = await _service.AllocateDayAsync(request);

        // Act - Segunda asignación (mismo empleado, mismo día)
        var either2 = await _service.AllocateDayAsync(request);

        // Assert
        Assert.True(either1.IsRight && either2.IsRight, "Both allocations should succeed");
        var result1 = either1.Match(Right: r => r, Left: err => throw new Exception(err.Message));
        var result2 = either2.Match(Right: r => r, Left: err => throw new Exception(err.Message));
        Assert.Equal(result1.SlotId, result2.SlotId); // Debe devolver el mismo slot
    }

    [Fact]
    public async Task AllocateWeekAsync_WhenAllDaysAvailable_ReturnsSuccess()
    {
        // Arrange
        var periodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        var deptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        var employeeId = "cccccccccccccccccccccccccccccccc";
        var startDay = "2025-01-20";

        // Crear slots para toda la semana
        for (int i = 0; i < 7; i++)
        {
            var date = DateTime.Parse(startDay).AddDays(i);
            SeedSlots(periodId, deptId, date.ToString("yyyy-MM-dd"), 3);
        }

        var request = new WeekRequest(periodId, deptId, employeeId, startDay);

        // Act
        var either = await _service.AllocateWeekAsync(request);

        // Assert
        Assert.True(either.IsRight, "Expected Right (success) but got Left (error)");
        var result = either.Match(
            Right: r => r,
            Left: err => throw new Exception($"Unexpected error: {err.Message}")
        );
        Assert.Equal("SUCCESS", result.Status);
        Assert.NotNull(result.Slots);
        Assert.Equal(7, result.Slots.Count);
    }

    [Fact]
    public async Task AllocateWeekAsync_WhenOneDayFull_ReturnsFull()
    {
        // Arrange
        var periodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        var deptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        var employeeId = "cccccccccccccccccccccccccccccccc";
        var startDay = "2025-01-21";

        // Crear slots solo para los primeros 3 días
        for (int i = 0; i < 3; i++)
        {
            var date = DateTime.Parse(startDay).AddDays(i);
            SeedSlots(periodId, deptId, date.ToString("yyyy-MM-dd"), 3);
        }

        var request = new WeekRequest(periodId, deptId, employeeId, startDay);

        // Act
        var either = await _service.AllocateWeekAsync(request);

        // Assert - Debe fallar porque no hay 7 días disponibles
        Assert.True(either.IsRight, "Expected Right (success with FULL status) but got Left (error)");
        var result = either.Match(
            Right: r => r,
            Left: err => throw new Exception($"Unexpected error: {err.Message}")
        );
        Assert.Equal("FULL", result.Status);
        Assert.False(result.Success);
    }

    [Fact]
    public async Task AllocateWeekAsync_WithInvalidStartDate_ReturnsInvalidDate()
    {
        // Arrange
        var request = new WeekRequest(
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            "cccccccccccccccccccccccccccccccc",
            "not-a-date"
        );

        // Act
        var either = await _service.AllocateWeekAsync(request);

        // Assert
        Assert.True(either.IsLeft, "Expected Left (validation error) but got Right (success)");
        either.Match(
            Right: _ => throw new Exception("Expected INVALID_DATE error but got success"),
            Left: err => Assert.Contains("INVALID_DATE", err.Message)
        );
    }

    [Fact]
    public async Task AllocateWeekAsync_WithInvalidIds_ReturnsInvalidId()
    {
        // Arrange
        var request = new WeekRequest(
            PeriodIdHex: "invalid",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            StartDay: "2025-01-21"
        );

        // Act
        var either = await _service.AllocateWeekAsync(request);

        // Assert
        Assert.True(either.IsLeft, "Expected Left (validation error) but got Right (success)");
        either.Match(
            Right: _ => throw new Exception("Expected INVALID_ID error but got success"),
            Left: err => Assert.Contains("INVALID_ID", err.Message)
        );
    }

    [Fact]
    public async Task CleanupExpiredAsync_RemovesExpiredHeldSlots()
    {
        // Arrange
        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        // Crear un slot HELD que ya expiró
        await connection.ExecuteAsync(@"
            INSERT INTO day_slots (period_id, dept_id, day, slot_no, status, employee_id, held_until, created_at, updated_at)
            VALUES ('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa', 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb', '2025-01-22', 1, 'HELD', 'test', NOW() - INTERVAL '2 minutes', NOW(), NOW())
            ON CONFLICT (period_id, dept_id, day, slot_no) DO UPDATE SET status = 'HELD', held_until = NOW() - INTERVAL '2 minutes'");

        // Act
        var count = await _service.CleanupExpiredAsync();

        // Assert
        Assert.True(count >= 1);

        // Verificar que el slot ahora está AVAILABLE
        var status = await connection.QueryFirstOrDefaultAsync<string>(
            "SELECT status FROM day_slots WHERE day = '2025-01-22' AND slot_no = 1");
        Assert.Equal("AVAILABLE", status);
    }

    public void Dispose()
    {
        // Limpieza final
        CleanupTestData().Wait();
    }
}
