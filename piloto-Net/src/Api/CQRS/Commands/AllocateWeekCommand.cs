using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;

namespace VacationApi.CQRS.Commands;

/// <summary>
/// Command to allocate a full week (7 consecutive days) of vacation for an employee
/// </summary>
public record AllocateWeekCommand(
    string PeriodIdHex,
    string DeptIdHex,
    string EmployeeIdHex,
    string StartDay,
    string? TraceId = null,
    string? RequestId = null
) : ICommand<Either<Error, WeekAllocationResult>>;
