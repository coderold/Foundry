using Foundry.Domain.Entities;
using Foundry.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Foundry.Infrastructure.Persistence;

/// <summary>
/// Seeds the Evently curriculum on startup if it does not already exist.
/// Uses deterministic GUIDs so the curriculum ID is stable across deployments.
/// </summary>
public static class CurriculumSeeder
{
    // Stable curriculum ID — used by the extension to enroll users.
    public static readonly Guid EventlyCurriculumId =
        new("a1b2c3d4-e5f6-7890-abcd-ef1234567890");

    public static async Task SeedAsync(AppDbContext db, ILogger logger)
    {
        if (await db.Curricula.AnyAsync(c => c.Id == EventlyCurriculumId))
            return;

        logger.LogInformation("Seeding Evently curriculum...");

        var curriculum = Curriculum.Create(
            "Evently — Build a Real Event Booking Platform",
            "Learn full-stack .NET development by building Evently, a real event booking platform. " +
            "You will go from C# basics to a deployed API with a React frontend, " +
            "covering Clean Architecture, EF Core, JWT auth, Docker, and React.",
            "1.0.0");

        // Fix the ID to the stable value.
        SetId(curriculum, EventlyCurriculumId);
        curriculum.Publish();

        db.Curricula.Add(curriculum);

        // ── Module 1: C# Fundamentals ─────────────────────────────────────────
        var mod1 = AddModule(db, curriculum.Id, "C# Fundamentals", 1);

        var l1 = AddLesson(db, mod1.Id,
            "Your First C# Program",
            "Get comfortable with C# syntax by writing a small console app that models an event.",
            1);
        AddTask(db, l1.Id,
            "Create the console project",
            "Run `dotnet new console -n Evently.Console` and verify it builds.",
            "dotnet build should succeed on a fresh console project.",
            1,
            "chore: scaffold console project",
            @"^chore\(console\):",
            "chore(scope): description — use chore for setup tasks that don't add features.",
            new[] {
                Check(VerificationCheckType.CommandSucceeds,
                    @"{""command"":""dotnet build"",""workingDirectory"":""Evently.Console""}"),
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Console/Program.cs""}"),
            });

        AddTask(db, l1.Id,
            "Print event details to the console",
            "In Program.cs, declare variables for an event name, date, and capacity. Print them formatted to the console.",
            "Program.cs should contain Console.WriteLine and variable declarations.",
            2,
            "feat(console): print event details",
            @"^feat\(console\):",
            "feat(scope): description — use feat when you add a new behaviour.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Console/Program.cs"",""pattern"":""Console\\.WriteLine""}"),
            });

        var l2 = AddLesson(db, mod1.Id,
            "Classes and Objects",
            "Move your event data into a proper C# class with properties and a constructor.",
            2);
        AddTask(db, l2.Id,
            "Create an Event class",
            "Create `Event.cs` with properties: Id (Guid), Name (string), Date (DateTime), Capacity (int).",
            "Event.cs must exist and contain a Guid Id property.",
            1,
            "feat(console): add Event class",
            @"^feat\(console\):",
            "feat(scope): description — adding a new class is a feature.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Console/Event.cs""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Console/Event.cs"",""pattern"":""public Guid Id""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Console/Event.cs"",""pattern"":""public string Name""}"),
            });

        AddTask(db, l2.Id,
            "Add an Attendee class and a registration list",
            "Create `Attendee.cs`. Add a `List<Attendee> Attendees` property to `Event`. Add a `Register(Attendee attendee)` method.",
            "Event.cs must contain a Register method.",
            2,
            "feat(console): add Attendee and registration",
            @"^feat\(console\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Console/Attendee.cs""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Console/Event.cs"",""pattern"":""void Register""}"),
            });

        var l3 = AddLesson(db, mod1.Id,
            "Collections and LINQ",
            "Work with lists of events and use LINQ to filter and sort them.",
            3);
        AddTask(db, l3.Id,
            "Filter upcoming events with LINQ",
            "Create a list of 5 events with different dates. Use LINQ to print only events happening in the future.",
            "Program.cs must use .Where( to filter.",
            1,
            "feat(console): filter events with LINQ",
            @"^feat\(console\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Console/Program.cs"",""pattern"":""\\.Where\\(""}"),
            });

        AddTask(db, l3.Id,
            "Handle invalid input with exceptions",
            "Add validation to `Event.Register`: throw an `InvalidOperationException` if the event is at capacity.",
            "Event.cs must contain throw new InvalidOperationException.",
            2,
            "feat(console): enforce capacity limit",
            @"^feat\(console\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Console/Event.cs"",""pattern"":""throw new InvalidOperationException""}"),
            });

        // ── Module 2: ASP.NET Core Basics ─────────────────────────────────────
        var mod2 = AddModule(db, curriculum.Id, "ASP.NET Core Basics", 2);

        var l4 = AddLesson(db, mod2.Id,
            "Scaffold the API",
            "Create the real project — Evently.Api — and get your first endpoint returning data.",
            1);
        AddTask(db, l4.Id,
            "Create Evently.Api",
            "Run `dotnet new webapi -n Evently.Api --no-openapi` and verify it builds and runs.",
            "Evently.Api/Program.cs must exist.",
            1,
            "chore: scaffold Evently.Api",
            @"^chore\(api\):",
            "chore(scope): description — scaffolding is a chore.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Api/Program.cs""}"),
                Check(VerificationCheckType.CommandSucceeds,
                    @"{""command"":""dotnet build"",""workingDirectory"":""Evently.Api""}"),
            });

        AddTask(db, l4.Id,
            "Add GET /events endpoint",
            "In Program.cs, add a `MapGet(\"/events\", ...)` endpoint that returns a hardcoded list of 2 events as JSON.",
            "Program.cs must contain MapGet and /events.",
            2,
            "feat(api): add GET /events endpoint",
            @"^feat\(api\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Api/Program.cs"",""pattern"":""MapGet""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Api/Program.cs"",""pattern"":""/events""}"),
            });

        var l5 = AddLesson(db, mod2.Id,
            "Route Params and Status Codes",
            "Add route parameters, handle missing resources, and return proper HTTP status codes.",
            2);
        AddTask(db, l5.Id,
            "Add GET /events/{id} with 404 handling",
            "Add a `MapGet(\"/events/{id}\", ...)` endpoint. Return 404 if the event is not found.",
            "Program.cs must contain Results.NotFound.",
            1,
            "feat(api): add GET /events/{id} with 404",
            @"^feat\(api\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Api/Program.cs"",""pattern"":""Results\\.NotFound""}"),
            });

        AddTask(db, l5.Id,
            "Add POST /events endpoint",
            "Add a `MapPost(\"/events\", ...)` endpoint that accepts a request body and returns 201 Created.",
            "Program.cs must contain Results.Created and MapPost.",
            2,
            "feat(api): add POST /events endpoint",
            @"^feat\(api\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Api/Program.cs"",""pattern"":""MapPost""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Api/Program.cs"",""pattern"":""Results\\.Created""}"),
            });

        // ── Module 3: Domain Layer ────────────────────────────────────────────
        var mod3 = AddModule(db, curriculum.Id, "Domain Layer", 3);

        var l6 = AddLesson(db, mod3.Id,
            "Clean Architecture — Domain Project",
            "Create the Domain layer. This is where your business rules live, with no dependencies on frameworks.",
            1);
        AddTask(db, l6.Id,
            "Create Evently.Domain project",
            "Run `dotnet new classlib -n Evently.Domain`. Add it to your solution. Delete Class1.cs.",
            "Evently.Domain/Evently.Domain.csproj must exist.",
            1,
            "chore: add Evently.Domain project",
            @"^chore\(domain\):",
            "chore(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Domain/Evently.Domain.csproj""}"),
            });

        AddTask(db, l6.Id,
            "Create the Event entity",
            "Create `Evently.Domain/Entities/Event.cs` with private setters, a static `Create` factory method, and a domain rule: event date must be in the future.",
            "Event.cs must have private setters and a Create method.",
            2,
            "feat(domain): add Event entity",
            @"^feat\(domain\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Domain/Entities/Event.cs""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Domain/Entities/Event.cs"",""pattern"":""private set""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Domain/Entities/Event.cs"",""pattern"":""public static Event Create""}"),
            });

        var l7 = AddLesson(db, mod3.Id,
            "Registration and Capacity",
            "Add the Registration entity and enforce the seat limit as a domain rule.",
            2);
        AddTask(db, l7.Id,
            "Create the Registration entity",
            "Create `Evently.Domain/Entities/Registration.cs` with AttendeeId, EventId, and RegisteredAt.",
            "Registration.cs must exist with an EventId property.",
            1,
            "feat(domain): add Registration entity",
            @"^feat\(domain\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Domain/Entities/Registration.cs""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Domain/Entities/Registration.cs"",""pattern"":""public Guid EventId""}"),
            });

        AddTask(db, l7.Id,
            "Enforce capacity on Event.Register",
            "Add a `Register(Guid attendeeId)` method to Event that adds a Registration. Throw a domain exception if the event is at capacity.",
            "Event.cs must contain a Register method and throw.",
            2,
            "feat(domain): enforce capacity in Event.Register",
            @"^feat\(domain\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Domain/Entities/Event.cs"",""pattern"":""public void Register""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Domain/Entities/Event.cs"",""pattern"":""throw""}"),
            });

        var l8 = AddLesson(db, mod3.Id,
            "Domain Exceptions",
            "Replace generic exceptions with typed domain exceptions that describe what actually went wrong.",
            3);
        AddTask(db, l8.Id,
            "Create domain exceptions",
            "Create `Evently.Domain/Exceptions/EventFullException.cs` and `EventNotFoundException.cs`. Use them in your Event entity.",
            "EventFullException.cs must exist.",
            1,
            "feat(domain): add typed domain exceptions",
            @"^feat\(domain\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Domain/Exceptions/EventFullException.cs""}"),
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Domain/Exceptions/EventNotFoundException.cs""}"),
            });

        // ── Module 4: EF Core + PostgreSQL ────────────────────────────────────
        var mod4 = AddModule(db, curriculum.Id, "EF Core + PostgreSQL", 4);

        var l9 = AddLesson(db, mod4.Id,
            "Infrastructure Project and DbContext",
            "Create the Infrastructure layer and connect to a real PostgreSQL database.",
            1);
        AddTask(db, l9.Id,
            "Create Evently.Infrastructure and AppDbContext",
            "Create `Evently.Infrastructure` classlib. Add Npgsql.EntityFrameworkCore.PostgreSQL. Create `AppDbContext` with a `DbSet<Event>` property.",
            "AppDbContext.cs must exist with a DbSet<Event>.",
            1,
            "chore: add Infrastructure project and AppDbContext",
            @"^chore\(infra\):",
            "chore(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Infrastructure/Persistence/AppDbContext.cs""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Infrastructure/Persistence/AppDbContext.cs"",""pattern"":""DbSet<Event>""}"),
            });

        AddTask(db, l9.Id,
            "Create the initial migration",
            "Run `dotnet ef migrations add InitialSchema` and verify the migration file was created.",
            "A Migrations folder must exist with a file containing InitialSchema.",
            2,
            "chore: add initial EF Core migration",
            @"^chore\(infra\):",
            "chore(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Infrastructure/Persistence/Migrations""}"),
            });

        var l10 = AddLesson(db, mod4.Id,
            "Seeding and Querying",
            "Seed sample events and query them from the real database.",
            2);
        AddTask(db, l10.Id,
            "Seed 3 sample events",
            "Create a `DataSeeder` class that inserts 3 events on startup if none exist. Run the app and verify events are in the DB.",
            "DataSeeder.cs must exist.",
            1,
            "feat(infra): add data seeder",
            @"^feat\(infra\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Infrastructure/Persistence/DataSeeder.cs""}"),
            });

        var l11 = AddLesson(db, mod4.Id,
            "Filtering and Pagination",
            "Add query parameters to GET /events so callers can filter by date and paginate results.",
            3);
        AddTask(db, l11.Id,
            "Add pagination to GET /events",
            "Update GET /events to accept `page` and `pageSize` query parameters. Return a paged result with total count.",
            "Program.cs or the events endpoint must reference pageSize.",
            1,
            "feat(api): paginate GET /events",
            @"^feat\(api\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Api/Program.cs"",""pattern"":""pageSize""}"),
            });

        // ── Module 5: Application Layer + CQRS ───────────────────────────────
        var mod5 = AddModule(db, curriculum.Id, "Application Layer and CQRS", 5);

        var l12 = AddLesson(db, mod5.Id,
            "MediatR and Commands",
            "Add the Application layer. Move business logic out of endpoints into MediatR command handlers.",
            1);
        AddTask(db, l12.Id,
            "Create Evently.Application and first command",
            "Create `Evently.Application` classlib. Add MediatR. Create `CreateEventCommand` and its handler.",
            "CreateEventCommand.cs must exist.",
            1,
            "feat(app): add CreateEventCommand",
            @"^feat\(app\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Application/Events/CreateEventCommand.cs""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Application/Events/CreateEventCommand.cs"",""pattern"":""IRequest""}"),
            });

        AddTask(db, l12.Id,
            "Add FluentValidation pipeline behavior",
            "Add FluentValidation. Create a `ValidationBehavior` MediatR pipeline. Add a validator for `CreateEventCommand`.",
            "ValidationBehavior.cs must exist.",
            2,
            "feat(app): add validation pipeline",
            @"^feat\(app\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Application/Common/Behaviors/ValidationBehavior.cs""}"),
            });

        var l13 = AddLesson(db, mod5.Id,
            "Queries and Registration",
            "Add queries for fetching events and implement the full registration flow.",
            2);
        AddTask(db, l13.Id,
            "Add GetEventsQuery and GetEventByIdQuery",
            "Create both queries and their handlers. Wire them to the API endpoints replacing the in-memory data.",
            "GetEventsQuery.cs must exist.",
            1,
            "feat(app): add event queries",
            @"^feat\(app\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Application/Events/GetEventsQuery.cs""}"),
            });

        AddTask(db, l13.Id,
            "Add RegisterForEventCommand",
            "Create `RegisterForEventCommand` and handler. It must enforce capacity, persist the registration, and return the registration ID.",
            "RegisterForEventCommand.cs must exist.",
            2,
            "feat(app): add RegisterForEventCommand",
            @"^feat\(app\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Application/Registrations/RegisterForEventCommand.cs""}"),
            });

        // ── Module 6: Auth ────────────────────────────────────────────────────
        var mod6 = AddModule(db, curriculum.Id, "Authentication with JWT", 6);

        var l14 = AddLesson(db, mod6.Id,
            "Users and Password Hashing",
            "Add a User entity and implement secure password hashing with BCrypt.",
            1);
        AddTask(db, l14.Id,
            "Create User entity and RegisterUserCommand",
            "Create `Evently.Domain/Entities/User.cs` with Email, PasswordHash, and DisplayName. Create `RegisterUserCommand` that hashes the password with BCrypt.",
            "User.cs must exist with a PasswordHash property.",
            1,
            "feat(domain): add User entity",
            @"^feat\(domain\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Domain/Entities/User.cs""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Domain/Entities/User.cs"",""pattern"":""PasswordHash""}"),
            });

        AddTask(db, l14.Id,
            "Implement LoginCommand and JWT issuance",
            "Create `LoginCommand`. Verify the password with BCrypt. Issue a JWT on success using `JwtSecurityTokenHandler`.",
            "LoginCommand.cs must exist and reference JwtSecurityTokenHandler.",
            2,
            "feat(app): add login and JWT issuance",
            @"^feat\(app\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Evently.Application/Auth/LoginCommand.cs""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Application/Auth/LoginCommand.cs"",""pattern"":""JwtSecurityTokenHandler""}"),
            });

        var l15 = AddLesson(db, mod6.Id,
            "Protecting Endpoints",
            "Add JWT middleware and protect the endpoints that require authentication.",
            2);
        AddTask(db, l15.Id,
            "Add JWT bearer auth middleware",
            "Add `AddAuthentication().AddJwtBearer(...)` to Program.cs. Add `UseAuthentication()` and `UseAuthorization()` to the pipeline.",
            "Program.cs must contain AddJwtBearer.",
            1,
            "feat(api): add JWT bearer middleware",
            @"^feat\(api\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Api/Program.cs"",""pattern"":""AddJwtBearer""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Api/Program.cs"",""pattern"":""UseAuthentication""}"),
            });

        AddTask(db, l15.Id,
            "Require auth on POST /events and POST /registrations",
            "Add `.RequireAuthorization()` to those two endpoints. Test that unauthenticated requests get 401.",
            "Program.cs must contain RequireAuthorization.",
            2,
            "feat(api): protect event creation and registration endpoints",
            @"^feat\(api\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Api/Program.cs"",""pattern"":""RequireAuthorization""}"),
            });

        // ── Module 7: Docker ──────────────────────────────────────────────────
        var mod7 = AddModule(db, curriculum.Id, "Docker", 7);

        var l16 = AddLesson(db, mod7.Id,
            "Containerise the API",
            "Package your API into a Docker image so it runs the same everywhere.",
            1);
        AddTask(db, l16.Id,
            "Write a Dockerfile for Evently.Api",
            "Create a multi-stage Dockerfile: SDK image to build, aspnet runtime image to run. Build it with `docker build`.",
            "Dockerfile must exist and contain FROM mcr.microsoft.com/dotnet/aspnet.",
            1,
            "chore: add Dockerfile for Evently.Api",
            @"^chore\(docker\):",
            "chore(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""Dockerfile""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Dockerfile"",""pattern"":""mcr\\.microsoft\\.com/dotnet/aspnet""}"),
            });

        var l17 = AddLesson(db, mod7.Id,
            "docker-compose for Local Dev",
            "Run the full stack locally with one command using docker-compose.",
            2);
        AddTask(db, l17.Id,
            "Write docker-compose.yml with API and PostgreSQL",
            "Create `docker-compose.yml` with two services: `api` and `db` (postgres:16-alpine). The api must depend_on db with a health check.",
            "docker-compose.yml must exist and contain depends_on.",
            1,
            "chore: add docker-compose for local dev",
            @"^chore\(docker\):",
            "chore(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""docker-compose.yml""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""docker-compose.yml"",""pattern"":""depends_on""}"),
            });

        // ── Module 8: React Frontend ──────────────────────────────────────────
        var mod8 = AddModule(db, curriculum.Id, "React Frontend", 8);

        var l18 = AddLesson(db, mod8.Id,
            "Minimal React — A Note Before You Start",
            "⚠️ This module teaches the minimum React needed to connect a frontend to your API. " +
            "React and TypeScript are not the focus of this course — .NET is. " +
            "The goal is employability: most .NET backend roles expect you to understand how a React frontend consumes an API. " +
            "You will not become a React developer from this module, but you will understand how the two sides talk to each other.",
            1);
        AddTask(db, l18.Id,
            "Scaffold Vite + React + TypeScript and configure CORS",
            "Run `npm create vite@latest evently-web -- --template react-ts`. In Program.cs add `AddCors` and allow your Vite dev server origin.",
            "evently-web/src/App.tsx must exist and Program.cs must contain AddCors.",
            1,
            "chore: scaffold React frontend and configure CORS",
            @"^chore\(web\):",
            "chore(scope): description.",
            new[] {
                Check(VerificationCheckType.FileExists,
                    @"{""path"":""evently-web/src/App.tsx""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""Evently.Api/Program.cs"",""pattern"":""AddCors""}"),
            });

        AddTask(db, l18.Id,
            "Fetch and display events from your API",
            "In App.tsx use `useEffect` and `fetch` to call GET /events. Display the event titles in a list.",
            "App.tsx must contain useEffect and fetch.",
            2,
            "feat(web): fetch and display events",
            @"^feat\(web\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""evently-web/src/App.tsx"",""pattern"":""useEffect""}"),
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""evently-web/src/App.tsx"",""pattern"":""fetch""}"),
            });

        var l19 = AddLesson(db, mod8.Id,
            "Event Detail and Registration",
            "Add a detail page and wire up the registration form to your API.",
            2);
        AddTask(db, l19.Id,
            "Add React Router and an event detail page",
            "Install `react-router-dom`. Add a route for `/events/:id`. Fetch and display the event details.",
            "App.tsx or a router file must contain BrowserRouter or createBrowserRouter.",
            1,
            "feat(web): add event detail page with React Router",
            @"^feat\(web\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""evently-web/src/App.tsx"",""pattern"":""Router""}"),
            });

        AddTask(db, l19.Id,
            "Add login form and attach JWT to requests",
            "Create a login form that calls POST /auth/login. Store the returned JWT in localStorage. Attach it as a Bearer token on the register button click.",
            "A login component must exist and reference localStorage.",
            2,
            "feat(web): add login and authenticated registration",
            @"^feat\(web\):",
            "feat(scope): description.",
            new[] {
                Check(VerificationCheckType.FileContains,
                    @"{""path"":""evently-web/src/App.tsx"",""pattern"":""localStorage""}"),
            });

        await db.SaveChangesAsync();
        logger.LogInformation("Evently curriculum seeded with ID {Id}", EventlyCurriculumId);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Domain.Entities.Module AddModule(
        AppDbContext db, Guid curriculumId, string title, int order)
    {
        var m = Domain.Entities.Module.Create(curriculumId, title, order);
        db.Modules.Add(m);
        return m;
    }

    private static Day AddLesson(
        AppDbContext db, Guid moduleId, string title, string summary, int order)
    {
        var d = Day.Create(moduleId, title, summary, order);
        db.Days.Add(d);
        return d;
    }

    private static void AddTask(
        AppDbContext db,
        Guid lessonId,
        string title,
        string instructions,
        string verificationHint,
        int order,
        string suggestedCommitMessage,
        string commitMessagePattern,
        string commitMessageExplanation,
        (VerificationCheckType type, string configJson)[] checks)
    {
        var task = LearningTask.Create(
            lessonId, title, $"{instructions}\n\n💡 {verificationHint}",
            order, suggestedCommitMessage, commitMessagePattern, commitMessageExplanation);

        db.LearningTasks.Add(task);

        for (int i = 0; i < checks.Length; i++)
        {
            var check = VerificationCheck.Create(task.Id, checks[i].type, checks[i].configJson, i + 1);
            db.VerificationChecks.Add(check);
        }
    }

    private static (VerificationCheckType, string) Check(
        VerificationCheckType type, string configJson) => (type, configJson);

    private static void SetId<T>(T entity, Guid id)
    {
        // Uses reflection to set the private Id on domain entities.
        var prop = typeof(T).GetProperty("Id") ??
            throw new InvalidOperationException($"No Id property on {typeof(T).Name}");
        prop.SetValue(entity, id);
    }
}
