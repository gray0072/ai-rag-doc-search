using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DocSearch.Infrastructure.Persistence;

public static partial class DatabaseSetup
{
    /// <summary>Name of the connection string and of the Aspire database resource.</summary>
    public const string ConnectionName = "docsearch";

    /// <summary>Config flag: apply pending migrations on startup (on in Development and in the integration tests).</summary>
    public const string MigrateOnStartupKey = "Database:MigrateOnStartup";

    /// <summary>Key of the advisory lock held while migrations are applied.</summary>
    private const long MigrationLockKey = 0x44_53_4D_49_47; // "DSMIG"

    internal static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options
            .UseNpgsql(connectionString, npgsql => npgsql
                .MigrationsHistoryTable("__ef_migrations_history", DocSearchDbContext.Schema)
                // pgvector: the vector column type and the Npgsql mapping of Pgvector.Vector parameters.
                .UseVector())
            .UseSnakeCaseNamingConvention();

    /// <summary>
    /// Registers <see cref="DocSearchDbContext"/> and enriches it with Aspire defaults: connection retries, a DbContext
    /// health check (part of <c>/health</c>), OpenTelemetry tracing and metrics for Npgsql.
    /// </summary>
    public static IHostApplicationBuilder AddDatabase(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var connectionString = builder.Configuration.GetConnectionString(ConnectionName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionName}' is not configured. Run the service through the AppHost "
                + "(`dotnet run --project src/DocSearch.AppHost`) or set ConnectionStrings:docsearch.");

        builder.Services.AddDbContextPool<DocSearchDbContext>(options => Configure(options, connectionString));
        builder.EnrichNpgsqlDbContext<DocSearchDbContext>();

        return builder;
    }

    /// <summary>
    /// Applies pending migrations. A session-level advisory lock makes concurrent starts (parallel integration test
    /// hosts, later several replicas) apply them one at a time; the others then find nothing pending.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseSetup));

        await db.Database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_lock({MigrationLockKey})", cancellationToken).ConfigureAwait(false);
            try
            {
                var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).ToList();
                if (pending.Count == 0)
                {
                    return;
                }

                LogApplyingMigrations(logger, pending.Count, pending);
                await db.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_unlock({MigrationLockKey})", CancellationToken.None).ConfigureAwait(false);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync().ConfigureAwait(false);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying {Count} migration(s): {Migrations}")]
    private static partial void LogApplyingMigrations(ILogger logger, int count, IReadOnlyList<string> migrations);
}
