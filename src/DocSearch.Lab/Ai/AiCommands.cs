using System.CommandLine;
using System.Globalization;
using DocSearch.AI.Chat;
using DocSearch.AI.Providers;
using DocSearch.AI.Usage;
using Microsoft.Extensions.AI;

namespace DocSearch.Lab.Ai;

/// <summary>
/// <c>lab models list</c>, <c>lab embed</c>, <c>lab chat</c>, <c>lab cache stats</c>: the smoke checks of the AI profiles
/// and the model inventory of I02. Log lines (cache hits, tokens, retries) go to the error writer.
/// </summary>
public static class AiCommands
{
    /// <summary>Providers with more models than this list only the configured ones unless <c>--all</c> or <c>--filter</c> is given.</summary>
    private const int FullListLimit = 60;

    public static IEnumerable<Command> Create(LabAiFactory factory, TextWriter output, TextWriter error)
    {
        yield return CreateModelsCommand(factory, output, error);
        yield return CreateEmbedCommand(factory, output, error);
        yield return CreateChatCommand(factory, output, error);
        yield return CreateCacheCommand(factory, output, error);
    }

    private static Command CreateModelsCommand(LabAiFactory factory, TextWriter output, TextWriter error)
    {
        var provider = new Option<string?>("--provider", "-p") { Description = "Provider (AI:Providers). Default: all." };
        var filter = new Option<string?>("--filter", "-f") { Description = "Only model ids that contain this text." };
        var all = new Option<bool>("--all") { Description = "List every model, also on providers with long lists (OpenRouter)." };
        var list = new Command("list", "What each provider's endpoint offers; marks the models that profiles use.") { provider, filter, all };
        list.SetAction((result, ct) => RunAsync(factory, error, session =>
            ListModelsAsync(session, result.GetValue(provider), result.GetValue(filter), result.GetValue(all), output, error, ct)));

        var models = new Command("models", "Models of the configured providers.");
        models.Subcommands.Add(list);
        return models;
    }

    private static Command CreateEmbedCommand(LabAiFactory factory, TextWriter output, TextWriter error)
    {
        var texts = new Argument<string[]>("text") { Description = "Texts to embed; with two or more, the cosine similarity of each to the first is printed.", Arity = ArgumentArity.OneOrMore };
        var profile = new Option<string?>("--profile", "-p") { Description = "Embedding profile (AI:EmbeddingProfiles). Default: AI:DefaultEmbeddingProfile." };
        var query = new Option<bool>("--query", "-q") { Description = "Embed as a search query (query prefix), not as a document." };
        var embed = new Command("embed", "Embed texts with a profile; cached on disk.") { texts, profile, query };
        embed.SetAction((result, ct) => RunAsync(factory, error, session =>
            EmbedAsync(session, result.GetValue(texts)!, result.GetValue(profile), result.GetValue(query), output, ct)));
        return embed;
    }

    private static Command CreateChatCommand(LabAiFactory factory, TextWriter output, TextWriter error)
    {
        var message = new Argument<string>("message") { Description = "The user message." };
        var profile = new Option<string?>("--profile", "-p") { Description = "Chat profile (AI:ChatProfiles). Default: AI:DefaultChatProfile." };
        var temperature = new Option<float?>("--temperature", "-t") { Description = "Overrides the profile's temperature." };
        var cache = new Option<bool?>("--cache") { Description = "Cache the response (only at temperature 0). Default: the profile's CacheResponses." };
        var chat = new Command("chat", "Send one message to a chat profile with the lab-chat prompt.") { message, profile, temperature, cache };
        chat.SetAction((result, ct) => RunAsync(factory, error, session =>
            ChatAsync(session, result.GetValue(message)!, result.GetValue(profile), result.GetValue(temperature), result.GetValue(cache), output, ct)));
        return chat;
    }

    private static Command CreateCacheCommand(LabAiFactory factory, TextWriter output, TextWriter error)
    {
        var stats = new Command("stats", "Entries of the AI cache per kind and model.");
        stats.SetAction((result, ct) => RunAsync(factory, error, async session =>
        {
            output.WriteLine("| Kind | Model | Entries |");
            output.WriteLine("|---|---|---:|");
            foreach (var (kind, model, count) in await session.Cache.CountAsync(ct).ConfigureAwait(false))
            {
                output.WriteLine(Invariant($"| {kind} | {model} | {count:N0} |"));
            }

            return 0;
        }));

        var cache = new Command("cache", "The on-disk cache of embeddings and chat responses (.cache/ai-cache.db).");
        cache.Subcommands.Add(stats);
        return cache;
    }

    internal static async Task<int> ListModelsAsync(
        LabAiSession session, string? providerName, string? filter, bool all, TextWriter output, TextWriter error, CancellationToken ct)
    {
        var options = session.Providers.Options;
        var providers = providerName is null ? [.. options.Providers.Keys] : new[] { AiOptions.CanonicalName(options.Providers, providerName) };
        var failed = 0;

        foreach (var name in providers)
        {
            var provider = options.GetProvider(name);
            output.WriteLine($"## {name} ({provider.Endpoint})");
            output.WriteLine();

            IReadOnlyList<ProviderModel> models;
            try
            {
                models = await session.Providers.ListModelsAsync(name, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TimeoutException or FormatException or System.Text.Json.JsonException)
            {
                output.WriteLine($"Not reachable: {ex.Message}");
                output.WriteLine();
                failed++;
                continue;
            }

            var used = ProfilesByModel(options, name);
            var shown = models
                .Where(m => filter is null || m.Id.Contains(filter, StringComparison.OrdinalIgnoreCase))
                .Where(m => all || filter is not null || models.Count <= FullListLimit || used.ContainsKey(m.Id))
                .OrderBy(m => m.Id, StringComparer.Ordinal)
                .ToList();

            output.WriteLine("| Model | List | Type | State | Quantization | Context | In $/M | Out $/M | Profiles |");
            output.WriteLine("|---|---|---|---|---|---:|---:|---:|---|");
            foreach (var model in shown)
            {
                output.WriteLine(Invariant(
                    $"| {model.Id} | {model.ListPath} | {model.Type} | {model.State} | {model.Quantization} | {model.ContextLength:N0} | {model.InputPerMTokUsd:0.###} | {model.OutputPerMTokUsd:0.###} | {string.Join(", ", used.GetValueOrDefault(model.Id) ?? [])} |"));
            }

            output.WriteLine();
            output.WriteLine(Invariant($"{shown.Count} of {models.Count} models shown."));
            var missing = used.Where(u => !models.Any(m => string.Equals(m.Id, u.Key, StringComparison.Ordinal))).ToList();
            foreach (var (model, profiles) in missing)
            {
                output.WriteLine($"Configured but not offered: {model} ({string.Join(", ", profiles)})");
            }

            output.WriteLine();
        }

        if (failed > 0)
        {
            await error.WriteLineAsync(Invariant($"{failed} provider(s) not reachable.")).ConfigureAwait(false);
        }

        return failed == 0 ? 0 : 3;
    }

    internal static async Task<int> EmbedAsync(
        LabAiSession session, IReadOnlyList<string> texts, string? profileName, bool asQuery, TextWriter output, CancellationToken ct)
    {
        var embedder = session.Providers.CreateEmbedder(profileName);
        var vectors = new List<ReadOnlyMemory<float>>();
        if (asQuery)
        {
            foreach (var text in texts)
            {
                vectors.Add(await embedder.EmbedQueryAsync(text, ct).ConfigureAwait(false));
            }
        }
        else
        {
            vectors.AddRange(await embedder.EmbedDocumentsAsync(texts, ct).ConfigureAwait(false));
        }

        var prefix = asQuery ? embedder.Options.QueryPrefix : embedder.Options.DocumentPrefix;
        output.WriteLine($"Profile {embedder.Profile} ({embedder.Model}), {(asQuery ? "query" : "document")} prefix \"{prefix}\"");
        for (var i = 0; i < texts.Count; i++)
        {
            var vector = vectors[i].Span;
            var head = string.Join(" ", vector[..Math.Min(6, vector.Length)].ToArray().Select(v => v.ToString("+0.0000;-0.0000", CultureInfo.InvariantCulture)));
            var similarity = i == 0 ? "" : Invariant($", cosine to [1] {Cosine(vectors[0].Span, vector):0.0000}");
            output.WriteLine(Invariant($"[{i + 1}] {vector.Length} dimensions, norm {Norm(vector):0.0000}{similarity}: {head} …"));
        }

        WriteUsage(session.Ledger, output);
        return 0;
    }

    internal static async Task<int> ChatAsync(
        LabAiSession session, string message, string? profileName, float? temperature, bool? cache, TextWriter output, CancellationToken ct)
    {
        var client = session.Providers.CreateChatClient(profileName, cache);
        var profile = session.Providers.Options.GetChatProfile(profileName ?? session.Providers.Options.DefaultChatProfile);
        var prompt = session.Prompts.Get("lab-chat");
        var options = new ChatOptions { Temperature = temperature };

        var response = await client.GetResponseAsync(
            [new ChatMessage(ChatRole.System, prompt.Text), new ChatMessage(ChatRole.User, message)], options, ct).ConfigureAwait(false);

        output.WriteLine(response.Text.Trim());
        output.WriteLine();
        var fromCache = response.IsFromCache();
        output.WriteLine(Invariant(
            $"Prompt {prompt.Id}, temperature {(temperature ?? profile.Temperature)?.ToString(CultureInfo.InvariantCulture) ?? "model default"}, reasoning {profile.ReasoningEffort?.ToString() ?? "model default"}{(fromCache ? ", from cache" : "")}"));
        WriteUsage(session.Ledger, output);
        return 0;
    }

    private static void WriteUsage(AiUsageLedger ledger, TextWriter output)
    {
        foreach (var total in ledger.Totals())
        {
            var cost = AiUsageLedger.FormatCost(total.CostUsd);
            output.WriteLine(Invariant(
                $"Usage {total.Profile} ({total.Model}): {total.Items} {(total.Operation == AiOperation.Chat ? "calls" : "texts")}, {total.CachedItems} from cache, {total.Requests} requests, {total.InputTokens:N0} input / {total.OutputTokens:N0} output tokens, {cost}, {total.Elapsed.TotalMilliseconds:N0} ms"));
        }
    }

    private static Dictionary<string, List<string>> ProfilesByModel(AiOptions options, string provider)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        void Add(string kind, string profile, ModelProfileOptions p)
        {
            if (string.Equals(p.Provider, provider, StringComparison.OrdinalIgnoreCase))
            {
                (map.TryGetValue(p.Model, out var list) ? list : map[p.Model] = []).Add($"{kind} {profile}");
            }
        }

        foreach (var (name, p) in options.ChatProfiles)
        {
            Add("chat", name, p);
        }

        foreach (var (name, p) in options.EmbeddingProfiles)
        {
            Add("embedding", name, p);
        }

        foreach (var (name, p) in options.RerankProfiles)
        {
            Add("rerank", name, p);
        }

        return map;
    }

    private static async Task<int> RunAsync(LabAiFactory factory, TextWriter error, Func<LabAiSession, Task<int>> action)
    {
        try
        {
            using var session = factory(error);
            return await action(session).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Configuration errors, provider errors (HTTP, timeouts, refused requests): one line, no stack trace.
            await error.WriteLineAsync($"{ex.GetType().Name}: {ex.Message}").ConfigureAwait(false);
            return 3;
        }
    }

    private static double Norm(ReadOnlySpan<float> v)
    {
        double sum = 0;
        foreach (var x in v)
        {
            sum += x * x;
        }

        return Math.Sqrt(sum);
    }

    private static double Cosine(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        double dot = 0;
        for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
        {
            dot += a[i] * b[i];
        }

        return dot / (Norm(a) * Norm(b));
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
