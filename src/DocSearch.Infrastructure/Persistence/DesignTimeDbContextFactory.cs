using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DocSearch.Infrastructure.Persistence;

/// <summary>
/// Used only by <c>dotnet ef</c> to add migrations without starting the API. The connection string is a placeholder:
/// adding a migration does not connect to the database.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<DocSearchDbContext>
{
    public DocSearchDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<DocSearchDbContext>();
        DatabaseSetup.Configure(builder, "Host=localhost;Database=docsearch");
        return new DocSearchDbContext(builder.Options);
    }
}
