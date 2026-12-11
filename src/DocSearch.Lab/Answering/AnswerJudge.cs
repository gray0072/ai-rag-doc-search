using DocSearch.AI.Prompts;
using DocSearch.Core.Answering;
using DocSearch.Core.Evaluation;
using DocSearch.Lab.Dataset;
using Microsoft.Extensions.AI;

namespace DocSearch.Lab.Answering;

/// <summary>The correctness judge's answer: the reason first (it writes its comparison before it commits to a grade).</summary>
public sealed record CorrectnessGrade(string Reason, int Grade);

/// <summary>One claim of the faithfulness judge.</summary>
public sealed record ClaimCheck(string Claim, bool Supported, IReadOnlyList<string>? Paragraphs);

/// <summary>The faithfulness judge's answer.</summary>
public sealed record FaithfulnessCheck(IReadOnlyList<ClaimCheck> Claims);

/// <summary>A judge call's verdict, its problems, provider tokens and time.</summary>
public sealed record JudgeResult(JudgeVerdict Verdict, IReadOnlyList<string> Problems, long InputTokens, long OutputTokens, TimeSpan Elapsed);

/// <summary>
/// LLM-as-judge of spec 07 §5: a strong model of another family than the answer model, temperature 0, structured
/// output, versioned prompts. Two separate calls, because they need different inputs:
/// <list type="bullet">
/// <item><b>Correctness</b> compares the answer with the reference answer of the golden set (not with the passages):
/// 0 wrong, 1 partly, 2 correct and complete. Only for answers to answerable questions; a refusal is 0 without a call.</item>
/// <item><b>Faithfulness</b> splits the answer into claims and checks each against the passages the model saw (not
/// against the book): a true fact that is not in the passages is a grounding error (spec 06 §3). Only for answers with
/// passages; the supporting paragraphs it names also count for citation precision.</item>
/// </list>
/// Judge responses are cached, so a report can be re-scored and a new judge calibrated without new answer calls.
/// </summary>
public sealed class AnswerJudge(IChatClient client, PromptTemplate correctness, PromptTemplate faithfulness, string profile, TimeProvider timeProvider)
{
    private readonly string _correctness = correctness.Render(new Dictionary<string, string>());
    private readonly string _faithfulness = faithfulness.Render(new Dictionary<string, string>());

    public string Profile { get; } = profile;

    public string Prompts { get; } = $"{correctness.Id}, {faithfulness.Id}";

    /// <summary>Judges an answer: correctness when a reference is given, faithfulness when passages are.</summary>
    public Task<JudgeResult> JudgeAsync(string question, string? reference, AnswerContext? context, string answer, CancellationToken cancellationToken) =>
        JudgeAsync(question, reference, context?.Render(), context?.ParagraphIds, answer, cancellationToken);

    /// <param name="question">The question as asked.</param>
    /// <param name="reference">The reference answer; null when correctness is not judged.</param>
    /// <param name="passages">The rendered passage block; null when faithfulness is not judged.</param>
    /// <param name="ids">The paragraph ids of the passage block.</param>
    /// <param name="answer">The answer, citations included.</param>
    /// <param name="cancellationToken">Cancels the calls.</param>
    public async Task<JudgeResult> JudgeAsync(string question, string? reference, string? passages, IReadOnlySet<string>? ids, string answer, CancellationToken cancellationToken)
    {
        var started = timeProvider.GetTimestamp();
        var problems = new List<string>();
        long input = 0, output = 0;
        int? grade = null;
        string? reason = null;
        IReadOnlyList<JudgedClaim>? claims = null;

        if (reference is not null)
        {
            List<ChatMessage> messages =
            [
                new(ChatRole.System, _correctness),
                new(ChatRole.User, $"Question: {question}\n\nReference answer: {reference}\n\nAnswer: {AnswerChecks.WithoutCitations(answer)}"),
            ];
            var options = new ChatOptions { Temperature = 0, ResponseFormat = StructuredChat.FormatFor<CorrectnessGrade>("grade", "The grade of the answer and why.") };
            var result = await StructuredChat.GetAsync<CorrectnessGrade>(client, messages, options, CheckGrade, cancellationToken).ConfigureAwait(false);
            (input, output) = (input + result.InputTokens, output + result.OutputTokens);
            if (result.Value is { } g && result.Problems.Count == 0)
            {
                (grade, reason) = (g.Grade, g.Reason);
            }
            else
            {
                problems.AddRange(result.Problems.Select(p => $"judge correctness: {p}"));
            }
        }

        if (passages is not null)
        {
            var known = ids ?? new HashSet<string>(StringComparer.Ordinal);
            List<ChatMessage> messages =
            [
                new(ChatRole.System, _faithfulness),
                new(ChatRole.User, $"<passages>\n{passages}\n</passages>\n\nAnswer: {answer}"),
            ];
            var options = new ChatOptions { Temperature = 0, ResponseFormat = StructuredChat.FormatFor<FaithfulnessCheck>("claims", "The claims of the answer, each checked against the passages.") };
            var result = await StructuredChat.GetAsync<FaithfulnessCheck>(client, messages, options, CheckClaims, cancellationToken).ConfigureAwait(false);
            (input, output) = (input + result.InputTokens, output + result.OutputTokens);
            if (result.Value is { } f && result.Problems.Count == 0)
            {
                claims = [.. f.Claims.Select(c => new JudgedClaim(c.Claim, c.Supported, [.. (c.Paragraphs ?? []).Where(known.Contains)]))];
            }
            else
            {
                problems.AddRange(result.Problems.Select(p => $"judge faithfulness: {p}"));
            }
        }

        return new JudgeResult(new JudgeVerdict { Grade = grade, GradeReason = reason, Claims = claims }, problems, input, output, timeProvider.GetElapsedTime(started));
    }

    internal static IReadOnlyList<string> CheckGrade(CorrectnessGrade g) =>
        g.Grade is >= 0 and <= 2 ? [] : [$"\"grade\" must be 0, 1 or 2, not {g.Grade}"];

    internal static IReadOnlyList<string> CheckClaims(FaithfulnessCheck f) =>
        f.Claims is null ? ["\"claims\" is missing"]
        : f.Claims.Any(c => string.IsNullOrWhiteSpace(c.Claim)) ? ["a claim is empty"]
        : [];
}
