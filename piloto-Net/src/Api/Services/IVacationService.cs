using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;

namespace VacationApi.Services;

/// <summary>
/// EN: Core vacation service interface - defines business operations
/// ES: Interfaz del servicio de vacaciones - define operaciones de negocio
/// </summary>
public interface IVacationService
{
    /// <summary>
    /// EN: Allocates a single vacation day
    /// ES: Asigna un único día de vacaciones
    /// </summary>
    Task<Either<Error, AllocationResult>> AllocateDayAsync(
        DayRequest request,
        string? idempotencyKey = null,
        string? traceId = null,
        string? requestId = null);

    /// <summary>
    /// EN: Allocates 7 consecutive vacation days
    /// ES: Asigna 7 días consecutivos de vacaciones
    /// </summary>
    Task<Either<Error, WeekAllocationResult>> AllocateWeekAsync(
        WeekRequest request,
        string? traceId = null,
        string? requestId = null);

    /// <summary>
    /// EN: Cleanup job to release expired HELD slots
    /// ES: Trabajo de limpieza para liberar slots HELD expirados
    /// </summary>
    Task<int> CleanupExpiredAsync();
}
