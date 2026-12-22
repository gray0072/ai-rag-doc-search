using System.Globalization;
using System.Text;
using DocSearch.AI.Chat;
using DocSearch.AI.Prompts;
using DocSearch.AI.Rerank;
using DocSearch.Core.Corpus;
using DocSearch.Core.Retrieval;
using Microsoft.Extensions.AI;

namespace DocSearch.Pipeline;

/// <summary>The answer of the book router: a book id or <c>all</c>.</summary>
public sealed record BookChoice(string Book);

/// <summary>The answer of the listwise reranker: passage numbers, best first.</summary>
public sealed record PassageRanking(IReadOnlyList<int> Ranking);

/// <summary>The answer of a query transformation: the texts to search.</summary>
public sealed record SearchTexts(IReadOnlyList<string> Texts);

/// <summary>
/// LLM query transformations of spec 05 §6 (EXP-09, EXP-11): <c>rewrite</c>, <c>multi-query</c>, <c>hyde</c>,
/// <c>step-back</c>, <c>translate-to-en</c>, one prompt each; <c>translate-to-en</c> passes an English question through
/// without a call. The model gets the list of books in the prompt and the question in the user message (untrusted
/// data) and answers with <c>{"texts": [...]}</c>, exactly <c>count</c> non-empty texts (JSON Schema, one retry with the
/// errors). After the retry the usable texts are kept; none at all falls back to the question, counted as a problem.
/// Responses are cached chat responses: a second run is a cache read.
/// </summary>
public sealed class LlmQueryTransformer : IQueryTransformer
{
    private readonly IChatClient _client;
    private readonly string _system;
    private readonly int _count;
    private readonly bool _translate;

    public LlmQueryTransformer(IChatClient client, PromptTemplate prompt, IReadOnlyList<Edition> editions, string method, string profile, int count)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(editions);
        _client = client;
        _count = count;
        _translate = method == QueryMethods.TranslateToEn;
        var values = new Dictionary<string, string>
        {
            ["books"] = string.Join("\n", editions.DistinctBy(e => e.Book).Select(e => $"- {e.Book}: {e.Title}{(e.Author is null ? "" : $", {e.Author}")}")),
        };
        if (method == QueryMethods.MultiQuery)
        {
            values["count"] = count.ToString(CultureInfo.InvariantCulture);
        }

        _system = prompt.Render(values);
        Name = $"{method}{(method == QueryMethods.MultiQuery ? count.ToString(CultureInfo.InvariantCulture) : "")} {profile} {prompt.Id}";
    }

    public string Name { get; }

    public async Task<QueryExpansion> TransformAsync(SearchQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (_translate && query.Language == "en")
        {
            return new QueryExpansion([query.Text]);
        }

        List<ChatMessage> messages = [new(ChatRole.System, _system), new(ChatRole.User, query.Text)];
        var options = new ChatOptions
        {
            Temperature = 0,
            ResponseFormat = StructuredChat.FormatFor<SearchTexts>("search_texts", "The texts to search the books with."),
        };
        var result = await StructuredChat.GetAsync<SearchTexts>(_client, messages, options, Check, cancellationToken).ConfigureAwait(false);
        var texts = (result.Value?.Texts ?? []).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).Distinct(StringComparer.Ordinal).Take(_count).ToList();
        var problem = result.Problems.Count == 0 ? null : string.Join("; ", result.Problems);
        return texts.Count == 0
            ? new QueryExpansion([query.Text], problem ?? "no search text")
            : new QueryExpansion(texts, problem);
    }

    private IReadOnlyList<string> Check(SearchTexts answer)
    {
        var texts = answer.Texts ?? [];
        var problems = new List<string>();
        if (texts.Any(string.IsNullOrWhiteSpace))
        {
            problems.Add("empty texts");
        }

        if (texts.Count != _count)
        {
            problems.Add($"{texts.Count} texts instead of {_count}");
        }

        return problems;
    }
}

/// <summary>
/// The LLM book router of spec 05 §7 (EXP-05): a chat model reads the question and the list of books and names one
/// book or <c>all</c>. Structured output with one retry; an invalid answer routes to all books and is counted as a
/// problem. The question is untrusted data: it goes into the user message, the book list into the prompt.
/// </summary>
public sealed class LlmBookRouter : IBookRouter
{
    private const string AllBooks = "all";

    private readonly IChatClient _client;
    private readonly string _system;
    private readonly HashSet<string> _books;

    public LlmBookRouter(IChatClient client, PromptTemplate prompt, IReadOnlyList<Edition> editions, string profile)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(editions);
        _client = client;
        var books = editions.DistinctBy(e => e.Book).ToList();
        _books = books.Select(e => e.Book).ToHashSet(StringComparer.Ordinal);
        _system = prompt.Render(new Dictionary<string, string>
        {
            ["books"] = string.Join("\n", books.Select(e => $"- {e.Book}: {e.Title}{(e.Author is null ? "" : $", {e.Author}")}")),
        });
        Name = $"router {profile} {prompt.Id}";
    }

    public string Name { get; }

    public async Task<BookRoute> RouteAsync(SearchQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        List<ChatMessage> messages = [new(ChatRole.System, _system), new(ChatRole.User, query.Text)];
        var options = new ChatOptions
        {
            Temperature = 0,
            ResponseFormat = StructuredChat.FormatFor<BookChoice>("book", "The id of the book the question is about, or all."),
        };
        var result = await StructuredChat.GetAsync<BookChoice>(_client, messages, options, Check, cancellationToken).ConfigureAwait(false);
        if (result.Value is null || result.Problems.Count > 0)
        {
            return new BookRoute(null, string.Join("; ", result.Problems));
        }

        return result.Value.Book == AllBooks ? BookRoute.All : new BookRoute(new HashSet<string>([result.Value.Book], StringComparer.Ordinal));
    }

    private IReadOnlyList<string> Check(BookChoice choice) =>
        choice.Book == AllBooks || _books.Contains(choice.Book ?? "")
            ? []
            : [$"'{choice.Book}' is not a book id; ids: {string.Join(", ", _books)}, or all"];
}

/// <summary>A cross-encoder reranker over <see cref="RerankClient"/>: one score per (question, chunk text), sorted; ties keep the input order.</summary>
public sealed class CrossEncoderReranker(RerankClient client) : IReranker
{
    public string Name { get; } = $"cross-encoder {client.Profile}";

    public async Task<RerankResult> RerankAsync(SearchQuery query, IReadOnlyList<SearchHit> candidates, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(candidates);
        var scores = await client.ScoreAsync(query.Text, [.. candidates.Select(c => c.Chunk.Text)], cancellationToken).ConfigureAwait(false);
        return new RerankResult(
        [
            .. candidates.Select((c, i) => (Hit: c, Score: scores[i], Rank: i))
                .OrderByDescending(x => x.Score).ThenBy(x => x.Rank)
                .Select(x => new SearchHit(x.Hit.Chunk, x.Score)),
        ]);
    }
}

/// <summary>
/// LLM listwise reranking (spec 05 §5): the model gets the question and the numbered passages and returns the numbers
/// in order (JSON Schema, one retry with the errors). Numbers it leaves out follow in the input order; an answer that is
/// still invalid after the retry keeps what is usable and is counted as a problem; no answer at all keeps the input
/// order. Scores are 1 / position.
/// </summary>
public sealed class LlmListwiseReranker(IChatClient client, PromptTemplate prompt, string profile) : IReranker
{
    /// <summary>
    /// The line break of the user message. The research measured and cached this prompt on Windows, where it was
    /// written with <c>AppendLine</c> (CRLF). The text is part of the cache key, so a platform line break gave other
    /// keys on Linux (the CI replay of I20, the containers of I21) and missed every cached rerank. Fixed to CRLF, the
    /// measured text; a change to LF is a prompt change (a new CI cache).
    /// </summary>
    internal const string LineBreak = "\r\n";

    private readonly string _system = prompt.Render(new Dictionary<string, string>());

    public string Name { get; } = $"llm {profile} {prompt.Id}";

    public async Task<RerankResult> RerankAsync(SearchQuery query, IReadOnlyList<SearchHit> candidates, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(candidates);
        var input = new StringBuilder();
        input.Append("Question: ").Append(query.Text).Append(LineBreak).Append(LineBreak).Append("Passages:").Append(LineBreak);
        for (var i = 0; i < candidates.Count; i++)
        {
            var c = candidates[i].Chunk;
            input.Append(LineBreak).Append(CultureInfo.InvariantCulture, $"[{i + 1}] ({c.Book}, chapter {c.Chapter}) ").Append(c.Text.ReplaceLineEndings(" ")).Append(LineBreak);
        }

        List<ChatMessage> messages = [new(ChatRole.System, _system), new(ChatRole.User, input.ToString())];
        var options = new ChatOptions
        {
            Temperature = 0,
            ResponseFormat = StructuredChat.FormatFor<PassageRanking>("ranking", "Passage numbers, the most useful first."),
        };
        var result = await StructuredChat.GetAsync<PassageRanking>(client, messages, options, r => Check(r, candidates.Count), cancellationToken).ConfigureAwait(false);
        var order = Order(result.Value?.Ranking ?? [], candidates.Count);
        return new RerankResult(
            [.. order.Select((index, position) => new SearchHit(candidates[index].Chunk, 1.0 / (position + 1)))],
            result.Problems.Count == 0 ? null : string.Join("; ", result.Problems));
    }

    /// <summary>The usable part of a ranking (numbers in range, first occurrence) as 0-based indexes, then the missing ones in input order.</summary>
    public static IReadOnlyList<int> Order(IReadOnlyList<int> ranking, int count)
    {
        ArgumentNullException.ThrowIfNull(ranking);
        var seen = new HashSet<int>();
        var order = ranking.Where(n => n >= 1 && n <= count && seen.Add(n)).Select(n => n - 1).ToList();
        order.AddRange(Enumerable.Range(0, count).Where(i => !seen.Contains(i + 1)));
        return order;
    }

    internal static IReadOnlyList<string> Check(PassageRanking ranking, int count)
    {
        var numbers = ranking.Ranking ?? [];
        var problems = new List<string>();
        var outOfRange = numbers.Where(n => n < 1 || n > count).Distinct().ToList();
        if (outOfRange.Count > 0)
        {
            problems.Add($"numbers out of 1..{count}: {string.Join(", ", outOfRange)}");
        }

        var duplicates = numbers.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (duplicates.Count > 0)
        {
            problems.Add($"numbers given twice: {string.Join(", ", duplicates)}");
        }

        var missing = Enumerable.Range(1, count).Except(numbers).ToList();
        if (missing.Count > 0)
        {
            problems.Add($"numbers missing: {string.Join(", ", missing)}");
        }

        return problems;
    }
}
