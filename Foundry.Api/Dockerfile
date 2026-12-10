# ── Build stage ──────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and all project files first so restore layer is cached
# independently of source changes.
COPY Foundry.slnx ./
COPY src/Foundry.Domain/Foundry.Domain.csproj                           src/Foundry.Domain/
COPY src/Foundry.Application/Foundry.Application.csproj                 src/Foundry.Application/
COPY src/Foundry.Infrastructure/Foundry.Infrastructure.csproj           src/Foundry.Infrastructure/
COPY src/Foundry.Api/Foundry.Api.csproj                                 src/Foundry.Api/
COPY tests/Foundry.Domain.Tests/Foundry.Domain.Tests.csproj             tests/Foundry.Domain.Tests/
COPY tests/Foundry.Application.Tests/Foundry.Application.Tests.csproj   tests/Foundry.Application.Tests/
COPY tests/Foundry.Api.IntegrationTests/Foundry.Api.IntegrationTests.csproj tests/Foundry.Api.IntegrationTests/

# Restore the whole solution so all transitive deps are resolved.
RUN dotnet restore Foundry.slnx

# Copy the rest of the source and publish.
COPY src/ src/
RUN dotnet publish src/Foundry.Api/Foundry.Api.csproj \
    --configuration Release \
    --output /app/publish

# ── Runtime stage ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Non-root user for security.
RUN groupadd --system appgroup && useradd --system --gid appgroup appuser
USER appuser

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Foundry.Api.dll"]
