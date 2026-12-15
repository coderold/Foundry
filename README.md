# Foundry

A VS Code extension that teaches full-stack .NET development by having you build a real project, day by day.

You learn by doing — not by watching videos or reading docs. Each day you write real C# code, run real checks, make a real Git commit, and move on. The backend that tracks your progress is itself a production-quality ASP.NET Core API built with the same patterns the curriculum teaches.

---

## How it works

```
You write code in VS Code
        ↓
Extension runs local checks (dotnet build / file exists / pattern match)
        ↓
All checks pass → extension shows suggested commit message + explanation
        ↓
You commit: git commit -m "feat(domain): add User entity"
        ↓
Extension detects the commit, submits the SHA to the Foundry API
        ↓
API validates → marks task complete → updates streak
```

Sign in with GitHub — no separate account needed.

---

## Curriculum

Eight modules, each building on the last:

| Module | Topics |
|--------|--------|
| 1 | C# fundamentals |
| 2 | ASP.NET Core minimal API |
| 3 | EF Core + PostgreSQL |
| 4 | Clean Architecture |
| 5 | Auth + JWT |
| 6 | Docker |
| 7 | Git workflows |
| 8 | Deploy to Azure |

Each day has 1–3 tasks. Each task ends with a Git commit using a [Conventional Commit](https://www.conventionalcommits.org/) message — the extension suggests the message, explains the format, and validates it before submitting your work.

---

## Streak system

Complete at least one task per day to keep your streak alive. You have **3 lives**. Each missed day costs one life. When all three are gone your streak resets. Lives restore on reset so you can always start over.

---

## Backend stack

- **ASP.NET Core 10** minimal API
- **Clean Architecture** — Domain → Application → Infrastructure → Api
- **EF Core 10 + PostgreSQL** — full entity configs, Postgres-native `jsonb` columns
- **MediatR** — CQRS, one handler per command/query
- **FluentValidation** — pipeline behavior, commands validated before handlers run
- **Hangfire + PostgreSQL** — nightly streak maintenance job
- **GitHub OAuth** — sign in with GitHub, no passwords
- **JWT** — issued by the API after OAuth, stored in VS Code SecretStorage
- **Swagger** — available at `/swagger` in development

---

## Running locally

### Prerequisites

- [Docker](https://www.docker.com/) and Docker Compose
- A [GitHub OAuth App](https://github.com/settings/applications/new) with callback URL `http://localhost:8080/api/auth/callback`

### 1. Clone

```bash
git clone https://github.com/coderold/Foundry.git
cd Foundry
```

### 2. Configure

```bash
cp .env.example .env
# Edit .env — set POSTGRES_PASSWORD, JWT_SECRET, GITHUB_CLIENT_ID, GITHUB_CLIENT_SECRET
```

### 3. Run

```bash
docker compose up --build
# API:              http://localhost:8080
# Swagger:          http://localhost:8080/swagger
# Hangfire:         http://localhost:8080/hangfire  (not shown in production)
```

Migrations run automatically on startup.

### Running without Docker

If you prefer to run the API directly with the .NET SDK:

```bash
# Start Postgres
docker run -d --name foundry-db \
  -e POSTGRES_DB=foundry -e POSTGRES_USER=foundry -e POSTGRES_PASSWORD=foundry \
  -p 5432:5432 postgres:16-alpine

# Configure secrets
cd Foundry.Api/src/Foundry.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=foundry;Username=foundry;Password=foundry"
dotnet user-secrets set "Jwt:Secret" "$(openssl rand -hex 32)"
dotnet user-secrets set "GitHub:ClientId" "<your-client-id>"
dotnet user-secrets set "GitHub:ClientSecret" "<your-client-secret>"

# Run
dotnet run
# API:     http://localhost:5206
# Swagger: http://localhost:5206/swagger
```

---

## Tests

```bash
# Domain unit tests (no dependencies)
dotnet test Foundry.Api/tests/Foundry.Domain.Tests

# Integration tests (requires Docker)
dotnet test Foundry.Api/tests/Foundry.Api.IntegrationTests

# Everything
dotnet test Foundry.Api/Foundry.slnx
```

---

## Adding an EF Core migration

```bash
export FOUNDRY_DB="Host=localhost;Port=5432;Database=foundry;Username=foundry;Password=foundry"

dotnet ef migrations add <MigrationName> \
  --project Foundry.Api/src/Foundry.Infrastructure \
  --startup-project Foundry.Api/src/Foundry.Api \
  --output-dir Persistence/Migrations
```
---

## Deployment

The API runs on **Azure App Service** with **Azure Database for PostgreSQL**, covered by [Azure for Students](https://azure.microsoft.com/en-us/free/students/).

### One-time setup

```bash
# Set required env vars, then run:
export DB_ADMIN_PASSWORD="<strong-password>"
export JWT_SECRET="$(openssl rand -hex 32)"
export GITHUB_CLIENT_ID="<your-oauth-app-client-id>"
export GITHUB_CLIENT_SECRET="<your-oauth-app-client-secret>"
export GITHUB_REPO="coderold/Foundry"

bash infra/azure-setup.sh
```

The script creates:
- Azure resource group
- PostgreSQL Flexible Server (Burstable B1ms)
- App Service plan (B1 Linux) + Web App configured to pull from GHCR
- A service principal with a federated OIDC credential for GitHub Actions (no stored client secret)

At the end it prints the three secrets and one variable to add to your GitHub repo.

### Automatic deploys

After the one-time setup, every push to `main` that passes CI automatically deploys to Azure via the `deploy.yml` workflow. No manual steps needed.

---

## License

MIT
