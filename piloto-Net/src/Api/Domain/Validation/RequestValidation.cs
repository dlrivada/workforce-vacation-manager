using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;
using VacationApi.Services;
using static LanguageExt.Prelude;

namespace VacationApi.Domain.Validation;

/// <summary>
/// Validation functions for vacation requests.
/// All validation is deterministic with no side effects.
/// </summary>
public static class RequestValidation
{
    /// <summary>
    /// Validates a day allocation request for required fields and format.
    /// </summary>
    /// <param name="request">The day request to validate.</param>
    /// <returns>Success (Unit) if valid, or Error with validation failure details.</returns>
    public static Either<Error, Unit> ValidateDayRequest(DayRequest request) =>
        ValidateIds(request.PeriodIdHex, request.DeptIdHex, request.EmployeeIdHex)
            .Bind(_ => ValidateDay(request.Day));

    /// <summary>
    /// Validates a week allocation request for required fields and format.
    /// </summary>
    /// <param name="request">The week request to validate.</param>
    /// <returns>Success (Unit) if valid, or Error with validation failure details.</returns>
    public static Either<Error, Unit> ValidateWeekRequest(WeekRequest request) =>
        ValidateIds(request.PeriodIdHex, request.DeptIdHex, request.EmployeeIdHex)
            .Bind(_ => ValidateDay(request.StartDay));

    /// <summary>
    /// Validates that all IDs are 32-character hexadecimal strings.
    /// This format matches MongoDB ObjectId representation.
    /// </summary>
    /// <param name="periodId">Period identifier in hex format.</param>
    /// <param name="deptId">Department identifier in hex format.</param>
    /// <param name="employeeId">Employee identifier in hex format.</param>
    /// <returns>Success (Unit) if all IDs are valid, or InvalidId error.</returns>
    public static Either<Error, Unit> ValidateIds(string periodId, string deptId, string employeeId) =>
        (IsValidHexId(periodId), IsValidHexId(deptId), IsValidHexId(employeeId)) switch
        {
            (false, _, _) => VacationError.InvalidId,
            (_, false, _) => VacationError.InvalidId,
            (_, _, false) => VacationError.InvalidId,
            _ => Right<Error, Unit>(unit)
        };

    /// <summary>
    /// Checks if a string is a valid 32-character hexadecimal identifier.
    /// </summary>
    /// <param name="id">The ID string to validate.</param>
    /// <returns>True if valid hex ID, false otherwise.</returns>
    public static bool IsValidHexId(string id) =>
        !string.IsNullOrEmpty(id) &&
        id.Length == 32 &&
        id.All(c => Uri.IsHexDigit(c));

    /// <summary>
    /// Validates date format and ensures year is within reasonable range (2000-2100)
    /// to prevent database overflow and invalid historical/future dates.
    /// </summary>
    /// <param name="day">Date string in YYYY-MM-DD format.</param>
    /// <returns>Success (Unit) if valid date, or InvalidDate error.</returns>
    public static Either<Error, Unit> ValidateDay(string day) =>
        DateTime.TryParse(day, out var date) && date.Year >= 2000 && date.Year <= 2100
            ? Right<Error, Unit>(unit)
            : VacationError.InvalidDate;

    /// <summary>
    /// Parses a date string to DateOnly. Assumes the date string has already been validated.
    /// </summary>
    /// <param name="day">Date string in YYYY-MM-DD format.</param>
    /// <returns>DateOnly representation of the date.</returns>
    public static DateOnly ParseDay(string day) =>
        DateOnly.FromDateTime(DateTime.Parse(day));
}
