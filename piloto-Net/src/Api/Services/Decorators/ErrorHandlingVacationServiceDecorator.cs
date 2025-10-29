using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;
using static LanguageExt.Prelude;

namespace VacationApi.Services.Decorators;

/// <summary>
/// EN: Decorator that adds robust error handling with TryAsync pattern
/// ES: Decorador que añade manejo robusto de errores con patrón TryAsync
/// </summary>
public class ErrorHandlingVacationServiceDecorator(
    IVacationService inner,
    ILogger<ErrorHandlingVacationServiceDecorator> logger) : IVacationService
{
    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(
        DayRequest request,
        string? idempotencyKey = null,
        string? traceId = null,
        string? requestId = null)
    {
        return await TryAsync(async () =>
            await inner.AllocateDayAsync(request, idempotencyKey, traceId, requestId))
        .Match(
            Succ: result => result,
            Fail: ex =>
            {
                logger.LogError(
                    ex,
                    "Unhandled exception in AllocateDayAsync: Employee={EmployeeId}, Day={Day}",
                    request.EmployeeIdHex,
                    request.Day);

                return Left<Error, AllocationResult>(
                    VacationError.UnexpectedError(ex));
            });
    }

    public async Task<Either<Error, WeekAllocationResult>> AllocateWeekAsync(
        WeekRequest request,
        string? traceId = null,
        string? requestId = null)
    {
        return await TryAsync(async () =>
            await inner.AllocateWeekAsync(request, traceId, requestId))
        .Match(
            Succ: result => result,
            Fail: ex =>
            {
                logger.LogError(
                    ex,
                    "Unhandled exception in AllocateWeekAsync: Employee={EmployeeId}, StartDay={StartDay}",
                    request.EmployeeIdHex,
                    request.StartDay);

                return Left<Error, WeekAllocationResult>(
                    VacationError.UnexpectedError(ex));
            });
    }

    public async Task<int> CleanupExpiredAsync()
    {
        try
        {
            return await inner.CleanupExpiredAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception in CleanupExpiredAsync");
            return 0; // EN: Return 0 on error / ES: Retornar 0 en error
        }
    }
}
