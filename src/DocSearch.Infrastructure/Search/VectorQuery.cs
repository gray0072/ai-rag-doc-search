using System.Globalization;
using Npgsql;
using NpgsqlTypes;
using Pgvector;

namespace DocSearch.Infrastructure.Search;

/// <summary>What a vector query searches: the index of one configuration, limited to some books and edition languages.</summary>
/// <param name="Chunking">The <c>chunks.chunking</c> of the configuration (<see cref="Ingestion.IndexIdentity.Chunking"/>).</param>
/// <param name="Model">The <c>chunk_embeddings.model</c>.</param>
/// <param name="Dimensions">The <c>chunk_embeddings.dimensions</c>.</param>
/// <param name="Editions">The configuration's editions, in its order: the tie-break of equal distances, as the in-memory index.</param>
/// <param name="Books">Only these books; null: all.</param>
/// <param name="Languages">Only editions in these languages (<c>retrieval.editionLanguages</c>); null: all.</param>
internal sealed record VectorFilter(
    string Chunking,
    string Model,
    int Dimensions,
    IReadOnlyList<string> Editions,
    IReadOnlyCollection<string>? Books = null,
    IReadOnlyCollection<string>? Languages = null);

/// <summary>One row of <see cref="VectorQuery"/>: a chunk and its cosine distance to the query.</summary>
internal sealed record VectorRow(
    string ChunkId,
    string Edition,
    int Chapter,
    int Start,
    int End,
    string Text,
    int Tokens,
    IReadOnlyList<string> ParagraphIds,
    double Distance);

/// <summary>
/// The vector query of the service (spec 09 §4, ADR-0009), the only SQL that searches vectors. Two forms
/// (<see cref="VectorIndexMode"/>):
/// <list type="bullet">
/// <item><b>Exact</b> (default): the cosine distance (<c>&lt;=&gt;</c>, 0 = same direction, 2 = opposite) of every chunk
/// vector of the configuration's chunking, model and dimensions, limited to the editions, books and languages of the
/// filter, sorted, the top <c>depth</c> taken.</item>
/// <item><b>Hnsw</b>: an inner query orders by the <c>halfvec</c> distance, so the partial expression index
/// <see cref="HnswIndexName"/> (the migration <c>I14_AddHnswIndex</c>) can return the top <c>depth</c> candidates with the
/// filters applied during the graph walk (iterative scan, pgvector 0.8; the planner is told to take the index,
/// <see cref="SetHnswAsync"/>); the outer query orders these candidates by the
/// exact distance of the full vectors, so the scores and ties are those of the exact scan. (Fetching ef_search = 200
/// candidates and cutting after the exact sort was measured too: top-100 overlap 0.9986 instead of 0.9981, +10 ms; not
/// worth it, ADR-0009.) The dimension is inlined (an integer of the configuration), since a partial index
/// is used only when the query repeats its predicate literally.</item>
/// </list>
/// Both forms search only the served version of each document (I17, spec 11 §2: the join on
/// <c>editions.served_document_id</c>), so a new version becomes visible at once and completely when its transaction
/// commits. Equal distances are ordered as the in-memory <c>DenseIndex</c> orders equal scores: by the position of the edition in
/// the configuration, then by the chunk's position in the edition (<c>chunks.ordinal</c>).
/// <para>
/// AI note: pgvector computes the distance in single precision and returns it as a double; the in-memory index
/// normalizes the vectors and takes a single-precision dot product. The two cosines agree to about 1e-7, so only
/// candidates closer than that can change places. HNSW is approximate: a candidate the walk misses never reaches the
/// reranker; ADR-0009 measured how often that happens on this corpus.
/// </para>
/// </summary>
internal static class VectorQuery
{
    /// <summary>pgvector's limit for an HNSW index on <c>vector</c>.</summary>
    public const int VectorMaxIndexDimensions = 2000;

    /// <summary>pgvector's limit for an HNSW index on <c>halfvec</c>.</summary>
    public const int HalfvecMaxDimensions = 4000;

    /// <summary>The partial HNSW index of the vectors of one dimension (created for 3072 by the migration <c>I14_AddHnswIndex</c>).</summary>
    public static string HnswIndexName(int dimensions) =>
        string.Create(CultureInfo.InvariantCulture, $"ix_chunk_embeddings_hnsw_{dimensions}");

    /// <summary>The SQL with the filter's optional conditions. Parameters: <c>@query</c> (vector), <c>@chunking</c>,
    /// <c>@model</c>, <c>@dimensions</c>, <c>@editions</c> (text[]), <c>@books</c> and <c>@languages</c> (text[], only with
    /// that filter), <c>@depth</c>.</summary>
    public static string Sql(VectorFilter filter, VectorIndexMode mode = VectorIndexMode.Exact)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var conditions = $"{(filter.Books is null ? "" : " AND d.book = ANY(@books)")}{(filter.Languages is null ? "" : " AND d.language = ANY(@languages)")}";
        if (mode == VectorIndexMode.Exact)
        {
            return $"""
                SELECT c.corpus_id, d.edition, c.chapter, c.start_offset, c.end_offset, c.text, c.tokens, c.paragraph_ids,
                       e.vector <=> @query AS distance
                FROM docs.chunk_embeddings e
                JOIN docs.chunks c ON c.id = e.chunk_id
                JOIN docs.documents d ON d.id = c.document_id
                JOIN docs.editions s ON s.served_document_id = d.id
                WHERE e.model = @model AND e.dimensions = @dimensions AND c.chunking = @chunking AND d.edition = ANY(@editions){conditions}
                ORDER BY distance, array_position(@editions, d.edition), c.ordinal
                LIMIT @depth
                """;
        }

        if (filter.Dimensions is < 1 or > HalfvecMaxDimensions)
        {
            throw new ArgumentException($"HNSW on halfvec supports 1 to {HalfvecMaxDimensions} dimensions, not {filter.Dimensions}.", nameof(filter));
        }

        var halfvec = string.Create(CultureInfo.InvariantCulture, $"halfvec({filter.Dimensions})");
        var dimensions = filter.Dimensions.ToString(CultureInfo.InvariantCulture);
        return $"""
            WITH candidates AS MATERIALIZED (
                SELECT c.corpus_id, d.edition, c.chapter, c.start_offset, c.end_offset, c.text, c.tokens, c.paragraph_ids,
                       c.ordinal, e.vector
                FROM docs.chunk_embeddings e
                JOIN docs.chunks c ON c.id = e.chunk_id
                JOIN docs.documents d ON d.id = c.document_id
                JOIN docs.editions s ON s.served_document_id = d.id
                WHERE e.dimensions = {dimensions} AND e.model = @model AND e.dimensions = @dimensions AND c.chunking = @chunking AND d.edition = ANY(@editions){conditions}
                ORDER BY e.vector::{halfvec} <=> @query::{halfvec}
                LIMIT @depth)
            SELECT corpus_id, edition, chapter, start_offset, end_offset, text, tokens, paragraph_ids,
                   vector <=> @query AS distance
            FROM candidates
            ORDER BY distance, array_position(@editions, edition), ordinal
            """;
    }

    /// <summary>
    /// The command of a query vector, on <paramref name="connection"/> (which must map pgvector's <c>vector</c>: the EF
    /// Core context's connection does); <paramref name="options"/> null is the exact scan.
    /// </summary>
    public static NpgsqlCommand Create(
        NpgsqlConnection connection, ReadOnlyMemory<float> query, VectorFilter filter, int depth, SearchOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(filter);
        var mode = options?.VectorIndex ?? VectorIndexMode.Exact;
        var command = new NpgsqlCommand(Sql(filter, mode), connection);
        command.Parameters.Add(new NpgsqlParameter("query", new Vector(query)));
        command.Parameters.Add(new NpgsqlParameter("chunking", filter.Chunking));
        command.Parameters.Add(new NpgsqlParameter("model", filter.Model));
        command.Parameters.Add(new NpgsqlParameter("dimensions", filter.Dimensions));
        command.Parameters.Add(TextArray("editions", filter.Editions));
        if (filter.Books is not null)
        {
            command.Parameters.Add(TextArray("books", filter.Books));
        }

        if (filter.Languages is not null)
        {
            command.Parameters.Add(TextArray("languages", filter.Languages));
        }

        command.Parameters.Add(new NpgsqlParameter("depth", depth));
        return command;
    }

    /// <summary>
    /// Runs the query; the caller opens the connection. In <c>Hnsw</c> mode the query runs in its own transaction with
    /// the settings of <see cref="SetHnswAsync"/> for that transaction only.
    /// </summary>
    public static async Task<IReadOnlyList<VectorRow>> RunAsync(
        NpgsqlConnection connection, ReadOnlyMemory<float> query, VectorFilter filter, int depth, SearchOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(options);
        if (options.VectorIndex == VectorIndexMode.Exact)
        {
            return await ReadAsync(connection, query, filter, depth, options, transaction: null, cancellationToken).ConfigureAwait(false);
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await SetHnswAsync(connection, transaction, options.EfSearchFor(depth), cancellationToken).ConfigureAwait(false);
        var rows = await ReadAsync(connection, query, filter, depth, options, transaction, cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return rows;
    }

    /// <summary>
    /// Sets the HNSW search parameters for the rest of <paramref name="transaction"/> (<c>SET LOCAL</c>):
    /// <list type="bullet">
    /// <item><c>hnsw.ef_search</c> (<see cref="SearchOptions.EfSearchFor"/>) and <c>hnsw.iterative_scan = relaxed_order</c>:
    /// a scan returns at most ef_search rows unless the iterative scan goes on when the filters remove candidates;
    /// relaxed order is safe because the outer query sorts again.</item>
    /// <item><c>enable_seqscan</c> and <c>enable_sort</c> off, so the planner takes the index: <c>Hnsw</c> is a choice of
    /// the operator, and on a small table (930 vectors) the planner's estimate prefers a scan and a sort of the halfvec
    /// expression, the slowest form (ADR-0009). Where no index matches (another dimension) the scan is still the only
    /// plan and runs. <c>jit</c> off: the penalty of the outer sort, which cannot be avoided, would make the plan look
    /// expensive enough for JIT compilation (~0.8 s).</item>
    /// </list>
    /// </summary>
    public static async Task SetHnswAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, int efSearch, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT set_config('hnsw.ef_search', @ef, true), set_config('hnsw.iterative_scan', 'relaxed_order', true), "
            + "set_config('enable_seqscan', 'off', true), set_config('enable_sort', 'off', true), set_config('jit', 'off', true)",
            connection,
            transaction);
        command.Parameters.Add(new NpgsqlParameter("ef", efSearch.ToString(CultureInfo.InvariantCulture)));
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<IReadOnlyList<VectorRow>> ReadAsync(
        NpgsqlConnection connection,
        ReadOnlyMemory<float> query,
        VectorFilter filter,
        int depth,
        SearchOptions options,
        NpgsqlTransaction? transaction,
        CancellationToken cancellationToken)
    {
        await using var command = Create(connection, query, filter, depth, options);
        command.Transaction = transaction;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var rows = new List<VectorRow>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new VectorRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetInt32(3),
                reader.GetInt32(4),
                reader.GetString(5),
                reader.GetInt32(6),
                reader.GetFieldValue<string[]>(7),
                reader.GetDouble(8)));
        }

        return rows;
    }

    private static NpgsqlParameter TextArray(string name, IEnumerable<string> values) =>
        new(name, NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = values.ToArray() };
}
