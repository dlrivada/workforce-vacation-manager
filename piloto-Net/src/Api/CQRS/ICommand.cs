namespace VacationApi.CQRS;

/// <summary>
/// Marker interface for commands (write operations that modify state)
/// </summary>
/// <typeparam name="TResult">The result type returned after command execution</typeparam>
public interface ICommand<TResult>
{
}
