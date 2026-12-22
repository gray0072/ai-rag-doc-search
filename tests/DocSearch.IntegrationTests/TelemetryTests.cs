using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocSearch.AI.Telemetry;
using DocSearch.Api.Modules.Answers;
using DocSearch.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace DocSearch.IntegrationTests;

/// <summary>
/// The in-memory exporters see measurements of every API in the process (OpenTelemetry listens to meters by name), so
/// the telemetry tests run alone.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TelemetryTestGroup
{
    public const string Name = "Telemetry";
}

/// <summary>
/// One trace per answer (I19, spec 13 §2–3): the API with its own OpenTelemetry pipeline (ServiceDefaults) and an
/// in-memory exporter for spans and metrics. Each request sends its own <c>traceparent</c>, so only its spans are read.
/// The fake provider answers; no network.
/// </summary>
[Collection(TelemetryTestGroup.Name)]
public sealed class TelemetryTests(AnswersApiFixture fixture, PostgresFixture postgres) : IClassFixture<AnswersApiFixture>
{
    private const string ChatSpan = "chat deepseek/deepseek-v4.1-flash-1017";
    private const string EmbeddingSpan = "embeddings google/gemini-embedding-001";

    private static readonly JsonSerializerOptions Json = JsonSerializerOptions.Web;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_rag_answer_is_one_trace_with_the_search_stages_the_model_calls_and_the_sql()
    {
        using var telemetry = new Telemetry(fixture);
        const string question = "Who gave Dorothy the silver shoes in the land of the Munchkins?";

        var (response, trace) = await telemetry.AskAsync(new { question, method = "rag" });

        response.TraceId.ShouldBe(trace.ToHexString());
        var spans = telemetry.SpansOf(trace);
        var request = spans.Single(s => s.Source.Name == "Microsoft.AspNetCore");
        var ask = Single(spans, "ask rag");
        ask.ParentSpanId.ShouldBe(request.SpanId);
        var search = Single(spans, "search");
        search.ParentSpanId.ShouldBe(ask.SpanId);
        var embed = Single(spans, "search.embed_query");
        var vector = Single(spans, "search.vector");
        var rerank = Single(spans, "search.rerank");
        new[] { embed, vector, rerank }.ShouldAllBe(s => s.ParentSpanId == search.SpanId);

        // The query embedding: the cache span, then the provider call inside it (a miss: this API's cache is new).
        var embedCache = Single(spans, "cache embeddings");
        embedCache.ParentSpanId.ShouldBe(embed.SpanId);
        var embedCall = Single(spans, EmbeddingSpan);
        embedCall.ParentSpanId.ShouldBe(embedCache.SpanId);
        embedCall.GetTagItem("gen_ai.operation.name").ShouldBe("embeddings");
        ((double)embedCall.GetTagItem(AiTelemetry.CostTag)!).ShouldBeGreaterThan(0);

        // The SQL of the vector query is a Npgsql span inside search.vector.
        spans.Where(s => s.Source.Name == "Npgsql").ShouldContain(s => s.ParentSpanId == vector.SpanId);

        // Two chat calls: the rerank inside the search, the answer inside ask; each a cache miss with its GenAI span.
        var chats = spans.Where(s => s.DisplayName == ChatSpan).ToList();
        chats.Count.ShouldBe(2);
        foreach (var chat in chats)
        {
            var lookup = spans.Single(s => s.SpanId == chat.ParentSpanId);
            (lookup.DisplayName, lookup.GetTagItem(AiTelemetry.CacheHitTag)).ShouldBe(("cache chat", false));
            Convert.ToInt64(chat.GetTagItem("gen_ai.usage.input_tokens"), CultureInfo.InvariantCulture).ShouldBe(40);
            chat.GetTagItem(AiTelemetry.ProfileTag).ShouldBe("deepseek-flash");
        }

        // The rerank call is inside search.rerank, the answer call inside ask.
        chats.Select(c => spans.Single(s => s.SpanId == c.ParentSpanId).ParentSpanId).ShouldBe([rerank.SpanId, ask.SpanId], ignoreOrder: true);
        (ask.GetTagItem("docsearch.answer.outcome"), ask.GetTagItem("docsearch.paid.provider_calls")).ShouldBe(("refused", (object)3));
        ((double)ask.GetTagItem("docsearch.paid.usd")!).ShouldBe((double)response.Paid!.Usd, 1e-9);
        ask.GetTagItem("docsearch.client.id").ShouldBe("anonymous");

        // The turn is saved inside the ask span (its SQL is there too).
        spans.Where(s => s.Source.Name == "Npgsql").ShouldContain(s => s.ParentSpanId == ask.SpanId);

        // No content by default: the question is in no tag of the trace.
        spans.SelectMany(s => s.TagObjects).ShouldAllBe(t => !(Convert.ToString(t.Value, CultureInfo.InvariantCulture) ?? "").Contains("silver shoes"));

        // The same question again: every model call is a cache hit, so there is no GenAI span and nothing is paid.
        var (again, secondTrace) = await telemetry.AskAsync(new { question, method = "rag" });
        var second = telemetry.SpansOf(secondTrace);
        second.Where(s => s.DisplayName == "cache chat").Select(s => s.GetTagItem(AiTelemetry.CacheHitTag)).ShouldBe([true, true]);
        second.ShouldNotContain(s => s.DisplayName == ChatSpan || s.DisplayName == EmbeddingSpan);
        again.Paid.ShouldBe(new AskPaid(0, 0, 3));

        // Metrics: the answers, their duration and cost, the AI calls, cache hits and cost, and the GenAI metrics.
        var metrics = telemetry.Metrics();
        metrics.Sum("docsearch.answers", ("method", "rag"), ("outcome", "refused")).ShouldBe(2);
        metrics.Count("docsearch.answer.duration", ("method", "rag")).ShouldBe(2);
        metrics.Count("docsearch.answer.cost", ("method", "rag")).ShouldBe(2);
        metrics.Sum("docsearch.ai.calls", ("operation", "chat")).ShouldBe(2);
        metrics.Sum("docsearch.ai.calls", ("operation", "embedding")).ShouldBe(1);
        metrics.Sum("docsearch.ai.cache.hits").ShouldBe(3);
        metrics.Sum("docsearch.ai.cost").ShouldBe((double)response.Paid.Usd, 1e-9);
        metrics.Count("gen_ai.client.operation.duration").ShouldBe(3);
        metrics.Count("gen_ai.client.token.usage").ShouldBeGreaterThanOrEqualTo(3);
    }

    [Fact]
    public async Task An_agent_answer_has_its_rounds_and_tool_calls_inside_the_ask_span()
    {
        using var telemetry = new Telemetry(fixture);
        const string question = "What did the Scarecrow carry on his pole in the cornfield?";
        fixture.Script(
            question,
            FakeOpenAIProvider.ToolCalls(("search", """{"query":"Scarecrow pole cornfield","book":"oz"}"""), ("read", """{"id":"oz/en/c03/p001","n":1}""")),
            AnswersApiFixture.Answer("He was stuck on a pole [oz/en/c03/p001].", "en", "oz/en/c03/p001"));

        var (response, trace) = await telemetry.AskAsync(new { question });

        response.Answer.Answerable.ShouldBeTrue();
        var spans = telemetry.SpansOf(trace);
        var ask = Single(spans, "ask agent");
        var agent = Single(spans, "invoke_agent docsearch");
        agent.ParentSpanId.ShouldBe(ask.SpanId);
        var rounds = spans.Where(s => s.DisplayName == "agent.round").OrderBy(s => (int)s.GetTagItem("docsearch.agent.round")!).ToList();
        rounds.Count.ShouldBe(2);
        rounds.ShouldAllBe(r => r.ParentSpanId == agent.SpanId);
        var tool = Single(spans, "execute_tool search");
        tool.ParentSpanId.ShouldBe(rounds[0].SpanId);
        tool.GetTagItem("gen_ai.tool.call.arguments").ShouldBeNull();
        Single(spans, "execute_tool read").ParentSpanId.ShouldBe(rounds[0].SpanId);
        Single(spans, "search").ParentSpanId.ShouldBe(tool.SpanId);

        // Each round's model call is a GenAI span inside the round (via its cache span).
        foreach (var round in rounds)
        {
            var lookup = spans.Single(s => s.DisplayName == "cache chat" && s.ParentSpanId == round.SpanId);
            spans.ShouldContain(s => s.DisplayName == ChatSpan && s.ParentSpanId == lookup.SpanId);
        }

        (agent.GetTagItem("docsearch.agent.model_calls"), agent.GetTagItem("docsearch.agent.tool_calls")).ShouldBe(((object)2, (object)2));
        ask.GetTagItem("docsearch.answer.outcome").ShouldBe("answered");

        var metrics = telemetry.Metrics();
        metrics.Sum("docsearch.answers", ("method", "agent"), ("outcome", "answered")).ShouldBe(1);
        metrics.Sum("docsearch.agent.tool_calls", ("tool", "search"), ("ok", true)).ShouldBe(1);
        metrics.Sum("docsearch.agent.tool_calls", ("tool", "read"), ("ok", true)).ShouldBe(1);
        metrics.Sum("docsearch.answer.model_calls", ("method", "agent")).ShouldBe(2);
    }

    [Fact]
    public async Task A_streamed_answer_is_one_trace_too_and_its_started_event_has_the_trace_id()
    {
        using var telemetry = new Telemetry(fixture);
        var trace = ActivityTraceId.CreateRandom();
        using var message = new HttpRequestMessage(HttpMethod.Post, "/api/ask")
        {
            Content = JsonContent.Create(new { question = "What did the Lion want from the Wizard of Oz?", method = "rag" }),
        };
        message.Headers.Add("traceparent", $"00-{trace.ToHexString()}-{ActivitySpanId.CreateRandom().ToHexString()}-01");
        message.Headers.Accept.ParseAdd("text/event-stream");

        using var response = await telemetry.Client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);

        body.ShouldContain($"\"traceId\":\"{trace.ToHexString()}\"");
        var spans = telemetry.SpansOf(trace);
        var request = spans.Single(s => s.Source.Name == "Microsoft.AspNetCore");
        var ask = Single(spans, "ask rag");
        ask.ParentSpanId.ShouldBe(request.SpanId);
        Single(spans, "search").ParentSpanId.ShouldBe(ask.SpanId);
        spans.Count(s => s.DisplayName == ChatSpan).ShouldBe(2);
    }

    [Fact]
    public async Task With_content_capture_the_spans_carry_the_question_and_the_prompts()
    {
        using var telemetry = new Telemetry(fixture, new Dictionary<string, string?> { ["Telemetry:CaptureContent"] = "true" });
        const string question = "Where did the Tin Woodman keep his oil can?";

        var (_, trace) = await telemetry.AskAsync(new { question, method = "rag" });

        var spans = telemetry.SpansOf(trace);
        Single(spans, "ask rag").GetTagItem("docsearch.ask.question").ShouldBe(question);
        spans.Where(s => s.DisplayName == ChatSpan)
            .ShouldContain(s => s.TagObjects.Any(t => (Convert.ToString(t.Value, CultureInfo.InvariantCulture) ?? "").Contains(question)));
    }

    [Fact]
    public async Task Content_capture_outside_development_stops_the_service_at_startup()
    {
        await using var factory = new DocSearchApiFactory(
            postgres,
            fixture.ConnectionString,
            new Dictionary<string, string?> { ["Telemetry:CaptureContent"] = "true" },
            environment: "Production");

        var error = Should.Throw<OptionsValidationException>(() => factory.CreateClient());
        error.Message.ShouldContain("Telemetry:CaptureContent is allowed only in Development");
    }

    private static Activity Single(IReadOnlyList<Activity> spans, string name) => spans.Where(s => s.DisplayName == name).ShouldHaveSingleItem();

    /// <summary>An API of the fixture with the in-memory exporters added to its OpenTelemetry pipeline.</summary>
    private sealed class Telemetry : IDisposable
    {
        private readonly List<Activity> _spans = [];
        private readonly List<MetricSnapshot> _metrics = [];
        private readonly DocSearchApiFactory _factory;

        public Telemetry(AnswersApiFixture fixture, IReadOnlyDictionary<string, string?>? settings = null)
        {
            _factory = fixture.CreateFactory(settings, services => services.AddOpenTelemetry()
                .WithTracing(tracing => tracing.AddInMemoryExporter(_spans))
                .WithMetrics(metrics => metrics.AddInMemoryExporter(_metrics)));
            Client = _factory.CreateClient();
        }

        public HttpClient Client { get; }

        /// <summary>Asks with a new trace id in <c>traceparent</c>; the response and that trace id.</summary>
        public async Task<(AskResponse Response, ActivityTraceId Trace)> AskAsync(object request)
        {
            var trace = ActivityTraceId.CreateRandom();
            using var message = new HttpRequestMessage(HttpMethod.Post, "/api/ask") { Content = JsonContent.Create(request) };
            message.Headers.Add("traceparent", $"00-{trace.ToHexString()}-{ActivitySpanId.CreateRandom().ToHexString()}-01");
            using var response = await Client.SendAsync(message, Ct);
            response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
            return ((await response.Content.ReadFromJsonAsync<AskResponse>(Json, Ct))!, trace);
        }

        /// <summary>The exported spans of a trace (the request span ends after the response is read: wait for it).</summary>
        public IReadOnlyList<Activity> SpansOf(ActivityTraceId trace)
        {
            for (var i = 0; i < 100; i++)
            {
                lock (_spans)
                {
                    if (_spans.Any(s => s.TraceId == trace && s.Source.Name == "Microsoft.AspNetCore"))
                    {
                        return [.. _spans.Where(s => s.TraceId == trace)];
                    }
                }

                Thread.Sleep(20);
            }

            throw new InvalidOperationException($"No request span of trace {trace}.");
        }

        /// <summary>The metrics now: one export of the cumulative values.</summary>
        public MetricValues Metrics()
        {
            _metrics.Clear();
            _factory.Services.GetRequiredService<MeterProvider>().ForceFlush().ShouldBeTrue();
            return new MetricValues([.. _metrics]);
        }

        public void Dispose()
        {
            Client.Dispose();
            _factory.Dispose();
        }
    }

    /// <summary>The values of one export, summed over the points whose tags match.</summary>
    private sealed class MetricValues(IReadOnlyList<MetricSnapshot> snapshots)
    {
        public double Sum(string name, params (string Key, object Value)[] tags) =>
            Points(name, tags).Sum(p => p.Type switch
            {
                MetricType.LongSum or MetricType.LongSumNonMonotonic => p.Point.GetSumLong(),
                MetricType.DoubleSum or MetricType.DoubleSumNonMonotonic => p.Point.GetSumDouble(),
                MetricType.Histogram or MetricType.ExponentialHistogram => p.Point.GetHistogramSum(),
                _ => 0,
            });

        public long Count(string name, params (string Key, object Value)[] tags) => Points(name, tags).Sum(p => p.Point.GetHistogramCount());

        private IEnumerable<(MetricType Type, MetricPoint Point)> Points(string name, (string Key, object Value)[] tags)
        {
            foreach (var snapshot in snapshots.Where(s => s.Name == name))
            {
                foreach (var point in snapshot.MetricPoints)
                {
                    var pointTags = new Dictionary<string, object?>(StringComparer.Ordinal);
                    foreach (var tag in point.Tags)
                    {
                        pointTags[tag.Key] = tag.Value;
                    }

                    if (tags.All(t => pointTags.TryGetValue(t.Key, out var value) && Equals(value, t.Value)))
                    {
                        yield return (snapshot.MetricType, point);
                    }
                }
            }
        }
    }
}
