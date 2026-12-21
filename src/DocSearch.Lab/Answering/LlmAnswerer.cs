using DocSearch.AI.Prompts;
using DocSearch.Core.Answering;
using DocSearch.Lab.Dataset;
using DocSearch.Lab.Pipeline;
using Microsoft.Extensions.AI;

namespace DocSearch.Lab.Answering;

/// <summary>
/// The answer model of spec 06 §1: the question and the numbered passages go in, a <see cref="GroundedAnswer"/> comes
/// out (JSON Schema from the C# type, validated, one retry with the errors). An answer that is still unusable becomes
/// the fallback "could not answer" refusal and is counted; it never stops a run. In <c>closed-book</c> mode there are no
/// passages and the prompt asks the model to answer from memory (the baseline of spec 06 §3).
/// <para>
/// The passages and the question are untrusted data (NFR-6): they go into the user message inside delimiters, the
/// rules into the system prompt. Citations are not part of the validation: whether the model cites the right ids is
/// what the evaluation measures, so a wrong id is counted, not repaired.
/// </para>
/// </summary>
public sealed class LlmAnswerer(IChatClient client, PromptTemplate prompt, string profile, string method, TimeProvider timeProvider) : IAnswerer
{
    public const string FallbackAnswer = "Could not answer: the model gave no valid answer.";

    private static readonly string[] Languages = ["en", "ru", "sv"];

    private readonly string _system = prompt.Render(new Dictionary<string, string>());

    public string Name { get; } = $"{method} {profile} {prompt.Id}";

    public string Profile { get; } = profile;

    public string PromptId { get; } = prompt.Id;

    public async Task<AnswerResult> AnswerAsync(string question, AnswerContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(context);
        List<ChatMessage> messages = [new(ChatRole.System, _system), new(ChatRole.User, UserMessage(question, context, method))];
        var options = new ChatOptions
        {
            ResponseFormat = StructuredChat.FormatFor<GroundedAnswer>("answer", "The answer to the question with its citations."),
        };

        var started = timeProvider.GetTimestamp();
        var result = await StructuredChat.GetAsync<GroundedAnswer>(client, messages, options, Check, cancellationToken).ConfigureAwait(false);
        var elapsed = timeProvider.GetElapsedTime(started);
        var usable = result.Value is { Answer: { } text } && !string.IsNullOrWhiteSpace(text);
        var answer = usable
            ? result.Value! with { Citations = result.Value!.Citations ?? [], Language = result.Value.Language ?? "" }
            : new GroundedAnswer { Answerable = false, Answer = FallbackAnswer, Citations = [], Language = "en" };
        return new AnswerResult(answer, [.. result.Problems.Select(p => $"answer: {p}")], result.Attempts, result.InputTokens, result.OutputTokens, elapsed)
        {
            Failed = !usable,
            CachedInputTokens = Math.Min(result.InputTokens, result.CachedInputTokens),
        };
    }

    /// <summary>The user message: the passage block (none in closed-book mode), then the question.</summary>
    public static string UserMessage(string question, AnswerContext context, string method)
    {
        ArgumentNullException.ThrowIfNull(context);
        return method == AnswerMethods.ClosedBook
            ? $"Question: {question}"
            : $"<passages>\n{context.Render()}\n</passages>\n\nQuestion: {question}";
    }

    internal static IReadOnlyList<string> Check(GroundedAnswer answer)
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(answer.Answer))
        {
            problems.Add("\"answer\" is empty");
        }

        if (!Languages.Contains(answer.Language))
        {
            problems.Add($"\"language\" must be one of en, ru, sv, not '{answer.Language}'");
        }

        return problems;
    }
}
