---
name: foundry-api-ef-workflow
description: >-
  Develop, test, migrate, and deploy Foundry.Api (.NET 10 Clean Architecture API
  with EF Core and PostgreSQL). Use when changing Domain/Application/Infrastructure/Api
  layers, creating EF Core migrations, running unit or integration tests, or reviewing
  CI/CD and Docker deployment steps.
---

# Foundry.Api & EF Core Workflow

## Architecture

Solution: `Foundry.Api/Foundry.slnx` (.NET 10)
- `src/Foundry.Domain`: entities (`Curriculum`, `Module`, `Day`, `Step`, `VerificationCheck`, `QuizQuestion`, `Enrollment`, `DayProgress`, `StepCompletion`, `StreakRecord`, `LibraryEntry`), enums, domain rules.
- `src/Foundry.Application`: MediatR commands/queries, FluentValidation validators, `VerificationEngine` and strategies.
- `src/Foundry.Infrastructure`: `AppDbContext`, EF Core entity configs, migrations, `CurriculumSeeder`, background jobs.
- `src/Foundry.Api`: minimal API endpoints (`Endpoints/`), GitHub OAuth auth, `Program.cs`.

## Build & Test Commands

```bash
dotnet restore Foundry.Api/Foundry.slnx
dotnet build Foundry.Api/Foundry.slnx --no-restore --configuration Release
```

Unit tests (no external dependencies):

```bash
dotnet test Foundry.Api/tests/Foundry.Domain.Tests --no-restore
dotnet test Foundry.Api/tests/Foundry.Application.Tests --no-restore
```

Integration tests (uses Testcontainers + real PostgreSQL — requires Docker daemon):

```bash
dotnet test Foundry.Api/tests/Foundry.Api.IntegrationTests --no-restore
```

If Docker is unavailable (e.g., inside a restricted sandbox), note that integration test failures caused by Docker socket errors are environmental and verify compilation separately.

## EF Core Migrations

Add a migration from the repo root:

```bash
dotnet ef migrations add <MigrationName> \
  --project Foundry.Api/src/Foundry.Infrastructure \
  --startup-project Foundry.Api/src/Foundry.Api \
  --output-dir Persistence/Migrations
```

When adding non-trivial DTO properties (like `TimelineDayDto.HasQuiz`), prefer optional/defaulted parameters so older clients and positional callers remain compatible.

## CI/CD & Deployment

- **CI** (`.github/workflows/ci.yml`): runs on pushes and PRs to `main` — builds Release, runs domain/application unit tests, runs Testcontainers integration tests, builds Docker image, pushes `ghcr.io/<owner>/foundry-api:latest` & `sha-*` on `main`, and packages `Foundry.Extensions/*.vsix` as an artifact.
- **Deploy** (`.github/workflows/deploy.yml`): triggers automatically after CI succeeds on `main` and deploys the GHCR image to Azure Web App (`vars.AZURE_WEBAPP_NAME`).
