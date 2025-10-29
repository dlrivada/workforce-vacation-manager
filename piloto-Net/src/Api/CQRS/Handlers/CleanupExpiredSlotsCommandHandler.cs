using VacationApi.CQRS.Commands;
using VacationApi.Services;

namespace VacationApi.CQRS.Handlers;

/// <summary>
/// Handler for CleanupExpiredSlotsCommand - delegates to VacationService
/// </summary>
public class CleanupExpiredSlotsCommandHandler(IVacationService vacationService)
    : ICommandHandler<CleanupExpiredSlotsCommand, int>
{
    public async Task<int> HandleAsync(CleanupExpiredSlotsCommand command)
    {
        return await vacationService.CleanupExpiredAsync();
    }
}
