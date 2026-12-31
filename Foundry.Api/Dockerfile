# ── Build stage ──────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first so restore layer is cached independently of source changes.
COPY src/Foundry.Domain/Foundry.Domain.csproj                           src/Foundry.Domain/
COPY src/Foundry.Application/Foundry.Application.csproj                 src/Foundry.Application/
COPY src/Foundry.Infrastructure/Foundry.Infrastructure.csproj           src/Foundry.Infrastructure/
COPY src/Foundry.Api/Foundry.Api.csproj                                 src/Foundry.Api/

# Restore only the API project and its dependencies.
RUN dotnet restore src/Foundry.Api/Foundry.Api.csproj

# Copy the rest of the source and publish.
COPY src/ src/
RUN dotnet publish src/Foundry.Api/Foundry.Api.csproj \
    --no-restore \
    --configuration Release \
    --output /app/publish

# ── Runtime stage ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Non-root user for security.
RUN groupadd --system appgroup && useradd --system --gid appgroup appuser
USER appuser

COPY --from=build --chown=appuser:appgroup /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Foundry.Api.dll"]
