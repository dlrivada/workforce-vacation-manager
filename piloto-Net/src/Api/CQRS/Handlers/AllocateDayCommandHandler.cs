using LanguageExt;
using LanguageExt.Common;
using VacationApi.CQRS.Commands;
using VacationApi.Mappers;
using VacationApi.Models;
using VacationApi.Services;

namespace VacationApi.CQRS.Handlers;

/// <summary>
/// Handler for AllocateDayCommand - delegates to VacationService for business logic
/// </summary>
public class AllocateDayCommandHandler(IVacationService vacationService)
    : ICommandHandler<AllocateDayCommand, Either<Error, AllocationResult>>
{
    public async Task<Either<Error, AllocationResult>> HandleAsync(AllocateDayCommand command)
    {
        var request = command.ToDayRequest();

        return await vacationService.AllocateDayAsync(
            request,
            command.IdempotencyKey,
            command.TraceId,
            command.RequestId);
    }
}
