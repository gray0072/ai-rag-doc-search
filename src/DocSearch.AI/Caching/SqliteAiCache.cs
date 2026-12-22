using System.Collections.Concurrent;
using System.IO.Compression;
using Microsoft.Data.Sqlite;

namespace DocSearch.AI.Caching;

/// <summary>Kinds of cached values: one namespace each, so a key of one kind never meets another.</summary>
public static class AiCacheKinds
{
    public const string Embedding = "embedding";
    public const string Chat = "chat";

    /// <summary>A cross-encoder score of one (query, document) pair.</summary>
    public const string Rerank = "rerank";
}

/// <summary>
/// The on-disk cache of AI outputs (spec 02 §6): one SQLite file in <c>.cache/</c>, a table of
/// (kind, key) → value. Keys are hashes over everything that changes the output; the model id is stored next to them
/// so the entries of one model can be inspected or deleted (<c>DELETE FROM entries WHERE model = …</c>). Deleting the
/// file is always safe.
/// <para>
/// Why SQLite: an index build of one configuration writes ~10k vectors at once and an experiment reads them back in one
/// query; one file with transactions is simpler and faster than thousands of small files, and needs no server.
/// </para>
/// One connection, guarded by a lock: Microsoft.Data.Sqlite runs synchronously anyway, and calls are short.
/// </summary>
public sealed class SqliteAiCache : IAsyncDisposable, IDisposable
{
    private const int KeysPerQuery = 500;

    private readonly SqliteConnection _connection;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly TimeProvider _timeProvider;
    private ConcurrentDictionary<(string Kind, string Key), byte>? _recorded;

    private SqliteAiCache(SqliteConnection connection, TimeProvider timeProvider)
    {
        _connection = connection;
        _timeProvider = timeProvider;
    }

    /// <summary>Opens (and creates) the cache file. Pass <c>:memory:</c> for a cache that lives as long as the object (tests).</summary>
    public static SqliteAiCache Open(string path, TimeProvider? timeProvider = null)
    {
        if (path != ":memory:")
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (directory is not null)
            {
                Directory.CreateDirectory(directory);
            }
        }

        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        connection.Open();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                PRAGMA journal_mode = WAL;
                PRAGMA synchronous = NORMAL;
                CREATE TABLE IF NOT EXISTS entries (
                    kind TEXT NOT NULL,
                    key TEXT NOT NULL,
                    model TEXT NOT NULL,
                    value BLOB NOT NULL,
                    created_utc TEXT NOT NULL,
                    PRIMARY KEY (kind, key)
                ) WITHOUT ROWID;
                """;
            command.ExecuteNonQuery();
        }

        return new SqliteAiCache(connection, timeProvider ?? TimeProvider.System);
    }

    /// <summary>The values of the keys that are in the cache; missing keys are absent from the result.</summary>
    public async Task<IReadOnlyDictionary<string, byte[]>> GetManyAsync(
        string kind, IReadOnlyCollection<string> keys, CancellationToken cancellationToken)
    {
        var found = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        if (keys.Count == 0)
        {
            return found;
        }

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            foreach (var chunk in keys.Distinct(StringComparer.Ordinal).Chunk(KeysPerQuery))
            {
                await using var command = _connection.CreateCommand();
                var names = new string[chunk.Length];
                for (var i = 0; i < chunk.Length; i++)
                {
                    names[i] = $"$k{i}";
                    command.Parameters.AddWithValue(names[i], chunk[i]);
                }

                command.Parameters.AddWithValue("$kind", kind);
                command.CommandText = $"SELECT key, value FROM entries WHERE kind = $kind AND key IN ({string.Join(", ", names)})";
                await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    found[reader.GetString(0)] = (byte[])reader.GetValue(1);
                    _recorded?.TryAdd((kind, reader.GetString(0)), 0);
                }
            }
        }
        finally
        {
            _lock.Release();
        }

        return found;
    }

    /// <summary>Stores values in one transaction; an existing key is replaced.</summary>
    public async Task SetManyAsync(
        string kind, string model, IEnumerable<KeyValuePair<string, byte[]>> entries, CancellationToken cancellationToken)
    {
        var created = _timeProvider.GetUtcNow().ToString("O", System.Globalization.CultureInfo.InvariantCulture);

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var transaction = (SqliteTransaction)await _connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = _connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT OR REPLACE INTO entries (kind, key, model, value, created_utc)
                VALUES ($kind, $key, $model, $value, $created)
                """;
            command.Parameters.AddWithValue("$kind", kind);
            command.Parameters.AddWithValue("$model", model);
            command.Parameters.AddWithValue("$created", created);
            var key = command.Parameters.Add("$key", SqliteType.Text);
            var value = command.Parameters.Add("$value", SqliteType.Blob);

            foreach (var entry in entries)
            {
                key.Value = entry.Key;
                value.Value = entry.Value;
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                _recorded?.TryAdd((kind, entry.Key), 0);
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Starts recording the keys this cache reads (hits) and writes, for <see cref="ExportAsync"/>: the entries one run
    /// needs (I20, the CI cache of ADR-0014). Calling it again keeps the keys recorded so far.
    /// </summary>
    public void StartRecording() => Interlocked.CompareExchange(ref _recorded, new(), null);

    /// <summary>The keys read or written since <see cref="StartRecording"/>; empty when not recording.</summary>
    public IReadOnlyCollection<(string Kind, string Key)> RecordedKeys => _recorded is { } recorded ? [.. recorded.Keys] : [];

    /// <summary>
    /// Writes the entries of <paramref name="keys"/> (missing ones are skipped) into a new cache file at
    /// <paramref name="path"/>, replacing it: in a fixed order (kind, key), compacted, without a journal; with a
    /// <c>.gz</c> path the file is gzipped. The same entries give the same bytes, so the file can be rebuilt from the full
    /// cache and checked against a recorded SHA-256. Returns the entries written per kind and model.
    /// </summary>
    public async Task<IReadOnlyList<(string Kind, string Model, long Count)>> ExportAsync(
        string path, IEnumerable<(string Kind, string Key)> keys, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(keys);
        var gzip = path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase);
        var final = Path.GetFullPath(path);
        var target = gzip ? final[..^3] + ".tmp" : final;
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        DeleteDatabase(target);

        var counts = new SortedDictionary<(string Kind, string Model), long>();
        await using (var output = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = target, Pooling = false }.ToString()))
        {
            await output.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using (var create = output.CreateCommand())
            {
                create.CommandText = """
                    PRAGMA journal_mode = DELETE;
                    CREATE TABLE entries (
                        kind TEXT NOT NULL,
                        key TEXT NOT NULL,
                        model TEXT NOT NULL,
                        value BLOB NOT NULL,
                        created_utc TEXT NOT NULL,
                        PRIMARY KEY (kind, key)
                    ) WITHOUT ROWID;
                    """;
                await create.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var transaction = (SqliteTransaction)await output.BeginTransactionAsync(cancellationToken).ConfigureAwait(false))
            {
                await using var insert = output.CreateCommand();
                insert.Transaction = transaction;
                insert.CommandText = "INSERT INTO entries (kind, key, model, value, created_utc) VALUES ($kind, $key, $model, $value, $created)";
                var kindParameter = insert.Parameters.Add("$kind", SqliteType.Text);
                var keyParameter = insert.Parameters.Add("$key", SqliteType.Text);
                var modelParameter = insert.Parameters.Add("$model", SqliteType.Text);
                var valueParameter = insert.Parameters.Add("$value", SqliteType.Blob);
                var createdParameter = insert.Parameters.Add("$created", SqliteType.Text);

                var byKind = keys.Distinct()
                    .GroupBy(k => k.Kind, k => k.Key, StringComparer.Ordinal)
                    .OrderBy(g => g.Key, StringComparer.Ordinal);
                foreach (var group in byKind)
                {
                    foreach (var chunk in group.Order(StringComparer.Ordinal).Chunk(KeysPerQuery))
                    {
                        var rows = await ReadEntriesAsync(group.Key, chunk, cancellationToken).ConfigureAwait(false);
                        foreach (var row in rows.OrderBy(r => r.Key, StringComparer.Ordinal))
                        {
                            kindParameter.Value = group.Key;
                            keyParameter.Value = row.Key;
                            modelParameter.Value = row.Model;
                            valueParameter.Value = row.Value;
                            createdParameter.Value = row.Created;
                            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                            counts[(group.Key, row.Model)] = counts.GetValueOrDefault((group.Key, row.Model)) + 1;
                        }
                    }
                }

                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            }

            await using var vacuum = output.CreateCommand();
            vacuum.CommandText = "VACUUM";
            await vacuum.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        if (gzip)
        {
            await using (var source = File.OpenRead(target))
            await using (var file = File.Create(final))
            await using (var compressed = new GZipStream(file, CompressionLevel.SmallestSize))
            {
                await source.CopyToAsync(compressed, cancellationToken).ConfigureAwait(false);
            }

            DeleteDatabase(target);
        }

        return [.. counts.Select(c => (c.Key.Kind, c.Key.Model, c.Value))];
    }

    /// <summary>Unpacks a cache file that <see cref="ExportAsync"/> wrote with a <c>.gz</c> path.</summary>
    public static async Task UnpackAsync(string gzipPath, string path, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        DeleteDatabase(path);
        await using var source = File.OpenRead(gzipPath);
        await using var decompressed = new GZipStream(source, CompressionMode.Decompress);
        await using var file = File.Create(path);
        await decompressed.CopyToAsync(file, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Entries per kind and model, for <c>lab cache stats</c>-like inspection and tests.</summary>
    public async Task<IReadOnlyList<(string Kind, string Model, long Count)>> CountAsync(CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var command = _connection.CreateCommand();
            command.CommandText = "SELECT kind, model, COUNT(*) FROM entries GROUP BY kind, model ORDER BY kind, model";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            var rows = new List<(string, string, long)>();
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                rows.Add((reader.GetString(0), reader.GetString(1), reader.GetInt64(2)));
            }

            return rows;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<List<(string Key, string Model, byte[] Value, string Created)>> ReadEntriesAsync(
        string kind, string[] keys, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var command = _connection.CreateCommand();
            var names = new string[keys.Length];
            for (var i = 0; i < keys.Length; i++)
            {
                names[i] = $"$k{i}";
                command.Parameters.AddWithValue(names[i], keys[i]);
            }

            command.Parameters.AddWithValue("$kind", kind);
            command.CommandText = $"SELECT key, model, value, created_utc FROM entries WHERE kind = $kind AND key IN ({string.Join(", ", names)})";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            var rows = new List<(string, string, byte[], string)>();
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                rows.Add((reader.GetString(0), reader.GetString(1), (byte[])reader.GetValue(2), reader.GetString(3)));
            }

            return rows;
        }
        finally
        {
            _lock.Release();
        }
    }

    private static void DeleteDatabase(string path)
    {
        foreach (var file in new[] { path, path + "-journal", path + "-wal", path + "-shm" })
        {
            File.Delete(file);
        }
    }

    public void Dispose()
    {
        _connection.Dispose();
        _lock.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync().ConfigureAwait(false);
        _lock.Dispose();
    }
}
