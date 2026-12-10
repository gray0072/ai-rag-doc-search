using System.Text.Json.Serialization;

namespace DocSearch.Core.Evaluation;

/// <summary>
/// One question of the golden set (<c>evals/datasets/golden.jsonl</c>, spec 07 §1). Evidence is quoted from an English
/// edition and resolved to a character span when the set is loaded, so it does not depend on any chunking.
/// </summary>
public sealed record GoldenQuestion
{
    /// <summary><c>&lt;book&gt;-&lt;NNN&gt;</c>, for example <c>oz-017</c>.</summary>
    public required string Id { get; init; }

    /// <summary>The book the answer is in (<c>oz</c>, <c>alice</c>, <c>jungle-book</c>); a cross-book question does not name it.</summary>
    public required string Book { get; init; }

    /// <summary>One of <see cref="QuestionTypes.All"/>.</summary>
    public required string Type { get; init; }

    /// <summary><c>dev</c> (tuning) or <c>test</c> (conclusions); fixed by <see cref="GoldenSplit"/>.</summary>
    public required string Split { get; init; }

    public required bool Answerable { get; init; }

    public required QuestionText Question { get; init; }

    /// <summary>The reference answer in English; for an unanswerable question, why the book cannot answer it.</summary>
    public required string Answer { get; init; }

    public IReadOnlyList<EvidenceQuote> Evidence { get; init; } = [];

    /// <summary><c>drafted</c> (an LLM draft, kept or edited in review) or <c>hand</c> (written by a person).</summary>
    public required string Origin { get; init; }

    /// <summary>Set by the owner after checking the question, answer, evidence and translations with the book open.</summary>
    public bool Reviewed { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Notes { get; init; }
}

/// <summary>The question in the three languages of the project.</summary>
public sealed record QuestionText
{
    public required string En { get; init; }

    public required string Ru { get; init; }

    public required string Sv { get; init; }

    public static IReadOnlyList<string> Languages { get; } = ["en", "ru", "sv"];

    public string Get(string language) => language switch
    {
        "en" => En,
        "ru" => Ru,
        "sv" => Sv,
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Questions exist in en, ru and sv."),
    };
}

/// <summary>A short exact quote that supports the answer; it occurs exactly once in <see cref="Edition"/> (FR-E1).</summary>
public sealed record EvidenceQuote
{
    /// <summary>An English edition, for example <c>oz/en</c>.</summary>
    public required string Edition { get; init; }

    public required string Quote { get; init; }
}

/// <summary>Question types and their target share in the set (spec 07 §1).</summary>
public static class QuestionTypes
{
    public const string Fact = "fact";
    public const string Paraphrase = "paraphrase";
    public const string Aggregation = "aggregation";
    public const string MultiHop = "multi-hop";
    public const string Unanswerable = "unanswerable";
    public const string Detail = "detail";
    public const string CrossBook = "cross-book";

    /// <summary>Target share of each type, in the order of the spec.</summary>
    public static IReadOnlyList<(string Type, double Share)> TargetMix { get; } =
    [
        (Fact, 0.35),
        (Paraphrase, 0.15),
        (Aggregation, 0.15),
        (MultiHop, 0.10),
        (Unanswerable, 0.10),
        (Detail, 0.10),
        (CrossBook, 0.05),
    ];

    public static IReadOnlyList<string> All { get; } = [.. TargetMix.Select(t => t.Type)];

    /// <summary>Types an LLM drafts; unanswerable and cross-book questions are written by hand (spec 07 §1).</summary>
    public static IReadOnlyList<string> Drafted { get; } = [Fact, Paraphrase, Aggregation, MultiHop, Detail];

    /// <summary>Types whose answer needs at least two evidence spans.</summary>
    public static bool NeedsSeveralSpans(string type) => type is Aggregation or MultiHop;
}

public static class Splits
{
    public const string Dev = "dev";
    public const string Test = "test";
}

public static class Origins
{
    public const string Drafted = "drafted";
    public const string Hand = "hand";
}
