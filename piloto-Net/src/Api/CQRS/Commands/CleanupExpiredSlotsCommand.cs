namespace VacationApi.CQRS.Commands;

/// <summary>
/// Command to cleanup expired HELD slots and release them back to AVAILABLE
/// </summary>
public record CleanupExpiredSlotsCommand() : ICommand<int>;
