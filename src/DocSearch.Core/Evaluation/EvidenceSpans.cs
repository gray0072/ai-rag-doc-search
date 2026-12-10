using DocSearch.Core.Chunking;

namespace DocSearch.Core.Evaluation;

/// <summary>An evidence quote resolved to characters of its edition's normalized text.</summary>
public sealed record EvidenceSpan(string Edition, int Start, int Length)
{
    public int End => Start + Length;

    /// <summary>
    /// Spec 07 §3: a chunk covers a span when it contains at least half of the span's characters, so a chunk boundary in
    /// the middle of a quote still counts if most of it is in the chunk.
    /// </summary>
    public bool IsCoveredBy(Chunk chunk)
    {
        ArgumentNullException.ThrowIfNull(chunk);
        return chunk.Edition == Edition && 2 * chunk.Overlap(Start, End) >= Length;
    }
}

/// <summary>The evidence spans of every question, from the validator's resolved quotes (spec 07 §1, §3).</summary>
public sealed class EvidenceSpans
{
    private readonly Dictionary<string, IReadOnlyList<EvidenceSpan>> _byQuestion;

    public EvidenceSpans(IEnumerable<ResolvedEvidence> evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        _byQuestion = evidence
            .GroupBy(e => e.QuestionId, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<EvidenceSpan>)[.. g.Select(e => new EvidenceSpan(e.Match.Edition.Id, e.Match.Start, e.Match.Length))],
                StringComparer.Ordinal);
    }

    /// <summary>The spans of a question; empty for an unanswerable one.</summary>
    public IReadOnlyList<EvidenceSpan> For(string questionId) => _byQuestion.GetValueOrDefault(questionId) ?? [];
}
