using System.Diagnostics.Metrics;
using DocSearch.AI.Telemetry;
using DocSearch.Core.Answering;

namespace DocSearch.Infrastructure.Telemetry;

/// <summary>
/// The answer metrics of the service (I19, spec 13 §3), meter <c>DocSearch</c>: answers by method and outcome, their
/// duration, model calls (the agent's rounds) and paid cost, the agent's tool calls, budget refusals and user feedback.
/// The AI call metrics (<c>docsearch.ai.*</c>) are <see cref="AiMetrics"/>.
/// </summary>
public sealed class ServiceMetrics
{
    /// <summary>Outcomes of an answer that completed.</summary>
    public static class Outcomes
    {
        /// <summary>An answer with <c>answerable</c> true.</summary>
        public const string Answered = "answered";

        /// <summary>The model said the passages do not answer the question.</summary>
        public const string Refused = "refused";

        /// <summary>The model gave no usable answer after the retry: the fallback refusal.</summary>
        public const string Failed = "failed";

        /// <summary>The client went away before the answer was complete.</summary>
        public const string Cancelled = "cancelled";
    }

    private readonly Counter<long> _answers;
    private readonly Histogram<double> _duration;
    private readonly Histogram<long> _modelCalls;
    private readonly Histogram<double> _paid;
    private readonly Counter<long> _toolCalls;
    private readonly Counter<long> _budgetRefusals;
    private readonly Counter<long> _feedback;

    public ServiceMetrics(IMeterFactory meterFactory)
    {
        ArgumentNullException.ThrowIfNull(meterFactory);
        var meter = meterFactory.Create(AiMetrics.MeterName);
        _answers = meter.CreateCounter<long>(
            "docsearch.answers", unit: "{answer}",
            description: "Answers of POST /api/ask by method and outcome (answered, refused, failed, or the error code: timeout, embeddingUnavailable, ...).");
        _duration = meter.CreateHistogram<double>(
            "docsearch.answer.duration", unit: "s", description: "Duration of an answer, the follow-up rewrite included.",
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = [0.05, 0.1, 0.25, 0.5, 1, 2, 4, 8, 15, 30, 60, 90] });
        _modelCalls = meter.CreateHistogram<long>(
            "docsearch.answer.model_calls", unit: "{call}", description: "Answer-model calls of an answer: the agent's rounds, or the attempts of a RAG answer.",
            advice: new InstrumentAdvice<long> { HistogramBucketBoundaries = [1, 2, 3, 4, 5, 6, 7, 8] });
        _paid = meter.CreateHistogram<double>(
            "docsearch.answer.cost", unit: "USD", description: "What an answer paid to the providers: every call that was not a cache hit (embeddings and rerank included).",
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = [0, 0.0001, 0.0002, 0.0005, 0.001, 0.002, 0.005, 0.01, 0.05] });
        _toolCalls = meter.CreateCounter<long>(
            "docsearch.agent.tool_calls", unit: "{call}", description: "Tool calls of the agent by tool; ok false when the tool returned an error to the model.");
        _budgetRefusals = meter.CreateCounter<long>(
            "docsearch.budget.refusals", unit: "{request}", description: "Questions refused before any model call because a daily budget was spent; scope service or client.");
        _feedback = meter.CreateCounter<long>("docsearch.feedback", unit: "{rating}", description: "User ratings of answers: up or down.");
    }

    /// <summary>An answer that completed (stored or not), with its outcome and cost.</summary>
    public void AnswerCompleted(string method, string outcome, TimeSpan duration, int modelCalls, decimal paidUsd, IReadOnlyList<AgentToolCall> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        var methodTag = new KeyValuePair<string, object?>("method", method);
        var outcomeTag = new KeyValuePair<string, object?>("outcome", outcome);
        _answers.Add(1, methodTag, outcomeTag);
        _duration.Record(duration.TotalSeconds, methodTag, outcomeTag);
        _modelCalls.Record(modelCalls, methodTag);
        _paid.Record((double)paidUsd, methodTag);
        if (method == "agent")
        {
            foreach (var step in steps)
            {
                _toolCalls.Add(1, new("tool", step.Tool), new("ok", step.Error is null));
            }
        }
    }

    /// <summary>An answer that failed with an error code (<c>timeout</c>, <c>embeddingUnavailable</c>, …) or was cancelled.</summary>
    public void AnswerFailed(string method, string outcome, TimeSpan duration)
    {
        var methodTag = new KeyValuePair<string, object?>("method", method);
        var outcomeTag = new KeyValuePair<string, object?>("outcome", outcome);
        _answers.Add(1, methodTag, outcomeTag);
        _duration.Record(duration.TotalSeconds, methodTag, outcomeTag);
    }

    /// <summary>A question refused by a budget; <paramref name="scope"/> is <c>service</c> or <c>client</c>.</summary>
    public void BudgetRefused(string scope) => _budgetRefusals.Add(1, new KeyValuePair<string, object?>("scope", scope));

    /// <summary>A rating: <c>up</c> or <c>down</c>.</summary>
    public void Feedback(string rating) => _feedback.Add(1, new KeyValuePair<string, object?>("rating", rating));
}
