using System;
using System.Linq;
using FsCheck;
using FsCheck.Xunit;
using VacationApi.Domain.Validation;
using VacationApi.Models;

namespace Tests.Properties;

/// <summary>
/// Property-based tests for RequestValidation - verifying mathematical properties
/// These tests generate thousands of test cases automatically to find edge cases
/// </summary>
public class RequestValidationProperties
{
    #region Custom Generators

    /// <summary>
    /// Generator for valid 32-character hexadecimal IDs
    /// </summary>
    public static Arbitrary<string> ValidHexId()
    {
        var hexChar = Gen.Elements('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', 'a', 'b', 'c', 'd', 'e', 'f');
        var hexCharArray = Enumerable.Repeat(hexChar, 32).ToArray();
        var gen = Gen.Sequence(hexCharArray).Select(chars => new string(chars.ToArray()));
        return Arb.From(gen);
    }

    /// <summary>
    /// Generator for invalid IDs (too short, too long, or invalid characters)
    /// </summary>
    public static Arbitrary<string> InvalidHexId()
    {
        var hexChar = Gen.Elements('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', 'a', 'b', 'c', 'd', 'e', 'f');
        var invalidChar = Gen.Elements('g', 'h', 'i', 'j', 'k', 'l', 'm', 'n', '!', '@', '#', '$', '%');

        var gen = Gen.OneOf(
            // Too short
            Gen.Choose(0, 31).SelectMany(len =>
                Gen.Sequence(Enumerable.Repeat(hexChar, len)).Select(chars => new string(chars.ToArray()))),
            // Too long
            Gen.Choose(33, 64).SelectMany(len =>
                Gen.Sequence(Enumerable.Repeat(hexChar, len)).Select(chars => new string(chars.ToArray()))),
            // Invalid characters
            Gen.Sequence(Enumerable.Repeat(invalidChar, 32)).Select(chars => new string(chars.ToArray()))
        );
        return Arb.From(gen);
    }

    /// <summary>
    /// Generator for valid dates in YYYY-MM-DD format within valid range (2000-2100)
    /// </summary>
    public static Arbitrary<string> ValidDateString() =>
        Arb.From(Gen.Choose(2000, 2100).SelectMany(year =>
            Gen.Choose(1, 12).SelectMany(month =>
                Gen.Choose(1, DateTime.DaysInMonth(year, month)).Select(day =>
                    $"{year:D4}-{month:D2}-{day:D2}"))));

    /// <summary>
    /// Generator for invalid date strings
    /// </summary>
    public static Arbitrary<string> InvalidDateString() =>
        Arb.From(Gen.OneOf(
            Gen.Constant("not-a-date"),
            Gen.Constant("1999-12-31"), // Before 2000
            Gen.Constant("2101-01-01"), // After 2100
            Gen.Constant("2026-13-01"), // Invalid month
            Gen.Constant("2026-01-32"), // Invalid day
            Gen.Constant("")
        ));

    #endregion

    #region IsValidHexId Properties

    [Property]
    public Property IsValidHexId_WithValid32CharHex_AlwaysReturnsTrue()
    {
        return Prop.ForAll(ValidHexId(), id =>
            RequestValidation.IsValidHexId(id) == true
        );
    }

    [Property]
    public Property IsValidHexId_WithInvalidId_AlwaysReturnsFalse()
    {
        return Prop.ForAll(InvalidHexId(), id =>
            RequestValidation.IsValidHexId(id) == false
        );
    }

    [Property]
    public Property IsValidHexId_IsCaseInsensitive()
    {
        return Prop.ForAll(ValidHexId(), id =>
        {
            var upper = id.ToUpper();
            var lower = id.ToLower();
            return RequestValidation.IsValidHexId(upper) == RequestValidation.IsValidHexId(lower);
        });
    }

    [Property]
    public Property IsValidHexId_WithNullOrEmpty_ReturnsFalse()
    {
        return Prop.ForAll(Gen.Elements(null, "", "   ").ToArbitrary(), nullOrEmpty =>
            RequestValidation.IsValidHexId(nullOrEmpty!) == false
        );
    }

    #endregion

    #region ValidateIds Properties

    [Property]
    public Property ValidateIds_WithAllValid_AlwaysReturnsRight()
    {
        return Prop.ForAll(
            ValidHexId(),
            ValidHexId(),
            ValidHexId(),
            (periodId, deptId, employeeId) =>
            {
                var result = RequestValidation.ValidateIds(periodId, deptId, employeeId);
                return result.IsRight;
            });
    }

    [Property]
    public Property ValidateIds_WithAnyInvalid_ReturnsLeft()
    {
        return Prop.ForAll(
            Gen.OneOf(ValidHexId().Generator, InvalidHexId().Generator).ToArbitrary(),
            Gen.OneOf(ValidHexId().Generator, InvalidHexId().Generator).ToArbitrary(),
            Gen.OneOf(ValidHexId().Generator, InvalidHexId().Generator).ToArbitrary(),
            (periodId, deptId, employeeId) =>
            {
                var result = RequestValidation.ValidateIds(periodId, deptId, employeeId);
                var allValid = RequestValidation.IsValidHexId(periodId) &&
                              RequestValidation.IsValidHexId(deptId) &&
                              RequestValidation.IsValidHexId(employeeId);
                return result.IsRight == allValid;
            });
    }

    [Property]
    public Property ValidateIds_IsDeterministic()
    {
        return Prop.ForAll(
            ValidHexId(),
            ValidHexId(),
            ValidHexId(),
            (periodId, deptId, employeeId) =>
            {
                var result1 = RequestValidation.ValidateIds(periodId, deptId, employeeId);
                var result2 = RequestValidation.ValidateIds(periodId, deptId, employeeId);
                return result1.IsRight == result2.IsRight;
            });
    }

    #endregion

    #region ValidateDay Properties

    [Property]
    public Property ValidateDay_WithValidDate_ReturnsRight()
    {
        return Prop.ForAll(ValidDateString(), day =>
        {
            var result = RequestValidation.ValidateDay(day);
            return result.IsRight;
        });
    }

    [Property]
    public Property ValidateDay_WithInvalidDate_ReturnsLeft()
    {
        return Prop.ForAll(InvalidDateString(), day =>
        {
            var result = RequestValidation.ValidateDay(day);
            return result.IsLeft;
        });
    }

    [Property]
    public Property ValidateDay_IsDeterministic()
    {
        return Prop.ForAll(ValidDateString(), day =>
        {
            var result1 = RequestValidation.ValidateDay(day);
            var result2 = RequestValidation.ValidateDay(day);
            return result1.IsRight == result2.IsRight;
        });
    }

    #endregion

    #region ParseDay Properties

    [Property]
    public Property ParseDay_IsReversible()
    {
        return Prop.ForAll(ValidDateString(), dateString =>
        {
            var parsed = RequestValidation.ParseDay(dateString);
            var formatted = parsed.ToString("yyyy-MM-dd");
            return formatted == dateString;
        });
    }

    [Property]
    public Property ParseDay_IsDeterministic()
    {
        return Prop.ForAll(ValidDateString(), day =>
        {
            var result1 = RequestValidation.ParseDay(day);
            var result2 = RequestValidation.ParseDay(day);
            return result1 == result2;
        });
    }

    #endregion

    #region ValidateDayRequest Properties

    [Property]
    public Property ValidateDayRequest_WithValidInputs_ReturnsRight()
    {
        var gen = from periodId in ValidHexId().Generator
                  from deptId in ValidHexId().Generator
                  from employeeId in ValidHexId().Generator
                  from day in ValidDateString().Generator
                  select new { periodId, deptId, employeeId, day };

        return Prop.ForAll(gen.ToArbitrary(), data =>
        {
            var request = new DayRequest(data.periodId, data.deptId, data.employeeId, data.day);
            var result = RequestValidation.ValidateDayRequest(request);
            return result.IsRight;
        });
    }

    [Property]
    public Property ValidateDayRequest_IsDeterministic()
    {
        var gen = from periodId in ValidHexId().Generator
                  from deptId in ValidHexId().Generator
                  from employeeId in ValidHexId().Generator
                  from day in ValidDateString().Generator
                  select new { periodId, deptId, employeeId, day };

        return Prop.ForAll(gen.ToArbitrary(), data =>
        {
            var request = new DayRequest(data.periodId, data.deptId, data.employeeId, data.day);
            var result1 = RequestValidation.ValidateDayRequest(request);
            var result2 = RequestValidation.ValidateDayRequest(request);
            return result1.IsRight == result2.IsRight;
        });
    }

    #endregion

    #region ValidateWeekRequest Properties

    [Property]
    public Property ValidateWeekRequest_WithValidInputs_ReturnsRight()
    {
        var gen = from periodId in ValidHexId().Generator
                  from deptId in ValidHexId().Generator
                  from employeeId in ValidHexId().Generator
                  from startDay in ValidDateString().Generator
                  select new { periodId, deptId, employeeId, startDay };

        return Prop.ForAll(gen.ToArbitrary(), data =>
        {
            var request = new WeekRequest(data.periodId, data.deptId, data.employeeId, data.startDay);
            var result = RequestValidation.ValidateWeekRequest(request);
            return result.IsRight;
        });
    }

    [Property]
    public Property ValidateWeekRequest_IsDeterministic()
    {
        var gen = from periodId in ValidHexId().Generator
                  from deptId in ValidHexId().Generator
                  from employeeId in ValidHexId().Generator
                  from startDay in ValidDateString().Generator
                  select new { periodId, deptId, employeeId, startDay };

        return Prop.ForAll(gen.ToArbitrary(), data =>
        {
            var request = new WeekRequest(data.periodId, data.deptId, data.employeeId, data.startDay);
            var result1 = RequestValidation.ValidateWeekRequest(request);
            var result2 = RequestValidation.ValidateWeekRequest(request);
            return result1.IsRight == result2.IsRight;
        });
    }

    #endregion
}
