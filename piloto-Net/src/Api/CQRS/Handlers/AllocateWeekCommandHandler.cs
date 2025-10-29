using LanguageExt;
using LanguageExt.Common;
using VacationApi.CQRS.Commands;
using VacationApi.Models;
using VacationApi.Services;

namespace VacationApi.CQRS.Handlers;

/// <summary>
/// Handler for AllocateWeekCommand - delegates to VacationService for business logic
/// </summary>
public class AllocateWeekCommandHandler(IVacationService vacationService)
    : ICommandHandler<AllocateWeekCommand, Either<Error, WeekAllocationResult>>
{
    public async Task<Either<Error, WeekAllocationResult>> HandleAsync(AllocateWeekCommand command)
    {
        var request = new WeekRequest(
            command.PeriodIdHex,
            command.DeptIdHex,
            command.EmployeeIdHex,
            command.StartDay);

        return await vacationService.AllocateWeekAsync(
            request,
            command.TraceId,
            command.RequestId);
    }
}
