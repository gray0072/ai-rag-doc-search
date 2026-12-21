using System.Net.Http.Json;
using System.Text.Json;
using DocSearch.Core.Chunking;
using DocSearch.Core.Retrieval;

namespace DocSearch.Lab.Eval;

/// <summary>
/// The configuration a service reports with every search (spec 09 §4): what <c>lab eval retrieval --api</c> checks
/// against the <c>-c</c> configuration and writes into the report.
/// </summary>
public sealed record ApiConfiguration(string Name, string File, string Chunking, string Embedding);

/// <summary>The service a run searched through (<c>--api</c>): its base URL and the configuration it reported.</summary>
public sealed record ApiRun(string Url, ApiConfiguration Configuration);

/// <summary>
/// A retriever that sends each query to <c>POST {url}/api/search</c> of the service (spec 09 §6, the parity check of
/// I14) and maps the hits back to the lab's chunks by id, so the evaluator scores them like an in-memory run. The
/// service runs its own pipeline (vector search in pgvector, reranker); the lab only asks and checks: the first
/// response must name the expected configuration (name, chunking, embedding profile), and every hit must be a chunk of
/// the lab's chunking of that configuration with the same edition and offsets.
/// </summary>
/// <remarks>
/// The query's text and its <see cref="SearchQuery.Books"/> filter go to the service (the evaluator sets no books; a
/// book router of the configuration runs inside the service, as it runs inside the in-memory pipeline). The service
/// detects the language from the text, as <c>lab search</c> does; it matters only with <c>retrieval.editionLanguages</c>.
/// Timings are the service's stages plus <c>http</c>: the round trip minus the service's own time (transport, JSON).
/// </remarks>
public sealed class ApiRetriever(
    HttpClient http, string url, string configName, string chunking, string? embedding, Func<string, Chunk?> chunks, TimeProvider timeProvider) : IRetriever
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Uri _endpoint = new(url.TrimEnd('/') + "/api/search", UriKind.Absolute);

    public string Name => $"api {url}";

    /// <summary>The configuration of the first response; null before it.</summary>
    public ApiConfiguration? Configuration { get; private set; }

    public async Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var started = timeProvider.GetTimestamp();
        HttpResponseMessage response;
        try
        {
            var books = query.Books?.Order(StringComparer.Ordinal).ToList();
            response = await http.PostAsJsonAsync(_endpoint, new SearchRequest(query.Text, depth, books), Json, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new HttpRequestException($"POST {_endpoint}: {ex.Message} Is the API running (dotnet run --project src/DocSearch.AppHost)?", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var problem = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                throw new HttpRequestException($"POST {_endpoint} ({query.Id}): {(int)response.StatusCode} {response.ReasonPhrase}: {problem}", null, response.StatusCode);
            }

            var body = await response.Content.ReadFromJsonAsync<SearchResponse>(Json, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidDataException($"POST {_endpoint} ({query.Id}): empty response.");
            var roundTrip = timeProvider.GetElapsedTime(started);
            Check(body.Configuration);

            var hits = body.Hits.OrderBy(h => h.Rank).Select(h => new SearchHit(Resolve(h, query.Id), h.Score)).ToList();
            var timings = body.Timings.Select(t => new StageTiming(t.Stage, TimeSpan.FromMilliseconds(t.Ms))).ToList();
            timings.Add(new StageTiming("http", TimeSpan.FromMilliseconds(Math.Max(0, roundTrip.TotalMilliseconds - body.TotalMs))));
            return new RetrievalResult(hits, timings, body.Books, body.Problems is { Count: > 0 } p ? p : null);
        }
    }

    /// <summary>Refuses a service that runs another configuration: its numbers would not be comparable.</summary>
    private void Check(ApiConfiguration? reported)
    {
        if (Configuration is not null && reported == Configuration)
        {
            return;
        }

        if (reported is null)
        {
            throw new InvalidDataException($"POST {_endpoint}: the response names no configuration.");
        }

        var differences = new List<string>();
        if (!string.Equals(reported.Name, configName, StringComparison.Ordinal))
        {
            differences.Add($"name '{reported.Name}', expected '{configName}'");
        }

        if (!string.Equals(reported.Chunking, chunking, StringComparison.Ordinal))
        {
            differences.Add($"chunking '{reported.Chunking}', expected '{chunking}'");
        }

        if (!string.Equals(reported.Embedding, embedding, StringComparison.OrdinalIgnoreCase))
        {
            differences.Add($"embedding '{reported.Embedding}', expected '{embedding ?? "none"}'");
        }

        if (differences.Count > 0)
        {
            throw new ArgumentException($"The API at {url} runs another configuration ({reported.File}): {string.Join("; ", differences)}.");
        }

        Configuration = reported;
    }

    private Chunk Resolve(SearchHitResponse hit, string queryId)
    {
        var chunk = chunks(hit.ChunkId)
            ?? throw new InvalidDataException($"The API returned chunk {hit.ChunkId} for {queryId}, which the lab's chunking ({chunking}) does not have: the API's index differs.");
        return chunk.Edition == hit.Edition && chunk.Start == hit.Start && chunk.End == hit.End
            ? chunk
            : throw new InvalidDataException(
                $"The API's chunk {hit.ChunkId} is {hit.Edition} {hit.Start}..{hit.End}, the lab's {chunk.Edition} {chunk.Start}..{chunk.End}: the API's index differs.");
    }

    // The JSON of POST /api/search that the lab reads (the API's contracts, spec 09 §4; the lab does not reference the API).
    private sealed record SearchRequest(string Question, int K, IReadOnlyList<string>? Books);

    private sealed record SearchHitResponse(int Rank, double Score, string ChunkId, string Edition, int Start, int End);

    private sealed record SearchTiming(string Stage, double Ms);

    private sealed record SearchResponse(
        ApiConfiguration? Configuration, IReadOnlyList<string>? Books, IReadOnlyList<SearchHitResponse> Hits, IReadOnlyList<SearchTiming> Timings, double TotalMs,
        IReadOnlyList<string>? Problems);
}
