namespace VacationApi.CQRS;

/// <summary>
/// Marker interface for queries (read operations without side effects)
/// </summary>
/// <typeparam name="TResult">The result type returned after query execution</typeparam>
public interface IQuery<TResult>
{
}
