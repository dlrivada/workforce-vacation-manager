using LanguageExt;
using LanguageExt.Common;
using VacationApi.Domain.Logic;
using VacationApi.Domain.Models;
using VacationApi.Domain.Repositories;
using VacationApi.Domain.Validation;
using VacationApi.Models;
using static LanguageExt.Prelude;

namespace VacationApi.Services;

/// <summary>
/// Orchestrates vacation allocation by coordinating between:
/// - Validation (RequestValidation)
/// - Business logic (AllocationLogic)
/// - Data access (IVacationRepository)
/// </summary>
public class VacationService(IVacationRepository repository) : IVacationService
{
    /// <summary>
    /// Allocates a single vacation day with idempotency support.
    /// Flow: Validation → Check existing → Check availability → Decide → Execute
    /// </summary>
    /// <param name="request">Day allocation request with period, department, employee, and date.</param>
    /// <param name="idempotencyKey">Optional key to prevent duplicate allocations.</param>
    /// <param name="traceId">Optional distributed tracing correlation ID.</param>
    /// <param name="requestId">Optional request correlation ID.</param>
    /// <returns>
    /// Right(AllocationResult) if successful with slot ID,
    /// Left(Error) if validation fails or no slots available.
    /// </returns>
    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(
        DayRequest request,
        string? idempotencyKey = null,
        string? traceId = null,
        string? requestId = null)
    {
        var validationResult = RequestValidation.ValidateDayRequest(request);
        if (validationResult.IsLeft)
            return validationResult.Map(_ => new AllocationResult(false, "INVALID"));

        // Check idempotency cache to avoid duplicate allocations
        if (!string.IsNullOrEmpty(idempotencyKey))
        {
            var idempotencyResult = await repository.CheckIdempotencyAsync(
                idempotencyKey,
                "alloc-day");

            var cached = idempotencyResult.Bind(opt => opt.Match(
                Some: result => Right<Error, Option<AllocationResult>>(Some(result)),
                None: () => Right<Error, Option<AllocationResult>>(None)));

            if (cached.IsRight)
            {
                var maybeCached = cached.Match(
                    Right: opt => opt,
                    Left: _ => None);

                if (maybeCached.IsSome)
                    return Right<Error, AllocationResult>(maybeCached.Match(
                        Some: r => r,
                        None: () => new AllocationResult(false, "ERROR")));
            }
        }

        var existingAllocation = await repository.FindExistingAllocationAsync(
            request.PeriodIdHex,
            request.DeptIdHex,
            request.EmployeeIdHex,
            request.Day);

        var slotsAvailable = await repository.HasAvailableSlotsAsync(
            request.PeriodIdHex,
            request.DeptIdHex,
            request.Day);

        var decision = AllocationLogic.DecideDayAllocation(
            existingAllocation,
            slotsAvailable);
        return await (decision switch
        {
            AllocationDecision.AlreadyAllocated allocated =>
                ExecuteAlreadyAllocated(allocated, idempotencyKey),

            AllocationDecision.CanAllocate =>
                ExecuteNewAllocationAsync(
                    request,
                    idempotencyKey,
                    traceId,
                    requestId),

            AllocationDecision.NoSlotsAvailable =>
                // EN: FULL is not an error - it's a valid business outcome that should return HTTP 409
                // EN: Return Right(AllocationResult) with status="FULL" instead of Left(Error)
                // ES: FULL no es un error - es un resultado de negocio válido que debe retornar HTTP 409
                // ES: Retornar Right(AllocationResult) con status="FULL" en lugar de Left(Error)
                Task.FromResult<Either<Error, AllocationResult>>(
                    Right<Error, AllocationResult>(new AllocationResult(false, "FULL"))),

            _ => Task.FromResult<Either<Error, AllocationResult>>(
                VacationError.UnexpectedError(new Exception("Unknown decision type")))
        });
    }

    /// <summary>
    /// Allocates 7 consecutive vacation days with two-phase commit.
    /// Flow: Validation → Calculate days → Check availability → Decide → Hold slots → Finalize
    /// </summary>
    /// <param name="request">Week allocation request with period, department, employee, and start date.</param>
    /// <param name="traceId">Optional distributed tracing correlation ID.</param>
    /// <param name="requestId">Optional request correlation ID.</param>
    /// <returns>
    /// Right(WeekAllocationResult) if all 7 days allocated with slot IDs,
    /// Left(Error) if validation fails, insufficient days available, or allocation fails.
    /// </returns>
    public async Task<Either<Error, WeekAllocationResult>> AllocateWeekAsync(
        WeekRequest request,
        string? traceId = null,
        string? requestId = null)
    {
        var validationResult = RequestValidation.ValidateWeekRequest(request);
        if (validationResult.IsLeft)
            return validationResult.Map(_ => new WeekAllocationResult(false, "INVALID", request.StartDay, null));

        var startDay = RequestValidation.ParseDay(request.StartDay);
        var weekDays = AllocationLogic.CalculateWeekDays(startDay);
        var weekDaysStrings = AllocationLogic.FormatDays(weekDays);

        var availableDaysCount = await repository.CountAvailableDaysAsync(
            request.PeriodIdHex,
            request.DeptIdHex,
            weekDaysStrings);

        var decision = AllocationLogic.DecideWeekAllocation(availableDaysCount, requiredDays: 7);
        return await (decision switch
        {
            AllocationDecision.CanAllocate =>
                ExecuteWeekAllocationAsync(
                    request,
                    weekDaysStrings,
                    traceId,
                    requestId),

            AllocationDecision.NoSlotsAvailable =>
                // EN: FULL is not an error - it's a valid business outcome that should return HTTP 409
                // EN: Return Right(WeekAllocationResult) with status="FULL" instead of Left(Error)
                // ES: FULL no es un error - es un resultado de negocio válido que debe retornar HTTP 409
                // ES: Retornar Right(WeekAllocationResult) con status="FULL" en lugar de Left(Error)
                Task.FromResult<Either<Error, WeekAllocationResult>>(
                    Right<Error, WeekAllocationResult>(new WeekAllocationResult(false, "FULL", request.StartDay, null))),

            _ => Task.FromResult<Either<Error, WeekAllocationResult>>(
                VacationError.UnexpectedError(new Exception("Unknown decision type")))
        });
    }

    /// <summary>
    /// Cleans up slots that were held but expired (held_until past current time).
    /// </summary>
    /// <returns>Number of slots released back to AVAILABLE status.</returns>
    public async Task<int> CleanupExpiredAsync() =>
        await repository.CleanupExpiredSlotsAsync();

    /// <summary>
    /// Handles idempotent case where employee already has this day allocated.
    /// Updates idempotency cache to ensure future requests return same result.
    /// </summary>
    /// <param name="allocated">Decision containing the existing slot ID.</param>
    /// <param name="idempotencyKey">Optional idempotency key to cache result.</param>
    /// <returns>AllocationResult with existing slot ID and SUCCESS status.</returns>
    private async Task<Either<Error, AllocationResult>> ExecuteAlreadyAllocated(
        AllocationDecision.AlreadyAllocated allocated,
        string? idempotencyKey)
    {
        var result = new AllocationResult(true, "SUCCESS", allocated.ExistingSlotId);

        if (!string.IsNullOrEmpty(idempotencyKey))
        {
            await repository.SaveIdempotencyResultAsync(idempotencyKey, result);
        }

        return Right<Error, AllocationResult>(result);
    }

    /// <summary>
    /// Executes a new day allocation with atomic transaction and audit trail.
    /// </summary>
    /// <param name="request">Day allocation request details.</param>
    /// <param name="idempotencyKey">Optional idempotency key to cache result.</param>
    /// <param name="traceId">Optional tracing correlation ID for audit.</param>
    /// <param name="requestId">Optional request correlation ID for audit.</param>
    /// <returns>Right(AllocationResult) if successful, Left(Error) if no slots available.</returns>
    private async Task<Either<Error, AllocationResult>> ExecuteNewAllocationAsync(
        DayRequest request,
        string? idempotencyKey,
        string? traceId,
        string? requestId)
    {
        var allocationResult = await repository.TryAllocateSlotAsync(
            request.PeriodIdHex,
            request.DeptIdHex,
            request.EmployeeIdHex,
            request.Day);

        return await allocationResult.Match(
            Right: async slotId =>
            {
                var result = new AllocationResult(true, "SUCCESS", slotId);

                // Save idempotency result
                if (!string.IsNullOrEmpty(idempotencyKey))
                {
                    await repository.SaveIdempotencyResultAsync(idempotencyKey, result);
                }

                // Audit
                await repository.RecordAllocationAuditAsync(
                    slotId,
                    request.PeriodIdHex,
                    request.DeptIdHex,
                    request.EmployeeIdHex,
                    request.Day,
                    traceId,
                    requestId);

                return Right<Error, AllocationResult>(result);
            },
            Left: async error =>
            {
                // EN: NoSlotsAvailable is not an error - it's a valid business outcome
                // EN: Convert to AllocationResult with status="FULL" for HTTP 409 response
                // ES: NoSlotsAvailable no es un error - es un resultado de negocio válido
                // ES: Convertir a AllocationResult con status="FULL" para respuesta HTTP 409
                if (error.Message == "FULL")
                {
                    var fullResult = new AllocationResult(false, "FULL");

                    // Save idempotency result even for FULL responses
                    if (!string.IsNullOrEmpty(idempotencyKey))
                    {
                        await repository.SaveIdempotencyResultAsync(idempotencyKey, fullResult);
                    }

                    return Right<Error, AllocationResult>(fullResult);
                }

                return error;
            });
    }

    /// <summary>
    /// Executes week allocation using two-phase commit to ensure atomicity.
    /// Phase 1: Hold all 7 slots. Phase 2: Finalize or rollback.
    /// </summary>
    /// <param name="request">Week allocation request details.</param>
    /// <param name="weekDaysStrings">Sequence of 7 consecutive dates in YYYY-MM-DD format.</param>
    /// <param name="traceId">Optional tracing correlation ID for audit.</param>
    /// <param name="requestId">Optional request correlation ID for audit.</param>
    /// <returns>
    /// Right(WeekAllocationResult) if all 7 days allocated,
    /// Left(Error) if any day fails to hold or finalize.
    /// </returns>
    private async Task<Either<Error, WeekAllocationResult>> ExecuteWeekAllocationAsync(
        WeekRequest request,
        Seq<string> weekDaysStrings,
        string? traceId,
        string? requestId)
    {
        // Phase 1: Hold all 7 days with temporary lock
        var heldUntil = DateTime.UtcNow.AddMinutes(1);
        var heldIds = await repository.HoldSlotsForWeekAsync(
            request.PeriodIdHex,
            request.DeptIdHex,
            weekDaysStrings,
            heldUntil);

        if (!AllocationLogic.AllSlotsWereHeld(heldIds.Count, 7))
        {
            // EN: Not enough slots available for full week - return FULL status
            // ES: No hay suficientes slots disponibles para semana completa - retornar status FULL
            return Right<Error, WeekAllocationResult>(
                new WeekAllocationResult(false, "FULL", request.StartDay, null));
        }

        // Phase 2: Finalize (HELD → ALLOCATED) or rollback
        var allocatedCount = await repository.FinalizeWeekAllocationAsync(
            heldIds,
            request.EmployeeIdHex);

        if (!AllocationLogic.AllSlotsWereAllocated(allocatedCount, heldIds.Count))
        {
            await repository.RollbackHeldSlotsAsync(heldIds);
            return VacationError.WeekAllocationFailed;
        }

        var slots = heldIds
            .Zip(weekDaysStrings, (slotId, day) => new WeekSlot(day, slotId))
            .ToList();

        var result = new WeekAllocationResult(true, "SUCCESS", request.StartDay, slots);
        await repository.RecordWeekAllocationAuditAsync(
            heldIds,
            request.PeriodIdHex,
            request.DeptIdHex,
            request.EmployeeIdHex,
            request.StartDay,
            traceId,
            requestId);

        return Right<Error, WeekAllocationResult>(result);
    }
}
