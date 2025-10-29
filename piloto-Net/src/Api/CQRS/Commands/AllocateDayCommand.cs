using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;

namespace VacationApi.CQRS.Commands;

/// <summary>
/// Command to allocate a single vacation day for an employee
/// </summary>
public record AllocateDayCommand(
    string PeriodIdHex,
    string DeptIdHex,
    string EmployeeIdHex,
    string Day,
    string? IdempotencyKey = null,
    string? TraceId = null,
    string? RequestId = null
) : ICommand<Either<Error, AllocationResult>>;
