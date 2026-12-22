using DocSearch.Api.Hosting;
using DocSearch.Api.Modules.Access;
using DocSearch.Api.Modules.Answers;
using DocSearch.Api.Modules.Auth;
using DocSearch.Api.Modules.Conversations;
using DocSearch.Api.Modules.Documents;
using DocSearch.Api.Modules.Feedback;
using DocSearch.Api.Modules.Ingestion;
using DocSearch.Api.Modules.Library;
using DocSearch.Api.Modules.Paragraphs;
using DocSearch.Api.Modules.Search;
using DocSearch.Api.Modules.Usage;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Persistence;

// The container's health check (I21): `dotnet DocSearch.Api.dll healthcheck` probes the running API and exits.
if (HealthProbe.IsRequested(args))
{
    return await HealthProbe.RunAsync(
        HealthProbe.ResolveUrl(args, Environment.GetEnvironmentVariable("ASPNETCORE_HTTP_PORTS")), Console.Error);
}

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddDatabase();

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

// The AI services and the pipeline configuration file, both validated at startup (spec 09 §5).
builder.Services.AddPipelineAi(builder.Configuration);
builder.Services.AddServicePipeline(builder.Configuration);

// Users, the admin policy and the visitor of a request (I18): before the modules, whose client id resolver is a TryAdd.
builder.Services.AddAuthModule(builder.Configuration);

// Modules
builder.Services.AddIngestionModule(builder.Configuration);
builder.Services.AddSearchModule(builder.Configuration);
builder.Services.AddParagraphsModule(builder.Configuration);
builder.Services.AddAnswersModule(builder.Configuration);
builder.Services.AddConversationsModule(builder.Configuration);
builder.Services.AddLibraryModule(builder.Configuration);
builder.Services.AddDocumentsModule(builder.Configuration);
builder.Services.AddFeedbackModule(builder.Configuration);
builder.Services.AddUsageModule(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopmentOrTesting())
{
    app.MapOpenApi();
}

app.MapDefaultEndpoints();

// Modules
app.MapAuthEndpoints();
app.MapAccessEndpoints();
app.MapIngestionEndpoints();
app.MapSearchEndpoints();
app.MapParagraphsEndpoints();
app.MapAnswersEndpoints();
app.MapConversationsEndpoints();
app.MapLibraryEndpoints();
app.MapDocumentsEndpoints();
app.MapFeedbackEndpoints();
app.MapUsageEndpoints();

if (app.Configuration.GetValue<bool>(DatabaseSetup.MigrateOnStartupKey))
{
    await app.Services.MigrateDatabaseAsync();
}

// The admin role and the configured admin account (I18, spec 12 §2): Auth:Admin, its password from user secrets.
await app.Services.SeedAdminAsync(CancellationToken.None);

// After the migrations, before the endpoints serve requests; a failure is logged and the API still starts (spec 09 §3).
if (app.Configuration.ImportOnStartup())
{
    await app.Services.ImportOnStartupAsync();
}

await app.RunAsync();
return 0;
