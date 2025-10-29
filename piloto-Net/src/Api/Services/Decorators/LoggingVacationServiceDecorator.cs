using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;
using static LanguageExt.Prelude;

namespace VacationApi.Services.Decorators;

/// <summary>
/// EN: Decorator that adds structured logging to vacation service operations
/// ES: Decorador que añade logging estructurado a las operaciones del servicio
/// </summary>
public class LoggingVacationServiceDecorator(
    IVacationService inner,
    ILogger<LoggingVacationServiceDecorator> logger) : IVacationService
{
    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(
        DayRequest request,
        string? idempotencyKey = null,
        string? traceId = null,
        string? requestId = null)
    {
        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["TraceId"] = traceId ?? "unknown",
            ["RequestId"] = requestId ?? "unknown",
            ["IdempotencyKey"] = idempotencyKey ?? "none"
        });

        logger.LogInformation(
            "AllocateDayAsync called: Employee={EmployeeId}, Day={Day}, Dept={DeptId}",
            request.EmployeeIdHex,
            request.Day,
            request.DeptIdHex);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = await inner.AllocateDayAsync(request, idempotencyKey, traceId, requestId);
        sw.Stop();

        return result.Match(
            Right: r =>
            {
                logger.LogInformation(
                    "AllocateDayAsync completed: Status={Status}, SlotId={SlotId}, Duration={Duration}ms",
                    r.Status,
                    r.SlotId,
                    sw.ElapsedMilliseconds);
                return Right<Error, AllocationResult>(r);
            },
            Left: error =>
            {
                logger.LogError(
                    "AllocateDayAsync failed: Error={ErrorMessage}, Duration={Duration}ms",
                    error.Message,
                    sw.ElapsedMilliseconds);
                return Left<Error, AllocationResult>(error);
            });
    }

    public async Task<Either<Error, WeekAllocationResult>> AllocateWeekAsync(
        WeekRequest request,
        string? traceId = null,
        string? requestId = null)
    {
        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["TraceId"] = traceId ?? "unknown",
            ["RequestId"] = requestId ?? "unknown"
        });

        logger.LogInformation(
            "AllocateWeekAsync called: Employee={EmployeeId}, StartDay={StartDay}, Dept={DeptId}",
            request.EmployeeIdHex,
            request.StartDay,
            request.DeptIdHex);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = await inner.AllocateWeekAsync(request, traceId, requestId);
        sw.Stop();

        return result.Match(
            Right: r =>
            {
                logger.LogInformation(
                    "AllocateWeekAsync completed: Status={Status}, SlotsAllocated={Count}, Duration={Duration}ms",
                    r.Status,
                    r.Slots?.Count ?? 0,
                    sw.ElapsedMilliseconds);
                return Right<Error, WeekAllocationResult>(r);
            },
            Left: error =>
            {
                logger.LogError(
                    "AllocateWeekAsync failed: Error={ErrorMessage}, Duration={Duration}ms",
                    error.Message,
                    sw.ElapsedMilliseconds);
                return Left<Error, WeekAllocationResult>(error);
            });
    }

    public async Task<int> CleanupExpiredAsync()
    {
        logger.LogInformation("CleanupExpiredAsync called");

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var count = await inner.CleanupExpiredAsync();
        sw.Stop();

        logger.LogInformation(
            "CleanupExpiredAsync completed: ReleasedSlots={Count}, Duration={Duration}ms",
            count,
            sw.ElapsedMilliseconds);

        return count;
    }
}
