using LanguageExt;

namespace VacationApi.Hypermedia;

/// <summary>
/// Marker interface for DTOs that support hypermedia links
/// Uses Seq&lt;Link&gt; (immutable sequence from LanguageExt) instead of List
/// </summary>
public interface IHypermediaResource
{
    Seq<Link> Links { get; init; }
}
