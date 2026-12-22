# syntax=docker/dockerfile:1
# The API image of the deployment (I21, spec 15 §2, ADR-0016): the service with its job worker (ADR-0012).
#   docker build -f deploy/docker/api.Dockerfile -t docsearch-api:local .
# The build context is the repository root (.dockerignore keeps it small, without secrets or private books).

FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /src

# Restore first: this layer is reused while the project files and package versions do not change.
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/DocSearch.Api/DocSearch.Api.csproj src/DocSearch.Api/
COPY src/DocSearch.AI/DocSearch.AI.csproj src/DocSearch.AI/
COPY src/DocSearch.Core/DocSearch.Core.csproj src/DocSearch.Core/
COPY src/DocSearch.Infrastructure/DocSearch.Infrastructure.csproj src/DocSearch.Infrastructure/
COPY src/DocSearch.Pipeline/DocSearch.Pipeline.csproj src/DocSearch.Pipeline/
COPY src/DocSearch.ServiceDefaults/DocSearch.ServiceDefaults.csproj src/DocSearch.ServiceDefaults/
RUN dotnet restore src/DocSearch.Api/DocSearch.Api.csproj

COPY src/DocSearch.Api/ src/DocSearch.Api/
COPY src/DocSearch.AI/ src/DocSearch.AI/
COPY src/DocSearch.Core/ src/DocSearch.Core/
COPY src/DocSearch.Infrastructure/ src/DocSearch.Infrastructure/
COPY src/DocSearch.Pipeline/ src/DocSearch.Pipeline/
COPY src/DocSearch.ServiceDefaults/ src/DocSearch.ServiceDefaults/

# Framework-dependent and portable (no apphost): the same output runs on amd64 and arm64 base images. The folder of
# the AI cache is made here because the runtime image has no shell; a named volume mounted on it copies its owner.
RUN dotnet publish src/DocSearch.Api/DocSearch.Api.csproj -c Release -o /out --no-restore -p:UseAppHost=false \
    && mkdir -p /state/ai-cache /state/keys

# Chiseled: no shell, no package manager, the non-root user `app` (uid 1654). "extra" adds ICU and time zones (the
# ru and sv cultures).
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble-chiseled-extra AS api
# Every image of the project carries this label: docker images --filter label=project=docsearch finds them.
LABEL project=docsearch
WORKDIR /app
COPY --from=build /out ./
# The repository layout for the files the service reads (spec 09 §5): DocSearch.slnx marks the root for
# RepositoryPaths, so Pipeline:ConfigFile, Corpus:BooksPath and the configFile of POST /api/admin/reindex resolve as
# in the repository. Only the English editions are imported; the translations are small and stay readable.
COPY DocSearch.slnx ./
COPY data/books/ data/books/
COPY evals/configs/ evals/configs/
COPY --from=build --chown=1654:1654 /state /var/lib/docsearch
ENV ASPNETCORE_HTTP_PORTS=8080 \
    AI__CachePath=/var/lib/docsearch/ai-cache/ai-cache.db \
    DataProtection__KeysPath=/var/lib/docsearch/keys
EXPOSE 8080
# No curl in the image: the API probes itself (HealthProbe). /health checks the database too. The start period covers
# the migrations and the first import, which embeds the books when the AI cache is empty; during it the check runs
# every 2 s (Docker Engine 25+), so the services that wait for the API start soon after it.
HEALTHCHECK --interval=10s --timeout=6s --start-period=180s --start-interval=2s --retries=3 \
    CMD ["dotnet", "/app/DocSearch.Api.dll", "healthcheck"]
ENTRYPOINT ["dotnet", "DocSearch.Api.dll"]
