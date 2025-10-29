using LanguageExt;
using LanguageExt.Common;
using Prometheus;
using VacationApi.Models;
using static LanguageExt.Prelude;

namespace VacationApi.Services.Decorators;

/// <summary>
/// EN: Decorator that adds Prometheus metrics to vacation service operations
/// ES: Decorador que añade métricas Prometheus a las operaciones del servicio
/// </summary>
public class MetricsVacationServiceDecorator(IVacationService inner) : IVacationService
{

    // EN: Metrics definitions
    // ES: Definiciones de métricas
    private static readonly Counter AllocationsTotal = Metrics.CreateCounter(
        "vacation_allocations_total",
        "Total number of vacation allocation attempts",
        new CounterConfiguration
        {
            LabelNames = new[] { "operation", "status", "result" }
        });

    private static readonly Histogram AllocationDuration = Metrics.CreateHistogram(
        "vacation_allocation_duration_seconds",
        "Duration of vacation allocation operations",
        new HistogramConfiguration
        {
            LabelNames = new[] { "operation", "status" },
            Buckets = Histogram.ExponentialBuckets(0.001, 2, 10) // 1ms to ~1s
        });

    private static readonly Gauge SlotsCleanedLast = Metrics.CreateGauge(
        "vacation_slots_cleaned_last",
        "Number of slots cleaned in last cleanup operation");

    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(
        DayRequest request,
        string? idempotencyKey = null,
        string? traceId = null,
        string? requestId = null)
    {
        using var timer = AllocationDuration
            .WithLabels("alloc_day", "processing")
            .NewTimer();

        var result = await inner.AllocateDayAsync(request, idempotencyKey, traceId, requestId);

        return result.Match(
            Right: r =>
            {
                AllocationsTotal
                    .WithLabels("alloc_day", "success", r.Status.ToLowerInvariant())
                    .Inc();
                return Right<Error, AllocationResult>(r);
            },
            Left: error =>
            {
                AllocationsTotal
                    .WithLabels("alloc_day", "error", "failed")
                    .Inc();
                return Left<Error, AllocationResult>(error);
            });
    }

    public async Task<Either<Error, WeekAllocationResult>> AllocateWeekAsync(
        WeekRequest request,
        string? traceId = null,
        string? requestId = null)
    {
        using var timer = AllocationDuration
            .WithLabels("alloc_week", "processing")
            .NewTimer();

        var result = await inner.AllocateWeekAsync(request, traceId, requestId);

        return result.Match(
            Right: r =>
            {
                AllocationsTotal
                    .WithLabels("alloc_week", "success", r.Status.ToLowerInvariant())
                    .Inc();
                return Right<Error, WeekAllocationResult>(r);
            },
            Left: error =>
            {
                AllocationsTotal
                    .WithLabels("alloc_week", "error", "failed")
                    .Inc();
                return Left<Error, WeekAllocationResult>(error);
            });
    }

    public async Task<int> CleanupExpiredAsync()
    {
        using var timer = AllocationDuration
            .WithLabels("cleanup", "processing")
            .NewTimer();

        var count = await inner.CleanupExpiredAsync();

        SlotsCleanedLast.Set(count);

        return count;
    }
}
