namespace DocSearch.Core.Answering;

/// <summary>An answer call: the answer (or the fallback), its problems, attempts, provider tokens and time.</summary>
public sealed record AnswerResult(GroundedAnswer Answer, IReadOnlyList<string> Problems, int Attempts, long InputTokens, long OutputTokens, TimeSpan Elapsed)
{
    /// <summary>The model gave no usable answer even after the retry: the answer is the fallback refusal.</summary>
    public bool Failed { get; init; }

    /// <summary>The part of <see cref="InputTokens"/> the provider read from its prompt cache (a repeated prompt prefix).</summary>
    public long CachedInputTokens { get; init; }
}

/// <summary>
/// Writes a grounded answer from the passages (spec 06 §1). Implemented over a chat model outside Core, which knows no
/// providers; an implementation never throws for invalid model output, it returns the fallback and counts it.
/// </summary>
public interface IAnswerer
{
    /// <summary>Method, profile and prompt: <c>rag deepseek-flash answer.v1</c>.</summary>
    string Name { get; }

    /// <param name="question">The question, in its language.</param>
    /// <param name="context">The passages; <see cref="AnswerContext.Empty"/> in closed-book mode.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    Task<AnswerResult> AnswerAsync(string question, AnswerContext context, CancellationToken cancellationToken);
}
