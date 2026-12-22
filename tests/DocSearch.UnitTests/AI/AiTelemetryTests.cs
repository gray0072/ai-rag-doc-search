using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using DocSearch.AI.Caching;
using DocSearch.AI.Providers;
using DocSearch.AI.Telemetry;
using DocSearch.AI.Usage;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;

namespace DocSearch.UnitTests.AI;

/// <summary>
/// Telemetry of the AI calls (I19, spec 13): the GenAI middleware inside the cache (a hit is a cache span and no GenAI
/// span), content only on request, the usage scope of one unit of work, and the <c>docsearch.ai.*</c> metrics.
/// </summary>
public sealed class AiTelemetryTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ChatMessage[] Messages(string question) => [new(ChatRole.System, "Answer briefly."), new(ChatRole.User, question)];

    [Fact]
    public async Task A_provider_call_is_a_genai_span_inside_the_cache_span_and_a_cache_hit_is_only_a_cache_span()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = Providers(fake, cache, new AiTelemetryOptions(Enabled: true));
        var client = providers.CreateChatClient();
        using var spans = new SpanCollector(AiTelemetry.SourceName);

        await client.GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);
        await client.GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);

        var lookups = spans.Named("cache chat");
        lookups.Count.ShouldBe(2);
        lookups.Select(s => s.GetTagItem(AiTelemetry.CacheHitTag)).ShouldBe([false, true]);
        var chat = spans.Named("chat fake-chat").ShouldHaveSingleItem();
        chat.ParentSpanId.ShouldBe(lookups[0].SpanId);
        spans.ChildrenOf(lookups[1]).ShouldBeEmpty();
        chat.GetTagItem("gen_ai.usage.input_tokens").ShouldBe(40);
        chat.GetTagItem("gen_ai.usage.output_tokens").ShouldBe(10);
        chat.GetTagItem(AiTelemetry.ProfileTag).ShouldBe("chat");
        chat.GetTagItem(AiTelemetry.CostTag).ShouldBe((double)(((40 * 1m) + (10 * 2m)) / 1_000_000m));

        // Content is off by default: the question is in no tag.
        spans.TagValues.ShouldAllBe(v => !v.Contains("Who is Dorothy?"));
    }

    [Fact]
    public async Task Content_is_recorded_only_when_capture_is_on()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = Providers(fake, cache, new AiTelemetryOptions(Enabled: true, CaptureContent: true));
        using var spans = new SpanCollector(AiTelemetry.SourceName);

        await providers.CreateChatClient().GetResponseAsync(Messages("Who is the Tin Woodman?"), cancellationToken: Ct);

        spans.Named("chat fake-chat").ShouldHaveSingleItem();
        spans.TagValues.ShouldContain(v => v.Contains("Who is the Tin Woodman?"));
    }

    [Fact]
    public async Task Without_telemetry_the_lab_gets_no_genai_span()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = Providers(fake, cache, AiTelemetryOptions.Off);
        using var spans = new SpanCollector(AiTelemetry.SourceName);

        await providers.CreateChatClient().GetResponseAsync(Messages("Who is Toto?"), cancellationToken: Ct);
        await providers.CreateEmbedder().EmbedDocumentsAsync(["a dog"], Ct);

        spans.Spans.Select(s => s.DisplayName).Order(StringComparer.Ordinal).ShouldBe(["cache chat", "cache embeddings"]);
    }

    [Fact]
    public async Task An_embedding_call_records_hits_and_misses_and_one_genai_span_per_batch()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = Providers(fake, cache, new AiTelemetryOptions(Enabled: true));
        var embedder = providers.CreateEmbedder();
        await embedder.EmbedDocumentsAsync(["one"], Ct);
        using var spans = new SpanCollector(AiTelemetry.SourceName);

        // The profile's batch size is 2: three new texts are two provider calls.
        await embedder.EmbedDocumentsAsync(["one", "two", "three", "four"], Ct);

        var lookup = spans.Named("cache embeddings").ShouldHaveSingleItem();
        (lookup.GetTagItem(AiTelemetry.CacheHitsTag), lookup.GetTagItem(AiTelemetry.CacheMissesTag)).ShouldBe((1, 3));
        var calls = spans.Named("embeddings fake-embed");
        calls.Count.ShouldBe(2);
        calls.ShouldAllBe(c => c.ParentSpanId == lookup.SpanId);
    }

    [Fact]
    public async Task A_usage_scope_counts_the_calls_of_its_async_flow_and_parallel_tasks_and_passes_them_to_the_outer_scope()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = Providers(fake, cache, AiTelemetryOptions.Off);
        var client = providers.CreateChatClient();
        await client.GetResponseAsync(Messages("Before the scope"), cancellationToken: Ct);

        using var outer = AiUsageScope.Begin();
        AiUsageSummary inner;
        using (var scope = AiUsageScope.Begin())
        {
            await Task.WhenAll(
                Task.Run(() => client.GetResponseAsync(Messages("One"), cancellationToken: Ct), Ct),
                Task.Run(() => client.GetResponseAsync(Messages("Two"), cancellationToken: Ct), Ct));
            await client.GetResponseAsync(Messages("One"), cancellationToken: Ct); // a cache hit
            inner = scope.Summary();
            AiUsageScope.Current.ShouldBe(scope);
        }

        AiUsageScope.Current.ShouldBe(outer);
        await client.GetResponseAsync(Messages("Three"), cancellationToken: Ct);

        (inner.ProviderCalls, inner.CacheHits, inner.InputTokens, inner.OutputTokens).ShouldBe((2, 1, 80L, 20L));
        inner.PaidUsd.ShouldBe(2 * ((40 * 1m) + (10 * 2m)) / 1_000_000m);
        outer.Summary().ProviderCalls.ShouldBe(3);
        providers.Ledger.Entries.Count.ShouldBe(5);
    }

    [Fact]
    public async Task The_ledger_feeds_the_ai_metrics_with_calls_cache_hits_tokens_and_cost()
    {
        using var factory = new TestMeterFactory();
        var metrics = new AiMetrics(factory);
        var measurements = new ConcurrentQueue<(string Name, double Value, Dictionary<string, object?> Tags)>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (ReferenceEquals(instrument.Meter.Scope, factory))
            {
                l.EnableMeasurementEvents(instrument);
            }
        };
        listener.SetMeasurementEventCallback<long>((i, v, tags, _) => measurements.Enqueue((i.Name, v, tags.ToArray().ToDictionary(t => t.Key, t => t.Value))));
        listener.SetMeasurementEventCallback<double>((i, v, tags, _) => measurements.Enqueue((i.Name, v, tags.ToArray().ToDictionary(t => t.Key, t => t.Value))));
        listener.Start();

        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = new AiProviders(TestAi.Options(fake.Dimensions), cache, new AiUsageLedger(metrics.Record), NullLoggerFactory.Instance, TimeProvider.System, fake.CreateHandler);
        var client = providers.CreateChatClient();
        await client.GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);
        await client.GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);

        double Sum(string name, string? direction = null) =>
            measurements.Where(m => m.Name == name && (direction is null || Equals(m.Tags["direction"], direction))).Sum(m => m.Value);
        Sum("docsearch.ai.calls").ShouldBe(1);
        Sum("docsearch.ai.cache.hits").ShouldBe(1);
        Sum("docsearch.ai.tokens", "input").ShouldBe(40);
        Sum("docsearch.ai.tokens", "output").ShouldBe(10);
        Sum("docsearch.ai.cost").ShouldBe((double)(((40 * 1m) + (10 * 2m)) / 1_000_000m), 1e-12);
        measurements.Where(m => m.Name == "docsearch.ai.calls").ShouldAllBe(m => (string)m.Tags["profile"]! == "chat" && (string)m.Tags["operation"]! == "chat");
    }

    /// <summary>Meters scoped to the test, so measurements of other tests do not count.</summary>
    private sealed class TestMeterFactory : IMeterFactory
    {
        private readonly ConcurrentBag<Meter> _meters = [];

        public Meter Create(MeterOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            options.Scope = this;
            var meter = new Meter(options);
            _meters.Add(meter);
            return meter;
        }

        public void Dispose()
        {
            foreach (var meter in _meters)
            {
                meter.Dispose();
            }
        }
    }

    private static AiProviders Providers(FakeOpenAIProvider fake, SqliteAiCache cache, AiTelemetryOptions telemetry) =>
        new(TestAi.Options(fake.Dimensions), cache, new AiUsageLedger(), NullLoggerFactory.Instance, TimeProvider.System, fake.CreateHandler)
        {
            Telemetry = telemetry,
        };
}
