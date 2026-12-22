using System.Text;
using System.Text.RegularExpressions;
using DocSearch.AI.Chat;
using DocSearch.AI.Prompts;
using Microsoft.Extensions.AI;

namespace DocSearch.Pipeline.Answering;

/// <summary>An earlier turn of a conversation as the follow-up rewrite sees it: the question and its answer text.</summary>
public sealed record ConversationTurn(string Question, string Answer);

/// <summary>The answer of the rewrite model: the standalone question.</summary>
public sealed record StandaloneQuestion(string Question);

/// <summary>
/// The result of a follow-up rewrite. <see cref="Question"/> is what to answer: the standalone question, or the
/// follow-up itself when the model kept it, or when its answer was unusable (then <see cref="Problem"/> says why).
/// </summary>
/// <param name="Question">The question to answer.</param>
/// <param name="Rewritten">True when <see cref="Question"/> differs from the follow-up.</param>
/// <param name="Problem">Why the follow-up is answered as it is (an invalid answer after the retry); null: none.</param>
/// <param name="Attempts">Model calls (1, or 2 after a retry).</param>
/// <param name="InputTokens">Input tokens of the calls, as the provider (or the cached response) reports them.</param>
/// <param name="OutputTokens">Output tokens of the calls.</param>
/// <param name="CachedInputTokens">The part of the input the provider read from its prompt cache.</param>
/// <param name="Elapsed">Time of the calls.</param>
public sealed record CondensedQuestion(
    string Question, bool Rewritten, string? Problem, int Attempts, long InputTokens, long OutputTokens, long CachedInputTokens, TimeSpan Elapsed);

/// <summary>
/// The follow-up rewrite of a conversation (spec 09 §4 "Conversations", ADR-0010): the earlier turns and the new
/// question go to <c>query-condense.v1</c>, which returns one standalone question in the follow-up's language, or the
/// question unchanged when it already stands alone. The service answers the standalone question with the measured
/// single-question pipeline; <c>lab eval followups</c> measures the same class. Structured output with one retry; an
/// answer that is still unusable falls back to the follow-up with a problem and never throws. A model that cannot be
/// reached throws (the lab stops; the service catches it and answers the follow-up).
/// <para>
/// The history and the follow-up are untrusted data (NFR-6): they go into the user message inside tags, the rules into
/// the system prompt. The answers of the history lose their citation brackets: the ids carry no meaning for the
/// rewrite and would only cost tokens. Responses are cached chat responses (temperature 0).
/// </para>
/// </summary>
public sealed partial class QuestionCondenser
{
    /// <summary>The prompt's name (<c>query-condense.vN</c>).</summary>
    public const string PromptName = "query-condense";

    /// <summary>The longest standalone question accepted (the API's limit of a question).</summary>
    public const int MaxLength = 1000;

    private static readonly Dictionary<string, string> LanguageNames = new(StringComparer.Ordinal)
    {
        ["en"] = "English",
        ["ru"] = "Russian",
        ["sv"] = "Swedish",
    };

    private readonly IChatClient _client;
    private readonly string _system;
    private readonly TimeProvider _timeProvider;

    public QuestionCondenser(IChatClient client, PromptTemplate prompt, string profile, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _client = client;
        _system = prompt.Render(new Dictionary<string, string>());
        _timeProvider = timeProvider;
        Profile = profile;
        PromptId = prompt.Id;
    }

    public string Profile { get; }

    public string PromptId { get; }

    public string Name => $"condense {Profile} {PromptId}";

    /// <summary>Rewrites <paramref name="question"/> (a follow-up in <paramref name="language"/>) into a standalone question.</summary>
    /// <param name="history">The earlier turns, oldest first; empty: nothing to rewrite, the question is returned without a call.</param>
    /// <param name="question">The follow-up as asked.</param>
    /// <param name="language"><c>en</c>, <c>ru</c> or <c>sv</c>: the language of the follow-up and of the standalone question.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    public async Task<CondensedQuestion> CondenseAsync(
        IReadOnlyList<ConversationTurn> history, string question, string language, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        var asked = question.Trim();
        if (history.Count == 0)
        {
            return new CondensedQuestion(asked, false, null, 0, 0, 0, 0, TimeSpan.Zero);
        }

        List<ChatMessage> messages = [new(ChatRole.System, _system), new(ChatRole.User, UserMessage(history, asked, language))];
        var options = new ChatOptions
        {
            Temperature = 0,
            ResponseFormat = StructuredChat.FormatFor<StandaloneQuestion>("standalone_question", "The follow-up rewritten as a question that stands alone."),
        };
        var started = _timeProvider.GetTimestamp();
        var result = await StructuredChat.GetAsync<StandaloneQuestion>(_client, messages, options, Check, cancellationToken).ConfigureAwait(false);
        var elapsed = _timeProvider.GetElapsedTime(started);
        var usable = result.Problems.Count == 0 && result.Value is { Question: { } text } && !string.IsNullOrWhiteSpace(text);
        var standalone = usable ? result.Value!.Question.Trim() : asked;
        return new CondensedQuestion(
            standalone,
            !string.Equals(standalone, asked, StringComparison.Ordinal),
            usable ? null : string.Join("; ", result.Problems),
            result.Attempts,
            result.InputTokens,
            result.OutputTokens,
            Math.Min(result.InputTokens, result.CachedInputTokens),
            elapsed);
    }

    /// <summary>
    /// The user message: the turns in <c>&lt;history&gt;</c> (answers without their citation brackets), then the
    /// follow-up with its language.
    /// </summary>
    public static string UserMessage(IReadOnlyList<ConversationTurn> history, string question, string language)
    {
        ArgumentNullException.ThrowIfNull(history);
        var text = new StringBuilder("<history>\n");
        foreach (var turn in history)
        {
            text.Append("<turn>\n<question>").Append(turn.Question.Trim()).Append("</question>\n<answer>")
                .Append(StripCitations(turn.Answer)).Append("</answer>\n</turn>\n");
        }

        text.Append("</history>\n\n<follow-up language=\"").Append(LanguageNames.GetValueOrDefault(language, language)).Append("\">")
            .Append(question.Trim()).Append("</follow-up>");
        return text.ToString();
    }

    /// <summary>An answer text without its citation brackets (<c>[oz/en/c03/p040, oz/en/c03/p041]</c>) and the space before them.</summary>
    public static string StripCitations(string answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        return Citations().Replace(answer, "").Trim();
    }

    private static IReadOnlyList<string> Check(StandaloneQuestion answer) =>
        string.IsNullOrWhiteSpace(answer.Question)
            ? ["\"question\" is empty"]
            : answer.Question.Trim().Length > MaxLength
                ? [$"\"question\" has {answer.Question.Trim().Length} characters; at most {MaxLength} are allowed"]
                : [];

    [GeneratedRegex(@"\s*\[[a-z-]+/[a-z]{2}/c\d+/p\d+(?:\s*,\s*[a-z-]+/[a-z]{2}/c\d+/p\d+)*\]")]
    private static partial Regex Citations();
}
