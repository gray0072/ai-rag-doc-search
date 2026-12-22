using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Answers;

/// <summary>
/// The <c>Answers</c> section (spec 09 §4 guardrails, §5): the limits of one <c>POST /api/ask</c>. Validated at startup:
/// every value at least 1.
/// </summary>
public sealed class AnswersOptions
{
    public const string SectionName = "Answers";

    /// <summary>Cap of agent rounds: the agent gets <c>min(MaxSteps, answer.steps)</c>; it never raises the configuration's limit.</summary>
    public int MaxSteps { get; set; } = 6;

    /// <summary>
    /// Token budget of the agent's model calls per request: when the summed input tokens reach it after a round, the
    /// agent answers from what it has. The largest sum before a round in the EXP-12 and EXP-13 traces is 40,107 tokens
    /// (measured in I15 step 4), so the default stops runaway loops only.
    /// </summary>
    public int MaxInputTokens { get; set; } = 60_000;

    /// <summary>The whole request; then 504 <c>answerTimeout</c>, or the <c>error</c> event <c>timeout</c> in a stream.</summary>
    public int TimeoutSeconds { get; set; } = 90;

    /// <summary>Answers in progress at once in the process; one more gets 429 <c>tooManyRequests</c>.</summary>
    public int MaxConcurrent { get; set; } = 4;

    /// <summary>Previous turns of a conversation given to the follow-up rewrite (I15 step 5).</summary>
    public int HistoryTurns { get; set; } = 3;

    internal sealed class Validation : IValidateOptions<AnswersOptions>
    {
        public ValidateOptionsResult Validate(string? name, AnswersOptions options)
        {
            var errors = new List<string>();
            Require(errors, nameof(MaxSteps), options.MaxSteps);
            Require(errors, nameof(MaxInputTokens), options.MaxInputTokens);
            Require(errors, nameof(TimeoutSeconds), options.TimeoutSeconds);
            Require(errors, nameof(MaxConcurrent), options.MaxConcurrent);
            Require(errors, nameof(HistoryTurns), options.HistoryTurns);
            return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
        }

        private static void Require(List<string> errors, string key, int value)
        {
            if (value < 1)
            {
                errors.Add($"{SectionName}:{key} must be at least 1; it is {value}.");
            }
        }
    }
}
