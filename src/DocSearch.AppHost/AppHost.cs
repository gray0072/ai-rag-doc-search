var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL 17 with pgvector (spec 09 §1). The tag pins the pgvector release (0.8.7 on PostgreSQL 17), so a rebuild of
// the image cannot change the vector code under the parity numbers; the integration tests use the same image.
// Persistent lifetime: the container keeps running between AppHost runs, so restarts are fast and the import stays.
// Names carry the project prefix (owner's Docker rule): `docker ps -a --filter name=docsearch` finds it.
var postgres = builder.AddPostgres("postgres")
    .WithImage("pgvector/pgvector", "0.8.7-pg17")
    .WithContainerName("docsearch-postgres")
    .WithDataVolume("docsearch-postgres-data")
    .WithLifetime(ContainerLifetime.Persistent);

var database = postgres.AddDatabase("docsearch");

// The API reads the OpenRouter key from its own user secrets (Development):
// `dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Api`.
var api = builder.AddProject<Projects.DocSearch_Api>("api")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/health");

// The web app (I16, ADR-0011): the Vite dev server of src/web, `npm install` before the start. The API address comes as
// service discovery variables; the dev server proxies the browser's /api calls to it (src/web/vite.config.ts).
builder.AddViteApp("web", "../web")
    .WithNpm(install: true)
    .WithReference(api)
    .WaitFor(api)
    .WithExternalHttpEndpoints();

await builder.Build().RunAsync();
