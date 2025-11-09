using LanguageExt;
using LanguageExt.Common;
using static LanguageExt.Prelude;

namespace VacationApi.Hypermedia;

/// <summary>
/// Represents a hypermedia link in HATEOAS responses (immutable)
/// EN: Uses smart constructor pattern for validation
/// ES: Usa patrón de constructor inteligente para validación
/// </summary>
public record Link
{
    public string Href { get; init; }
    public string Rel { get; init; }
    public string Method { get; init; }

    // Private constructor forces use of smart constructor
    private Link(string href, string rel, string method)
    {
        Href = href;
        Rel = rel;
        Method = method;
    }

    /// <summary>
    /// Smart constructor: Creates a Link with validation
    /// Returns Either&lt;Error, Link&gt; for Railway Oriented Programming
    /// </summary>
    public static Either<Error, Link> Create(string href, string rel, string method) =>
        from validHref in ValidateHref(href)
        from validRel in ValidateRel(rel)
        from validMethod in ValidateMethod(method)
        select new Link(validHref, validRel, validMethod);

    /// <summary>
    /// Unsafe constructor for cases where validation was already done
    /// Use only when href, rel, method are guaranteed to be valid
    /// </summary>
    public static Link CreateUnsafe(string href, string rel, string method) =>
        new(href, rel, method);

    private static Either<Error, string> ValidateHref(string href) =>
        string.IsNullOrWhiteSpace(href)
            ? Left(Error.New("Link href cannot be empty"))
            : Uri.TryCreate(href, UriKind.Absolute, out _)
                ? Right(href)
                : Left(Error.New($"Invalid URI: {href}"));

    private static Either<Error, string> ValidateRel(string rel) =>
        string.IsNullOrWhiteSpace(rel)
            ? Left(Error.New("Link rel cannot be empty"))
            : Right(rel);

    private static Either<Error, string> ValidateMethod(string method) =>
        method switch
        {
            "GET" or "POST" or "PUT" or "DELETE" or "PATCH" => Right(method),
            _ => Left(Error.New($"Invalid HTTP method: {method}"))
        };
}
