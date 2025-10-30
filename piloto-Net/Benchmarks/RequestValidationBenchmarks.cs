using System;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using VacationApi.Domain.Validation;
using VacationApi.Models;
using LanguageExt;
using LanguageExt.Common;

namespace Benchmarks;

/// <summary>
/// Benchmarks for pure validation functions in RequestValidation
/// Measures performance of validation logic
/// </summary>
[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[RankColumn]
public class RequestValidationBenchmarks
{
    private readonly string _validHexId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private readonly string _invalidHexIdShort = "short";
    private readonly string _invalidHexIdBadChars = "zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz";
    private readonly string _validDate = "2026-01-15";
    private readonly string _invalidDate = "not-a-date";
    private readonly string _outOfRangeDate = "1999-12-31";
    private readonly DayRequest _validDayRequest;
    private readonly DayRequest _invalidDayRequest;
    private readonly WeekRequest _validWeekRequest;
    private readonly WeekRequest _invalidWeekRequest;

    public RequestValidationBenchmarks()
    {
        _validDayRequest = new DayRequest(
            PeriodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            Day: "2026-01-15"
        );

        _invalidDayRequest = new DayRequest(
            PeriodIdHex: "INVALID",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            Day: "2026-01-15"
        );

        _validWeekRequest = new WeekRequest(
            PeriodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            StartDay: "2026-01-15"
        );

        _invalidWeekRequest = new WeekRequest(
            PeriodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            DeptIdHex: "INVALID",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            StartDay: "2026-01-15"
        );
    }

    #region IsValidHexId Benchmarks

    [Benchmark(Description = "Validate valid 32-char hex ID")]
    public bool IsValidHexId_Valid()
    {
        return RequestValidation.IsValidHexId(_validHexId);
    }

    [Benchmark(Description = "Validate invalid hex ID (too short)")]
    public bool IsValidHexId_InvalidShort()
    {
        return RequestValidation.IsValidHexId(_invalidHexIdShort);
    }

    [Benchmark(Description = "Validate invalid hex ID (bad chars)")]
    public bool IsValidHexId_InvalidChars()
    {
        return RequestValidation.IsValidHexId(_invalidHexIdBadChars);
    }

    #endregion

    #region ValidateIds Benchmarks

    [Benchmark(Description = "Validate 3 valid IDs")]
    public Either<Error, Unit> ValidateIds_AllValid()
    {
        return RequestValidation.ValidateIds(
            periodId: _validHexId,
            deptId: _validHexId,
            employeeId: _validHexId
        );
    }

    [Benchmark(Description = "Validate 3 IDs (first invalid)")]
    public Either<Error, Unit> ValidateIds_FirstInvalid()
    {
        return RequestValidation.ValidateIds(
            periodId: _invalidHexIdShort,
            deptId: _validHexId,
            employeeId: _validHexId
        );
    }

    #endregion

    #region ValidateDay Benchmarks

    [Benchmark(Description = "Validate valid date string")]
    public Either<Error, Unit> ValidateDay_Valid()
    {
        return RequestValidation.ValidateDay(_validDate);
    }

    [Benchmark(Description = "Validate invalid date format")]
    public Either<Error, Unit> ValidateDay_InvalidFormat()
    {
        return RequestValidation.ValidateDay(_invalidDate);
    }

    [Benchmark(Description = "Validate out of range date")]
    public Either<Error, Unit> ValidateDay_OutOfRange()
    {
        return RequestValidation.ValidateDay(_outOfRangeDate);
    }

    #endregion

    #region ParseDay Benchmarks

    [Benchmark(Description = "Parse valid date string to DateOnly")]
    public DateOnly ParseDay_Valid()
    {
        return RequestValidation.ParseDay(_validDate);
    }

    #endregion

    #region ValidateDayRequest Benchmarks

    [Benchmark(Description = "Validate complete valid day request")]
    public Either<Error, Unit> ValidateDayRequest_Valid()
    {
        return RequestValidation.ValidateDayRequest(_validDayRequest);
    }

    [Benchmark(Description = "Validate day request with invalid ID")]
    public Either<Error, Unit> ValidateDayRequest_Invalid()
    {
        return RequestValidation.ValidateDayRequest(_invalidDayRequest);
    }

    #endregion

    #region ValidateWeekRequest Benchmarks

    [Benchmark(Description = "Validate complete valid week request")]
    public Either<Error, Unit> ValidateWeekRequest_Valid()
    {
        return RequestValidation.ValidateWeekRequest(_validWeekRequest);
    }

    [Benchmark(Description = "Validate week request with invalid ID")]
    public Either<Error, Unit> ValidateWeekRequest_Invalid()
    {
        return RequestValidation.ValidateWeekRequest(_invalidWeekRequest);
    }

    #endregion

    #region Full Workflow Benchmarks

    [Benchmark(Description = "Full validation pipeline for day request")]
    public bool FullDayValidationPipeline()
    {
        var result = RequestValidation.ValidateDayRequest(_validDayRequest);
        return result.IsRight;
    }

    [Benchmark(Description = "Full validation pipeline for week request")]
    public bool FullWeekValidationPipeline()
    {
        var result = RequestValidation.ValidateWeekRequest(_validWeekRequest);
        return result.IsRight;
    }

    #endregion
}
