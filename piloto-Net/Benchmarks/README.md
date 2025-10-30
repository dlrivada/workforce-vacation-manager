# Performance Benchmarks - VacationApi

This project contains performance benchmarks for pure functions in the Vacation API using **BenchmarkDotNet**.

## Overview

Benchmarks measure:

- **Execution time** (mean, median, P95, P99)
- **Memory allocations** (bytes allocated, GC collections)
- **Throughput** (operations per second)

## Benchmark Suites

### 1. AllocationLogicBenchmarks

Tests pure business logic functions:

- `CalculateWeekDays()` - Generate 7 consecutive dates
- `FormatDays()` - Format dates to ISO strings
- `DecideDayAllocation()` - Decision logic for day allocation
- `DecideWeekAllocation()` - Decision logic for week allocation
- `AllSlotsWereHeld()` - Verification logic
- `AllSlotsWereAllocated()` - Verification logic

### 2. RequestValidationBenchmarks

Tests pure validation functions:

- `IsValidHexId()` - Validate 32-char hex IDs
- `ValidateIds()` - Validate 3 IDs at once
- `ValidateDay()` - Validate date format and range
- `ParseDay()` - Parse string to DateOnly
- `ValidateDayRequest()` - Full day request validation
- `ValidateWeekRequest()` - Full week request validation

### 3. IntegrationBenchmarks

Tests end-to-end performance including orchestration layer:

- `DayAllocation_HappyPath()` - Full day allocation pipeline
- `DayAllocation_WithIdempotencyKey()` - Day allocation with idempotency
- `DayAllocation_WithTracing()` - Day allocation with tracing context
- `WeekAllocation_HappyPath()` - Full week allocation pipeline
- `WeekAllocation_WithIdempotencyKey()` - Week allocation with idempotency
- `WeekAllocation_WithTracing()` - Week allocation with tracing context
- `CleanupExpired()` - Cleanup expired holds
- `DayAllocation_InvalidRequest()` - Validation failure path
- `WeekAllocation_InvalidRequest()` - Validation failure path
- `PureValidation_DayRequest()` - Baseline: pure validation only
- `FullPipeline_DayRequest()` - Full pipeline overhead comparison

**Note**: Integration benchmarks use mocked repositories to isolate orchestration layer performance.

## Running Benchmarks

### Run All Benchmarks

```bash
cd Benchmarks
dotnet run -c Release
```

### Run Specific Benchmark Suite

```bash
# Run only AllocationLogic benchmarks
dotnet run -c Release --filter "*AllocationLogic*"

# Run only RequestValidation benchmarks
dotnet run -c Release --filter "*RequestValidation*"

# Run only Integration benchmarks
dotnet run -c Release --filter "*Integration*"
```

### Run Specific Benchmark Method

```bash
# Run only CalculateWeekDays benchmark
dotnet run -c Release --filter "*CalculateWeekDays*"
```

## Output

Benchmarks generate:

- **Console output**: Real-time results
- **HTML report**: `BenchmarkDotNet.Artifacts/results/Benchmarks.*-report.html`
- **CSV files**: `BenchmarkDotNet.Artifacts/results/Benchmarks.*-report.csv`
- **Markdown**: `BenchmarkDotNet.Artifacts/results/Benchmarks.*-report-github.md`

## Interpreting Results

### Execution Time

- **Mean**: Average execution time
- **Median**: Middle value (50th percentile)
- **P95/P99**: 95th/99th percentile (worst-case scenarios)

### Memory

- **Allocated**: Bytes allocated per operation
- **Gen0/Gen1/Gen2**: Garbage collection counts

### Example Output

```
| Method                  | Mean     | Error    | StdDev   | Median   | Rank | Allocated |
|------------------------ |---------:|---------:|---------:|---------:|-----:|----------:|
| CalculateWeekDays       | 125.3 ns |  2.41 ns |  2.26 ns | 124.8 ns |    1 |     128 B |
| FormatDays              | 342.7 ns |  6.82 ns |  6.38 ns | 341.2 ns |    2 |     304 B |
| DecideDayAllocation     |  12.5 ns |  0.24 ns |  0.22 ns |  12.4 ns |    3 |       - B |
```

## Baseline Expectations

These benchmarks establish a performance baseline for:

- **Regression detection**: Catch performance degradation in CI/CD
- **Optimization validation**: Verify that optimizations actually improve performance
- **Capacity planning**: Understand throughput limits

## Best Practices

1. **Always run in Release mode** (`-c Release`)
2. **Close unnecessary applications** to reduce noise
3. **Run multiple times** to verify consistency
4. **Compare results** before and after changes
5. **Focus on relative differences**, not absolute numbers

## CI/CD Integration

To integrate benchmarks in CI:

```bash
# Run benchmarks and export results
dotnet run -c Release --exporters json

# Compare with baseline (requires BenchmarkDotNet.ResultsComparer)
# dotnet tool install -g BenchmarkDotNet.ResultsComparer
# dotnet-results-comparer baseline.json current.json
```

## Troubleshooting

### "Permission denied" errors

Run as administrator or adjust security policies.

### Unstable results

- Close background applications
- Disable CPU frequency scaling
- Run longer warmup iterations

### Out of memory

Reduce iteration count or batch size in benchmarks.

## References

- [BenchmarkDotNet Documentation](https://benchmarkdotnet.org/)
- [Performance Best Practices](https://github.com/dotnet/performance/blob/main/docs/benchmarking-workflow-dotnet-runtime.md)
