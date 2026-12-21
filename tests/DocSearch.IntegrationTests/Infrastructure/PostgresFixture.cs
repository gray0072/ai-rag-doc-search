using DocSearch.IntegrationTests.Infrastructure;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresFixture))]

namespace DocSearch.IntegrationTests.Infrastructure;

/// <summary>
/// One PostgreSQL + pgvector container for the whole test assembly, the same image as the AppHost. Named and labeled
/// with the project (owner's Docker rule); Testcontainers removes it after the run. Tests that change data must clean
/// up after themselves or use their own database (<see cref="CreateDatabaseAsync"/>).
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string Image = "pgvector/pgvector:0.8.7-pg17";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image)
        .WithName($"docsearch-tests-postgres-{Guid.NewGuid():N}"[..32])
        .WithLabel("project", "docsearch")
        .WithDatabase("docsearch")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    /// <summary>Creates an empty database in the same container, for tests that must not share data.</summary>
    public async Task<string> CreateDatabaseAsync(string name)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
        await command.ExecuteNonQueryAsync();

        return new NpgsqlConnectionStringBuilder(ConnectionString) { Database = name }.ConnectionString;
    }

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
