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
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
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
