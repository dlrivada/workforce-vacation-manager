using LanguageExt;
using LanguageExt.Common;
using VacationApi.CQRS.Commands;
using VacationApi.Mappers;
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
        var request = command.ToWeekRequest();

        return await vacationService.AllocateWeekAsync(
            request,
            command.TraceId,
            command.RequestId);
    }
}
