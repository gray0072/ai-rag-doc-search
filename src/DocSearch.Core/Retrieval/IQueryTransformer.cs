namespace DocSearch.Core.Retrieval;

/// <summary>The search texts a transformation wrote; <see cref="Problem"/>: why it fell back (to the question as asked).</summary>
public sealed record QueryExpansion(IReadOnlyList<string> Texts, string? Problem = null);

/// <summary>
/// Turns a question into the texts that are searched (spec 05 §6, EXP-09): a rewritten query, several variants, a
/// hypothetical answer passage (HyDE) or a more general question. Each text is searched on its own; the lists are fused.
/// </summary>
public interface IQueryTransformer
{
    /// <summary><c>hyde deepseek-flash query-hyde.v1</c>.</summary>
    string Name { get; }

    /// <summary>At least one text; on failure the question itself with a problem.</summary>
    Task<QueryExpansion> TransformAsync(SearchQuery query, CancellationToken cancellationToken);
}
