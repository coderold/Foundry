using Foundry.Domain.Entities;
using Foundry.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Foundry.Infrastructure.Persistence;

public static class CurriculumSeeder
{
    public static readonly Guid EventlyCurriculumId =
        new("a1b2c3d4-e5f6-7890-abcd-ef1234567890");

    // Populated during SeedAsync — used by UpdateConceptsAsync
    private static readonly Dictionary<string, string> _conceptCache = new();

    public static async Task SeedAsync(AppDbContext db, ILogger logger)
    {
        // If concept column is empty on existing lessons, update them in place
        // rather than deleting — avoids foreign key violations from existing enrollments.
        if (await db.Curricula.AnyAsync(c => c.Id == EventlyCurriculumId))
        {
            var needsConceptUpdate = await db.Days.AnyAsync(d => d.Concept == string.Empty);
            if (needsConceptUpdate)
            {
                logger.LogInformation("Updating lesson concept content...");
                await UpdateConceptsAsync(db);
            }
            return;
        }

        logger.LogInformation("Seeding Evently curriculum...");

        var curriculum = Curriculum.Create(
            "Evently — Build a Real Event Booking Platform",
            "Learn full-stack .NET by building Evently, a real event booking platform. " +
            "You go from C# basics to a deployed API with a React frontend, covering Clean Architecture, " +
            "EF Core, JWT auth, Docker, and React.",
            "1.0.0");

        SetId(curriculum, EventlyCurriculumId);
        curriculum.Publish();
        db.Curricula.Add(curriculum);

        // ── Module 1: C# Fundamentals ─────────────────────────────────────────
        var mod1 = AddModule(db, curriculum.Id, "C# Fundamentals", 1);

        var l1 = AddLesson(db, mod1.Id,
            "Your First C# Program",
            "Create a console project and print your first event to the terminal.",
            """
# Your First C# Program

Before building the API, you need to get comfortable with C#. In this module you will build a small console app that models an event booking system — the same domain as the full platform you will build later.

## What is a console app?

A console app runs in the terminal. It has no UI, no server — just code that runs top to bottom. It is the fastest way to learn a language because there is nothing else in the way.

## Create the project

Open your terminal and run:

```bash
dotnet new console -n Evently.Console
cd Evently.Console
dotnet run
```

You should see `Hello, World!` printed to the terminal. That means .NET is installed and working.

## Project structure

After running the command you will have:

```
Evently.Console/
  Program.cs          ← your code goes here
  Evently.Console.csproj  ← project configuration
```

## Your task

Open `Program.cs`. Replace the contents with code that declares three variables and prints them:

```csharp
string eventName = "dotnet conf";
DateTime eventDate = new DateTime(2027, 11, 15);
int capacity = 500;

Console.WriteLine($"Event: {eventName}");
Console.WriteLine($"Date: {eventDate:MMMM dd, yyyy}");
Console.WriteLine($"Capacity: {capacity} seats");
```

Run it with `dotnet run` and confirm the output looks right.

## Conventional Commits

Every task ends with a commit. This course teaches **Conventional Commits** — a standard format used in real teams:

```
<type>(<scope>): <description>
```

- `feat` — a new feature
- `chore` — setup, config, tooling (no feature added)
- `fix` — a bug fix

For this task the suggested message is:

```
chore(console): scaffold console project
```

`chore` because we are setting up, `console` is the scope, and the description says what we did.
""",
            1);

        AddTask(db, l1.Id,
            "Create the console project and print event details",
            "Run `dotnet new console -n Evently.Console`. In Program.cs declare variables for event name, date, and capacity. Print them with Console.WriteLine. Run `dotnet run` to verify the output.",
            "dotnet build must succeed and Program.cs must contain Console.WriteLine.",
            1,
            "chore(console): scaffold console project",
            @"^chore\(console\):",
            "Use `chore` for setup tasks that add no business logic.",
            new[] {
                Check(VerificationCheckType.CommandSucceeds, @"{""command"":""dotnet build"",""workingDirectory"":""Evently.Console""}"),
                Check(VerificationCheckType.FileExists, @"{""path"":""Evently.Console/Program.cs""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""Evently.Console/Program.cs"",""pattern"":""Console\\.WriteLine""}"),
            });

        var l2 = AddLesson(db, mod1.Id,
            "Classes and Objects",
            "Move your event data into a proper C# class with properties and a factory method.",
            """
# Classes and Objects

Right now your event data is just floating variables in Program.cs. In real C# code, related data lives together in a **class**.

## What is a class?

A class is a blueprint. It describes what data an object has (properties) and what it can do (methods).

```csharp
public class Event
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public DateTime Date { get; set; }
    public int Capacity { get; set; }
}
```

## Private setters

In production C# you will almost always see **private setters**. This means only the class itself can change its own data — not anyone from the outside. It prevents bugs where something accidentally overwrites a value.

```csharp
public string Name { get; private set; }
```

## Factory methods

Instead of `new Event { Name = "..." }` (which bypasses any validation), production code uses a static factory method:

```csharp
public static Event Create(string name, DateTime date, int capacity)
{
    if (string.IsNullOrWhiteSpace(name))
        throw new ArgumentException("Name is required.");
    if (date < DateTime.UtcNow)
        throw new ArgumentException("Event date must be in the future.");
    if (capacity < 1)
        throw new ArgumentException("Capacity must be at least 1.");

    return new Event
    {
        Id = Guid.NewGuid(),
        Name = name,
        Date = date,
        Capacity = capacity
    };
}
```

## Project structure convention

Create a new file for the class — one class per file is the C# convention:

```
Evently.Console/
  Program.cs
  Event.cs        ← new file
```

## Your task

Create `Evently.Console/Event.cs` with the `Event` class. Use private setters and a static `Create` factory method that validates the inputs. Update `Program.cs` to use `Event.Create(...)` instead of raw variables.
""",
            2);

        AddTask(db, l2.Id,
            "Create the Event class with private setters and a factory method",
            "Create Event.cs in Evently.Console. Add properties: Id (Guid), Name (string), Date (DateTime), Capacity (int) — all with private setters. Add a static Create method that validates inputs. Update Program.cs to use it.",
            "Event.cs must exist with a Guid Id property and a static Create method.",
            1,
            "feat(console): add Event class",
            @"^feat\(console\):",
            "Use `feat` when you add a new behaviour or concept.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""Evently.Console/Event.cs""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""Evently.Console/Event.cs"",""pattern"":""public Guid Id""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""Evently.Console/Event.cs"",""pattern"":""public static Event Create""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""Evently.Console/Event.cs"",""pattern"":""private set""}"),
            });

        AddTask(db, l2.Id,
            "Add an Attendee class and a Register method",
            "Create Attendee.cs with Id (Guid) and Name (string). Add a List<Attendee> property to Event and a Register(Attendee attendee) method that adds them to the list.",
            "Attendee.cs must exist and Event.cs must contain a Register method.",
            2,
            "feat(console): add Attendee and registration",
            @"^feat\(console\):",
            "Use `feat` when adding new behaviour.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""Evently.Console/Attendee.cs""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""Evently.Console/Event.cs"",""pattern"":""void Register""}"),
            });

        var l3 = AddLesson(db, mod1.Id,
            "Collections and LINQ",
            "Filter and sort a list of events using LINQ.",
            """
# Collections and LINQ

## Collections

A `List<T>` holds multiple objects of the same type. You already added `List<Attendee>` to Event — now we will work with a list of events.

```csharp
var events = new List<Event>
{
    Event.Create("dotnet conf", DateTime.UtcNow.AddDays(10), 500),
    Event.Create("VS Code day", DateTime.UtcNow.AddDays(5), 100),
    Event.Create("Azure Summit", DateTime.UtcNow.AddDays(30), 1000),
};
```

## LINQ

LINQ (Language Integrated Query) lets you filter, sort, and transform collections with readable syntax.

```csharp
// Filter — only events in the next 7 days
var soonEvents = events.Where(e => e.Date <= DateTime.UtcNow.AddDays(7));

// Sort — earliest first
var sorted = events.OrderBy(e => e.Date);

// First match
var bigEvent = events.FirstOrDefault(e => e.Capacity > 500);
```

## Exceptions

When something is invalid, C# throws an exception. You can catch it:

```csharp
try
{
    var bad = Event.Create("", DateTime.UtcNow.AddDays(1), 100);
}
catch (ArgumentException ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}
```

Your `Event.Register` should also enforce capacity — throw an `InvalidOperationException` if the event is full.

## Your task

In Program.cs:
1. Create a list of 5 events with different dates
2. Use `.Where(` to print only events happening in the next 14 days
3. Add a capacity guard to `Event.Register` — throw `InvalidOperationException` when full
""",
            3);

        AddTask(db, l3.Id,
            "Filter upcoming events with LINQ",
            "In Program.cs create a list of 5 events. Use .Where( to filter and print only events in the next 14 days. Use .OrderBy( to sort them by date.",
            "Program.cs must contain .Where( for filtering.",
            1,
            "feat(console): filter events with LINQ",
            @"^feat\(console\):",
            "Use `feat` when adding new behaviour.",
            new[] {
                Check(VerificationCheckType.FileContains, @"{""path"":""Evently.Console/Program.cs"",""pattern"":""\\.Where\\(""}"),
            });

        AddTask(db, l3.Id,
            "Enforce capacity limit with an exception",
            "In Event.Register, throw an InvalidOperationException if Attendees.Count >= Capacity. Test it in Program.cs by trying to over-register and catching the exception.",
            "Event.cs must contain throw new InvalidOperationException.",
            2,
            "feat(console): enforce capacity limit",
            @"^feat\(console\):",
            "Use `feat` when adding new behaviour.",
            new[] {
                Check(VerificationCheckType.FileContains, @"{""path"":""Evently.Console/Event.cs"",""pattern"":""throw new InvalidOperationException""}"),
            });

        // ── Module 2: ASP.NET Core Basics ─────────────────────────────────────
        var mod2 = AddModule(db, curriculum.Id, "ASP.NET Core Basics", 2);

        var l4 = AddLesson(db, mod2.Id,
            "Scaffold the API",
            "Create Evently.Api and get your first endpoint returning JSON.",
            """
# Scaffold the API

The console app was for learning C#. Now we build the real thing — an HTTP API that any client (a browser, the VS Code extension, a mobile app) can talk to.

## What is ASP.NET Core?

ASP.NET Core is Microsoft's web framework for C#. It handles HTTP requests and responses. You define **endpoints** that map a URL + HTTP method to a C# function.

## Project structure convention

We will keep the solution clean from the start. In the root of your project create a folder called `src` and put the API inside it:

```
Evently/
  src/
    Evently.Api/        ← the API project
      Program.cs
      Evently.Api.csproj
```

## Create the project

```bash
mkdir -p src
cd src
dotnet new webapi -n Evently.Api --no-openapi
cd Evently.Api
dotnet run
```

Visit `http://localhost:5000` — you will get a 404 which is fine, it means the server is running.

## Minimal API

ASP.NET Core 10 uses **Minimal API** — endpoints defined directly in Program.cs without controllers:

```csharp
app.MapGet("/events", () =>
{
    return new[]
    {
        new { Id = Guid.NewGuid(), Name = "dotnet conf", Capacity = 500 },
        new { Id = Guid.NewGuid(), Name = "VS Code day", Capacity = 100 },
    };
});
```

The `.MapGet` registers a handler for `GET /events`. The return value is automatically serialized to JSON.

## Your task

Create `src/Evently.Api` using the command above. Add a `GET /events` endpoint that returns a hardcoded list of 2 events as JSON. Run it and confirm you see JSON at `http://localhost:5000/events`.
""",
            1);

        AddTask(db, l4.Id,
            "Create Evently.Api and add GET /events",
            "Run `dotnet new webapi -n Evently.Api --no-openapi` inside a src/ folder. Add a MapGet(\"/events\") endpoint that returns a hardcoded list of 2 events. Run dotnet build to confirm it compiles.",
            "src/Evently.Api/Program.cs must exist and contain MapGet and /events.",
            1,
            "chore(api): scaffold Evently.Api",
            @"^chore\(api\):",
            "Use `chore` for scaffolding and setup.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Api/Program.cs""}"),
                Check(VerificationCheckType.CommandSucceeds, @"{""command"":""dotnet build"",""workingDirectory"":""src/Evently.Api""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Api/Program.cs"",""pattern"":""MapGet""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Api/Program.cs"",""pattern"":""/events""}"),
            });

        var l5 = AddLesson(db, mod2.Id,
            "Route Parameters and Status Codes",
            "Add GET /events/{id} with 404 handling and POST /events with 201 Created.",
            """
# Route Parameters and Status Codes

## Route parameters

A route parameter is a variable part of the URL:

```csharp
app.MapGet("/events/{id}", (Guid id) =>
{
    // id is automatically parsed from the URL
    var found = events.FirstOrDefault(e => e.Id == id);
    if (found is null)
        return Results.NotFound();
    return Results.Ok(found);
});
```

`{id}` in the route becomes a parameter in the handler. ASP.NET Core parses and validates the type automatically — if someone passes a non-GUID, they get a 400 automatically.

## HTTP status codes

Status codes tell the client what happened:

| Code | Meaning | When to use |
|------|---------|-------------|
| 200 | OK | Successful GET |
| 201 | Created | Successful POST that created a resource |
| 400 | Bad Request | Invalid input |
| 404 | Not Found | Resource does not exist |

Using the right status code is what separates a real API from a toy one.

## Accepting a request body

```csharp
app.MapPost("/events", (CreateEventRequest request) =>
{
    // request is deserialized from the JSON body automatically
    var newEvent = new { Id = Guid.NewGuid(), Name = request.Name };
    return Results.Created($"/events/{newEvent.Id}", newEvent);
});

record CreateEventRequest(string Name, DateTime Date, int Capacity);
```

## Your task

1. Add `GET /events/{id}` — return 404 if not found, 200 with the event if found
2. Add `POST /events` — accept a JSON body, return 201 Created with the new event
""",
            2);

        AddTask(db, l5.Id,
            "Add GET /events/{id} with 404 handling",
            "Add a MapGet(\"/events/{id:guid}\") endpoint. Return Results.NotFound() if the event is not found, Results.Ok(event) if found.",
            "Program.cs must contain Results.NotFound.",
            1,
            "feat(api): add GET /events/{id} with 404",
            @"^feat\(api\):",
            "Use `feat` for new endpoint behaviour.",
            new[] {
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Api/Program.cs"",""pattern"":""Results\\.NotFound""}"),
            });

        AddTask(db, l5.Id,
            "Add POST /events returning 201 Created",
            "Add a MapPost(\"/events\") endpoint that accepts a JSON body and returns Results.Created with the new event.",
            "Program.cs must contain Results.Created and MapPost.",
            2,
            "feat(api): add POST /events",
            @"^feat\(api\):",
            "Use `feat` for new endpoint behaviour.",
            new[] {
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Api/Program.cs"",""pattern"":""MapPost""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Api/Program.cs"",""pattern"":""Results\\.Created""}"),
            });

        // ── Module 3: Domain Layer ────────────────────────────────────────────
        var mod3 = AddModule(db, curriculum.Id, "Domain Layer", 3);

        var l6 = AddLesson(db, mod3.Id,
            "Clean Architecture — Domain Project",
            "Create the Domain layer — the heart of Clean Architecture.",
            """
# Clean Architecture — Domain Project

Your API currently has all its logic in Program.cs. This works for a demo but falls apart as the project grows. **Clean Architecture** solves this by separating concerns into layers:

```
Evently.Domain        ← business rules, entities, no dependencies
Evently.Application   ← use cases, coordinates domain and infrastructure
Evently.Infrastructure ← database, external services
Evently.Api           ← HTTP endpoints, thin layer
```

The key rule: **dependencies only point inward**. The Domain knows nothing about the database or HTTP. This makes it easy to test and change.

## Project structure

```
src/
  Evently.Api/
  Evently.Domain/         ← new project
    Entities/
      Event.cs
    Exceptions/
      EventFullException.cs
```

## Create the project

```bash
cd src
dotnet new classlib -n Evently.Domain
cd Evently.Domain
rm Class1.cs
mkdir Entities
mkdir Exceptions
```

## Domain entities

Domain entities enforce business rules. The `Event` entity should own its data and enforce its own invariants:

```csharp
public sealed class Event
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public DateTime Date { get; private set; }
    public int Capacity { get; private set; }

    private Event() { Name = string.Empty; }  // required by EF Core later

    public static Event Create(string name, DateTime date, int capacity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (date <= DateTime.UtcNow)
            throw new ArgumentException("Event date must be in the future.");
        if (capacity < 1)
            throw new ArgumentException("Capacity must be at least 1.");

        return new Event
        {
            Id = Guid.NewGuid(),
            Name = name,
            Date = date,
            Capacity = capacity
        };
    }
}
```

Note: `sealed` prevents inheritance. Domain entities are rarely subclassed.

## Your task

Create `src/Evently.Domain` as a class library. Inside `Entities/` create `Event.cs` with the entity above. The class must use private setters and a static `Create` factory method.
""",
            1);

        AddTask(db, l6.Id,
            "Create Evently.Domain project and Event entity",
            "Run `dotnet new classlib -n Evently.Domain` inside src/. Create src/Evently.Domain/Entities/Event.cs with private setters and a static Create factory method.",
            "src/Evently.Domain/Entities/Event.cs must exist with private setters and a Create method.",
            1,
            "chore(domain): add Evently.Domain project",
            @"^chore\(domain\):",
            "Use `chore` for project scaffolding.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Domain/Evently.Domain.csproj""}"),
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Domain/Entities/Event.cs""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Domain/Entities/Event.cs"",""pattern"":""private set""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Domain/Entities/Event.cs"",""pattern"":""public static Event Create""}"),
            });

        AddTask(db, l6.Id,
            "Add Registration entity and enforce capacity",
            "Create src/Evently.Domain/Entities/Registration.cs with AttendeeId, EventId, RegisteredAt. Add a Register(Guid attendeeId) method to Event that creates a Registration and throws EventFullException when capacity is reached.",
            "Registration.cs must exist and Event.cs must contain a Register method.",
            2,
            "feat(domain): add Registration entity and capacity enforcement",
            @"^feat\(domain\):",
            "Use `feat` for new domain behaviour.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Domain/Entities/Registration.cs""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Domain/Entities/Event.cs"",""pattern"":""void Register""}"),
            });

        var l7 = AddLesson(db, mod3.Id,
            "Domain Exceptions",
            "Replace generic exceptions with typed domain exceptions.",
            """
# Domain Exceptions

Using `throw new Exception("Event is full")` is weak. The caller has to parse the message string to know what went wrong. **Typed exceptions** let callers catch exactly what they need:

```csharp
try { ev.Register(attendeeId); }
catch (EventFullException) { return Results.Conflict("Event is full"); }
catch (EventNotFoundException) { return Results.NotFound(); }
```

## Creating a domain exception

```csharp
namespace Evently.Domain.Exceptions;

public sealed class EventFullException : Exception
{
    public EventFullException(Guid eventId)
        : base($"Event {eventId} has reached its capacity.") { }
}
```

## Project structure

```
src/Evently.Domain/
  Entities/
    Event.cs
    Registration.cs
  Exceptions/             ← new folder
    EventFullException.cs
    EventNotFoundException.cs
```

## Your task

Create `src/Evently.Domain/Exceptions/EventFullException.cs` and `EventNotFoundException.cs`. Update `Event.Register` to throw `EventFullException` instead of `InvalidOperationException`.
""",
            2);

        AddTask(db, l7.Id,
            "Create typed domain exceptions",
            "Create src/Evently.Domain/Exceptions/EventFullException.cs and EventNotFoundException.cs. Each must inherit from Exception and have a constructor that accepts the event ID.",
            "EventFullException.cs and EventNotFoundException.cs must exist.",
            1,
            "feat(domain): add typed domain exceptions",
            @"^feat\(domain\):",
            "Use `feat` for new domain behaviour.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Domain/Exceptions/EventFullException.cs""}"),
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Domain/Exceptions/EventNotFoundException.cs""}"),
            });

        // ── Module 4: EF Core + PostgreSQL ────────────────────────────────────
        var mod4 = AddModule(db, curriculum.Id, "EF Core + PostgreSQL", 4);

        var l8 = AddLesson(db, mod4.Id,
            "Infrastructure Project and DbContext",
            "Create the Infrastructure layer and connect to a real PostgreSQL database.",
            """
# Infrastructure Project and DbContext

Your domain entities live in memory. Now we persist them to a real **PostgreSQL** database using **Entity Framework Core** (EF Core) — Microsoft's ORM for .NET.

## What is an ORM?

An ORM (Object-Relational Mapper) maps C# classes to database tables. Instead of writing SQL, you work with C# objects and EF Core generates the SQL for you.

## Project structure

```
src/
  Evently.Infrastructure/     ← new project
    Persistence/
      AppDbContext.cs
      Migrations/             ← generated by EF Core
```

## Create the project

```bash
cd src
dotnet new classlib -n Evently.Infrastructure
cd Evently.Infrastructure
rm Class1.cs
mkdir -p Persistence
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package Microsoft.EntityFrameworkCore.Design
```

## Add the project reference

```bash
dotnet add Evently.Infrastructure.csproj reference ../Evently.Domain/Evently.Domain.csproj
```

## Create AppDbContext

```csharp
using Evently.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Evently.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Registration> Registrations => Set<Registration>();
}
```

## Create the migration

First start a local Postgres instance:

```bash
docker run -d --name evently-db \
  -e POSTGRES_DB=evently \
  -e POSTGRES_USER=evently \
  -e POSTGRES_PASSWORD=evently \
  -p 5432:5432 \
  postgres:16-alpine
```

Then set your connection string and run the migration:

```bash
export EVENTLY_DB="Host=localhost;Port=5432;Database=evently;Username=evently;Password=evently"

dotnet ef migrations add InitialSchema \
  --project src/Evently.Infrastructure \
  --startup-project src/Evently.Api \
  --output-dir Persistence/Migrations
```

## Your task

Create `src/Evently.Infrastructure`, add `AppDbContext` with `DbSet<Event>` and `DbSet<Registration>`, and run the migration command above.
""",
            1);

        AddTask(db, l8.Id,
            "Create Evently.Infrastructure and AppDbContext",
            "Run `dotnet new classlib -n Evently.Infrastructure` inside src/. Create src/Evently.Infrastructure/Persistence/AppDbContext.cs with DbSet<Event> and DbSet<Registration>. Add the Npgsql EF Core package.",
            "AppDbContext.cs must exist with a DbSet<Event> property.",
            1,
            "chore(infra): add Infrastructure project and AppDbContext",
            @"^chore\(infra\):",
            "Use `chore` for infrastructure scaffolding.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Infrastructure/Persistence/AppDbContext.cs""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Infrastructure/Persistence/AppDbContext.cs"",""pattern"":""DbSet<Event>""}"),
            });

        AddTask(db, l8.Id,
            "Create the initial EF Core migration",
            "With Docker running, run `dotnet ef migrations add InitialSchema` targeting Evently.Infrastructure. A Migrations folder must be created.",
            "The Migrations folder must exist inside Evently.Infrastructure.",
            2,
            "chore(infra): add initial EF Core migration",
            @"^chore\(infra\):",
            "Use `chore` for database scaffolding.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Infrastructure/Persistence/Migrations""}"),
            });

        var l9 = AddLesson(db, mod4.Id,
            "Filtering and Pagination",
            "Add query parameters to GET /events for filtering and pagination.",
            """
# Filtering and Pagination

A real API never returns every record unfiltered. It supports **filtering** (narrow the results) and **pagination** (return a page at a time).

## Query parameters

```
GET /events?page=1&pageSize=10&search=dotnet
```

In Minimal API:

```csharp
app.MapGet("/events", async (
    AppDbContext db,
    int page = 1,
    int pageSize = 10,
    string? search = null) =>
{
    var query = db.Events.AsQueryable();

    if (!string.IsNullOrEmpty(search))
        query = query.Where(e => e.Name.Contains(search));

    var total = await query.CountAsync();

    var items = await query
        .OrderBy(e => e.Date)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return Results.Ok(new { total, page, pageSize, items });
});
```

## Why pagination matters

If you have 10,000 events and return all of them in one request, you will:
- Slow down the database
- Slow down the network
- Crash the client

Pagination is not optional in production.

## Your task

Update `GET /events` to accept `page`, `pageSize`, and optional `search` query parameters. Return a paged result object with `total`, `page`, `pageSize`, and `items`.
""",
            2);

        AddTask(db, l9.Id,
            "Add pagination to GET /events",
            "Update GET /events to accept page (default 1), pageSize (default 10), and optional search query parameters. Return a JSON object with total, page, pageSize, and items.",
            "Program.cs must reference pageSize.",
            1,
            "feat(api): paginate GET /events",
            @"^feat\(api\):",
            "Use `feat` for new API behaviour.",
            new[] {
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Api/Program.cs"",""pattern"":""pageSize""}"),
            });

        // ── Module 5: Application Layer + CQRS ───────────────────────────────
        var mod5 = AddModule(db, curriculum.Id, "Application Layer and CQRS", 5);

        var l10 = AddLesson(db, mod5.Id,
            "MediatR and Commands",
            "Add the Application layer and move business logic out of endpoints into MediatR command handlers.",
            """
# MediatR and Commands

Your endpoints currently do too much — they validate input, run business logic, and talk to the database. This is hard to test and hard to maintain.

**CQRS** (Command Query Responsibility Segregation) separates:
- **Commands** — change state (`CreateEvent`, `RegisterForEvent`)
- **Queries** — read state (`GetEvents`, `GetEventById`)

**MediatR** is the library that routes commands and queries to their handlers.

## Project structure

```
src/
  Evently.Application/         ← new project
    Events/
      CreateEventCommand.cs
      CreateEventCommandHandler.cs
      CreateEventCommandValidator.cs
    Common/
      Behaviors/
        ValidationBehavior.cs
```

## Create the project

```bash
cd src
dotnet new classlib -n Evently.Application
cd Evently.Application
rm Class1.cs
dotnet add package MediatR
dotnet add package FluentValidation
dotnet add package FluentValidation.DependencyInjectionExtensions
dotnet add reference ../Evently.Domain/Evently.Domain.csproj
```

## A command and its handler

```csharp
// CreateEventCommand.cs
public record CreateEventCommand(string Name, DateTime Date, int Capacity) : IRequest<Guid>;

// CreateEventCommandHandler.cs
public sealed class CreateEventCommandHandler(AppDbContext db)
    : IRequestHandler<CreateEventCommand, Guid>
{
    public async Task<Guid> Handle(CreateEventCommand request, CancellationToken ct)
    {
        var ev = Event.Create(request.Name, request.Date, request.Capacity);
        db.Events.Add(ev);
        await db.SaveChangesAsync(ct);
        return ev.Id;
    }
}
```

## Your task

Create `src/Evently.Application`. Add `CreateEventCommand` and its handler. The handler must call `Event.Create` and persist to the database.
""",
            1);

        AddTask(db, l10.Id,
            "Create Evently.Application and CreateEventCommand",
            "Run `dotnet new classlib -n Evently.Application`. Add MediatR and FluentValidation packages. Create src/Evently.Application/Events/CreateEventCommand.cs implementing IRequest<Guid> and its handler.",
            "CreateEventCommand.cs must exist and implement IRequest.",
            1,
            "feat(app): add CreateEventCommand",
            @"^feat\(app\):",
            "Use `feat` for new application behaviour.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Application/Events/CreateEventCommand.cs""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Application/Events/CreateEventCommand.cs"",""pattern"":""IRequest""}"),
            });

        AddTask(db, l10.Id,
            "Add FluentValidation pipeline behavior",
            "Create src/Evently.Application/Common/Behaviors/ValidationBehavior.cs implementing IPipelineBehavior<TRequest,TResponse>. Add a validator for CreateEventCommand that requires Name and validates Date is in the future.",
            "ValidationBehavior.cs must exist.",
            2,
            "feat(app): add validation pipeline",
            @"^feat\(app\):",
            "Use `feat` for new application behaviour.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Application/Common/Behaviors/ValidationBehavior.cs""}"),
            });

        var l11 = AddLesson(db, mod5.Id,
            "Queries and Registration",
            "Add queries for fetching events and implement the full registration flow.",
            """
# Queries and Registration

Commands change state. Queries read it. The pattern is identical — a record implementing `IRequest<TResult>` and a handler.

## A query

```csharp
// GetEventsQuery.cs
public record GetEventsQuery(int Page, int PageSize, string? Search)
    : IRequest<PagedResult<EventDto>>;

public record EventDto(Guid Id, string Name, DateTime Date, int Capacity, int Registrations);
public record PagedResult<T>(int Total, int Page, int PageSize, IReadOnlyList<T> Items);
```

## Project structure

```
src/Evently.Application/
  Events/
    CreateEventCommand.cs
    CreateEventCommandHandler.cs
    GetEventsQuery.cs               ← new
    GetEventsQueryHandler.cs        ← new
    GetEventByIdQuery.cs            ← new
    GetEventByIdQueryHandler.cs     ← new
  Registrations/
    RegisterForEventCommand.cs      ← new
    RegisterForEventCommandHandler.cs ← new
```

## Registration command

The registration handler must:
1. Load the event from the database
2. Call `event.Register(attendeeId)` — the domain enforces capacity
3. Persist the registration

```csharp
public sealed class RegisterForEventCommandHandler(AppDbContext db)
    : IRequestHandler<RegisterForEventCommand, Guid>
{
    public async Task<Guid> Handle(RegisterForEventCommand request, CancellationToken ct)
    {
        var ev = await db.Events
            .Include(e => e.Registrations)
            .FirstOrDefaultAsync(e => e.Id == request.EventId, ct)
            ?? throw new EventNotFoundException(request.EventId);

        ev.Register(request.AttendeeId);
        await db.SaveChangesAsync(ct);

        return ev.Registrations.Last().Id;
    }
}
```

## Your task

Create `GetEventsQuery`, `GetEventByIdQuery`, and `RegisterForEventCommand` with their handlers. Wire them to the API endpoints replacing the in-memory data.
""",
            2);

        AddTask(db, l11.Id,
            "Add GetEventsQuery and GetEventByIdQuery",
            "Create src/Evently.Application/Events/GetEventsQuery.cs and GetEventByIdQuery.cs with their handlers. Wire GET /events and GET /events/{id} to use them via ISender.",
            "GetEventsQuery.cs must exist.",
            1,
            "feat(app): add event queries",
            @"^feat\(app\):",
            "Use `feat` for new application behaviour.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Application/Events/GetEventsQuery.cs""}"),
            });

        AddTask(db, l11.Id,
            "Add RegisterForEventCommand",
            "Create src/Evently.Application/Registrations/RegisterForEventCommand.cs and its handler. The handler must load the event, call ev.Register(), and persist to the database.",
            "RegisterForEventCommand.cs must exist.",
            2,
            "feat(app): add RegisterForEventCommand",
            @"^feat\(app\):",
            "Use `feat` for new application behaviour.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Application/Registrations/RegisterForEventCommand.cs""}"),
            });

        // ── Module 6: Auth ────────────────────────────────────────────────────
        var mod6 = AddModule(db, curriculum.Id, "Authentication with JWT", 6);

        var l12 = AddLesson(db, mod6.Id,
            "Users and Password Hashing",
            "Add a User entity and implement secure password hashing with BCrypt.",
            """
# Users and Password Hashing

## Never store plain text passwords

If your database leaks and passwords are plain text, every user is compromised. Always hash passwords before storing them.

**BCrypt** is the standard for password hashing. It is slow by design — making brute-force attacks impractical.

```bash
cd src/Evently.Application
dotnet add package BCrypt.Net-Next
```

## User entity

```csharp
// src/Evently.Domain/Entities/User.cs
public sealed class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public string DisplayName { get; private set; }

    private User() { Email = string.Empty; PasswordHash = string.Empty; DisplayName = string.Empty; }

    public static User Create(string email, string plainPassword, string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(plainPassword);

        return new User
        {
            Id = Guid.NewGuid(),
            Email = email.ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(plainPassword),
            DisplayName = displayName
        };
    }

    public bool VerifyPassword(string plainPassword)
        => BCrypt.Net.BCrypt.Verify(plainPassword, PasswordHash);
}
```

## Project structure

```
src/Evently.Domain/
  Entities/
    Event.cs
    Registration.cs
    User.cs           ← new
src/Evently.Application/
  Auth/
    RegisterUserCommand.cs    ← new
    LoginCommand.cs           ← new
```

## Your task

Create `User.cs` in Evently.Domain. Create `RegisterUserCommand` and `LoginCommand` in Evently.Application/Auth. The login command must verify the password and return a JWT.
""",
            1);

        AddTask(db, l12.Id,
            "Create User entity and RegisterUserCommand",
            "Create src/Evently.Domain/Entities/User.cs with Email, PasswordHash, DisplayName (private setters), a static Create method that hashes the password with BCrypt, and a VerifyPassword method.",
            "User.cs must exist with a PasswordHash property.",
            1,
            "feat(domain): add User entity",
            @"^feat\(domain\):",
            "Use `feat` for new domain behaviour.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Domain/Entities/User.cs""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Domain/Entities/User.cs"",""pattern"":""PasswordHash""}"),
            });

        AddTask(db, l12.Id,
            "Implement LoginCommand and JWT issuance",
            "Create src/Evently.Application/Auth/LoginCommand.cs. The handler must load the user by email, call user.VerifyPassword(), and issue a JWT using JwtSecurityTokenHandler on success.",
            "LoginCommand.cs must exist and reference JwtSecurityTokenHandler.",
            2,
            "feat(app): add login and JWT issuance",
            @"^feat\(app\):",
            "Use `feat` for new application behaviour.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""src/Evently.Application/Auth/LoginCommand.cs""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Application/Auth/LoginCommand.cs"",""pattern"":""JwtSecurityTokenHandler""}"),
            });

        var l13 = AddLesson(db, mod6.Id,
            "Protecting Endpoints",
            "Add JWT middleware and protect endpoints that require authentication.",
            """
# Protecting Endpoints

## JWT Bearer middleware

Add the packages:

```bash
cd src/Evently.Api
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
```

Wire it up in Program.cs:

```csharp
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!)),
            ValidateIssuer = false,
            ValidateAudience = false,
        };
    });

builder.Services.AddAuthorization();
```

**Order matters** in the middleware pipeline:

```csharp
app.UseAuthentication();   // must come before
app.UseAuthorization();    // must come after
```

## Protecting an endpoint

```csharp
app.MapPost("/events", async (...) => { ... })
   .RequireAuthorization();   // ← adds the protection
```

Unauthenticated requests now get a **401 Unauthorized**.

## Reading the current user

```csharp
app.MapPost("/events", async (ClaimsPrincipal user, ...) =>
{
    var userId = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
    // userId is the authenticated user
});
```

## Your task

1. Add `AddAuthentication().AddJwtBearer(...)` to Program.cs
2. Add `UseAuthentication()` and `UseAuthorization()` in the correct order
3. Add `.RequireAuthorization()` to `POST /events` and `POST /registrations`
""",
            2);

        AddTask(db, l13.Id,
            "Add JWT bearer auth middleware",
            "Add AddAuthentication().AddJwtBearer(...) to Program.cs. Add UseAuthentication() before UseAuthorization() in the middleware pipeline.",
            "Program.cs must contain AddJwtBearer and UseAuthentication.",
            1,
            "feat(api): add JWT bearer middleware",
            @"^feat\(api\):",
            "Use `feat` for new infrastructure behaviour.",
            new[] {
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Api/Program.cs"",""pattern"":""AddJwtBearer""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Api/Program.cs"",""pattern"":""UseAuthentication""}"),
            });

        AddTask(db, l13.Id,
            "Protect POST /events and POST /registrations",
            "Add .RequireAuthorization() to the POST /events and POST /registrations endpoints.",
            "Program.cs must contain RequireAuthorization.",
            2,
            "feat(api): protect event and registration endpoints",
            @"^feat\(api\):",
            "Use `feat` for new security behaviour.",
            new[] {
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Api/Program.cs"",""pattern"":""RequireAuthorization""}"),
            });

        // ── Module 7: Docker ──────────────────────────────────────────────────
        var mod7 = AddModule(db, curriculum.Id, "Docker", 7);

        var l14 = AddLesson(db, mod7.Id,
            "Containerise the API",
            "Package your API into a Docker image.",
            """
# Containerise the API

Right now your API only runs on your machine because it depends on your local .NET installation. **Docker** packages your app and all its dependencies into a portable image that runs the same everywhere.

## What is Docker?

Docker runs your app inside an isolated container. The container has its own OS, runtime, and dependencies — completely separate from your machine.

## Project structure

Create the Dockerfile at the solution root (not inside a project folder):

```
Evently/
  src/
    Evently.Api/
    Evently.Domain/
    ...
  Dockerfile          ← here
  docker-compose.yml  ← here
```

## Multi-stage Dockerfile

A multi-stage build uses one image to compile and a smaller image to run. This keeps the final image small:

```dockerfile
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Evently.Api/Evently.Api.csproj src/Evently.Api/
COPY src/Evently.Domain/Evently.Domain.csproj src/Evently.Domain/
# ... copy other .csproj files
RUN dotnet restore src/Evently.Api/Evently.Api.csproj
COPY src/ src/
RUN dotnet publish src/Evently.Api/Evently.Api.csproj -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Evently.Api.dll"]
```

## Build and run

```bash
docker build -t evently-api .
docker run -p 8080:8080 evently-api
```

Visit `http://localhost:8080/health` to verify it works.

## Your task

Create a `Dockerfile` at the root of your project. Build it with `docker build -t evently-api .` and confirm it succeeds.
""",
            1);

        AddTask(db, l14.Id,
            "Write a Dockerfile for Evently.Api",
            "Create a Dockerfile at the project root with a multi-stage build: SDK image for build, aspnet runtime image to run. It must contain FROM mcr.microsoft.com/dotnet/aspnet.",
            "Dockerfile must exist and contain the aspnet base image.",
            1,
            "chore(docker): add Dockerfile",
            @"^chore\(docker\):",
            "Use `chore` for infrastructure setup.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""Dockerfile""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""Dockerfile"",""pattern"":""mcr\\.microsoft\\.com/dotnet/aspnet""}"),
            });

        var l15 = AddLesson(db, mod7.Id,
            "docker-compose for Local Dev",
            "Run the full stack with one command using docker-compose.",
            """
# docker-compose for Local Dev

Running `docker run` with long flags is tedious. **docker-compose** defines your whole stack in a single file and starts everything with one command.

## docker-compose.yml

```yaml
services:
  db:
    image: postgres:16-alpine
    environment:
      POSTGRES_DB: evently
      POSTGRES_USER: evently
      POSTGRES_PASSWORD: evently
    ports:
      - "5432:5432"
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U evently"]
      interval: 5s
      retries: 10

  api:
    build: .
    depends_on:
      db:
        condition: service_healthy
    environment:
      ConnectionStrings__Default: "Host=db;Port=5432;Database=evently;Username=evently;Password=evently"
      Jwt__Secret: "dev-secret-change-in-production"
    ports:
      - "8080:8080"
```

## Key points

- `depends_on` with `service_healthy` means the API won't start until Postgres is ready
- `db` in the connection string resolves to the `db` service — Docker's internal DNS
- Never commit real secrets — use environment variables or a `.env` file

## Run it

```bash
docker compose up --build
```

Both services start. Visit `http://localhost:8080/health`.

## Your task

Create `docker-compose.yml` at the project root. It must define an `api` and `db` service. The api must `depends_on` the db with a health check condition.
""",
            2);

        AddTask(db, l15.Id,
            "Write docker-compose.yml with API and PostgreSQL",
            "Create docker-compose.yml at the project root with two services: api and db (postgres:16-alpine). The api must use depends_on with a health check condition on db.",
            "docker-compose.yml must exist and contain depends_on.",
            1,
            "chore(docker): add docker-compose for local dev",
            @"^chore\(docker\):",
            "Use `chore` for infrastructure setup.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""docker-compose.yml""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""docker-compose.yml"",""pattern"":""depends_on""}"),
            });

        // ── Module 8: React Frontend ──────────────────────────────────────────
        var mod8 = AddModule(db, curriculum.Id, "React Frontend", 8);

        var l16 = AddLesson(db, mod8.Id,
            "Minimal React — Read This First",
            "Important context before you write any React code.",
            """
# A Note Before You Start React

> **This module teaches the minimum React needed to connect a frontend to your API.**
>
> React and TypeScript are **not** the focus of this course — .NET is. The goal is employability: most .NET backend roles expect you to understand how a React frontend consumes an API. You will not become a React developer from this module, but you will understand how the two sides talk to each other.

---

## What you are building

A minimal frontend for Evently:
- A list of upcoming events fetched from your API
- An event detail page
- A login form that gets a JWT and stores it
- A registration button that uses the JWT

## Project structure

```
evently/
  src/
    Evently.Api/
    ...
  evently-web/            ← new, sits alongside src/
    src/
      App.tsx
      main.tsx
    index.html
    vite.config.ts
    package.json
```

## Scaffold the project

```bash
npm create vite@latest evently-web -- --template react-ts
cd evently-web
npm install
npm run dev
```

Visit `http://localhost:5173` — you will see the Vite + React starter page.

## Configure CORS on the API

Your browser will block requests from `localhost:5173` to `localhost:8080` unless the API explicitly allows it. Add CORS in Program.cs:

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy =>
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// In the middleware pipeline:
app.UseCors("frontend");
```

## Your task

1. Scaffold `evently-web` with the command above
2. Add `AddCors` to Program.cs allowing `http://localhost:5173`
3. Confirm `npm run dev` starts without errors
""",
            1);

        AddTask(db, l16.Id,
            "Scaffold React app and configure CORS",
            "Run `npm create vite@latest evently-web -- --template react-ts`. Add AddCors to src/Evently.Api/Program.cs allowing http://localhost:5173. Run npm install in evently-web.",
            "evently-web/src/App.tsx must exist and Program.cs must contain AddCors.",
            1,
            "chore(web): scaffold React frontend and configure CORS",
            @"^chore\(web\):",
            "Use `chore` for project scaffolding.",
            new[] {
                Check(VerificationCheckType.FileExists, @"{""path"":""evently-web/src/App.tsx""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""src/Evently.Api/Program.cs"",""pattern"":""AddCors""}"),
            });

        AddTask(db, l16.Id,
            "Fetch and display events from your API",
            "In App.tsx use useEffect and fetch to call GET /api/events. Store the result in useState. Display the event names in a list.",
            "App.tsx must contain useEffect and fetch.",
            2,
            "feat(web): fetch and display events",
            @"^feat\(web\):",
            "Use `feat` for new UI behaviour.",
            new[] {
                Check(VerificationCheckType.FileContains, @"{""path"":""evently-web/src/App.tsx"",""pattern"":""useEffect""}"),
                Check(VerificationCheckType.FileContains, @"{""path"":""evently-web/src/App.tsx"",""pattern"":""fetch""}"),
            });

        var l17 = AddLesson(db, mod8.Id,
            "Event Detail and Auth",
            "Add a detail page, login form, and authenticated registration.",
            """
# Event Detail and Auth

## React Router

Install routing:

```bash
npm install react-router-dom
```

```tsx
// main.tsx
import { BrowserRouter } from 'react-router-dom'

<BrowserRouter>
  <App />
</BrowserRouter>

// App.tsx
import { Routes, Route } from 'react-router-dom'

<Routes>
  <Route path="/" element={<EventList />} />
  <Route path="/events/:id" element={<EventDetail />} />
</Routes>
```

## Login form

```tsx
async function login(email: string, password: string) {
  const res = await fetch('/api/auth/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password }),
  })
  const { token } = await res.json()
  localStorage.setItem('jwt', token)
}
```

## Attaching the token to requests

```tsx
async function register(eventId: string) {
  const token = localStorage.getItem('jwt')
  await fetch(`/api/events/${eventId}/register`, {
    method: 'POST',
    headers: {
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
  })
}
```

## Your task

1. Install `react-router-dom` and add routes for `/` and `/events/:id`
2. Create a login form that stores the JWT in localStorage
3. Add a Register button on the event detail page that sends the token
""",
            2);

        AddTask(db, l17.Id,
            "Add React Router and event detail page",
            "Install react-router-dom. Add BrowserRouter to main.tsx and Routes to App.tsx with paths / and /events/:id. Create an EventDetail component that fetches the event by ID.",
            "App.tsx must contain Router or BrowserRouter.",
            1,
            "feat(web): add event detail page with React Router",
            @"^feat\(web\):",
            "Use `feat` for new UI behaviour.",
            new[] {
                Check(VerificationCheckType.FileContains, @"{""path"":""evently-web/src/App.tsx"",""pattern"":""Router""}"),
            });

        AddTask(db, l17.Id,
            "Add login form and authenticated registration",
            "Create a login form that calls POST /api/auth/login and stores the JWT in localStorage. Add a Register button on the event detail page that attaches the token as a Bearer header.",
            "App.tsx must reference localStorage.",
            2,
            "feat(web): add login and authenticated registration",
            @"^feat\(web\):",
            "Use `feat` for new UI behaviour.",
            new[] {
                Check(VerificationCheckType.FileContains, @"{""path"":""evently-web/src/App.tsx"",""pattern"":""localStorage""}"),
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
        AppDbContext db, Guid moduleId, string title, string summary, string concept, int order)
    {
        _conceptCache[title] = concept;
        var d = Day.Create(moduleId, title, summary, concept, order);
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
        var step = Step.Create(
            lessonId,
            title,
            $"{instructions}\n\n💡 {verificationHint}",
            order,
            requiresVerification: checks.Length > 0,
            suggestedCommitMessage: suggestedCommitMessage,
            commitMessagePattern: commitMessagePattern,
            commitMessageExplanation: commitMessageExplanation);

        db.Steps.Add(step);

        for (int i = 0; i < checks.Length; i++)
        {
            var check = VerificationCheck.Create(step.Id, checks[i].type, checks[i].configJson, i + 1);
            db.VerificationChecks.Add(check);
        }
    }

    private static (VerificationCheckType, string) Check(
        VerificationCheckType type, string configJson) => (type, configJson);

    private static async Task UpdateConceptsAsync(AppDbContext db)
    {
        // _conceptCache is empty when this is called before SeedAsync has run AddLesson.
        // Build it by calling the concept-only path.
        if (_conceptCache.Count == 0)
            PopulateConceptCache();

        var days = await db.Days
            .Where(d => d.Concept == string.Empty)
            .ToListAsync();

        foreach (var day in days)
        {
            if (_conceptCache.TryGetValue(day.Title, out var concept))
                typeof(Domain.Entities.Day).GetProperty("Concept")!.SetValue(day, concept);
        }

        await db.SaveChangesAsync();
    }

    // Runs the AddLesson calls without touching the DB to populate _conceptCache.
    private static void PopulateConceptCache()
    {
        void Track(string title, string concept) => _conceptCache[title] = concept;

        Track("Your First C# Program", """
# Your First C# Program

Before building the API, you need to get comfortable with C#. In this module you will build a small console app that models an event booking system — the same domain as the full platform you will build later.

## Create the project

```bash
dotnet new console -n Evently.Console
cd Evently.Console
dotnet run
```

## Your task

Open `Program.cs`. Declare variables for event name, date, and capacity. Print them with `Console.WriteLine`. Run `dotnet run` to confirm the output.
""");
        Track("Classes and Objects", """
# Classes and Objects

A class bundles related data and behaviour together. Use **private setters** so only the class can change its own data, and a **static factory method** instead of a public constructor to enforce validation.

```csharp
public sealed class Event
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }

    private Event() { Name = string.Empty; }

    public static Event Create(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new Event { Id = Guid.NewGuid(), Name = name };
    }
}
```

## Your task

Create `Evently.Console/Event.cs` with private setters and a static `Create` factory method. Add an `Attendee.cs` class and a `Register(Attendee attendee)` method on `Event`.
""");
        Track("Collections and LINQ", """
# Collections and LINQ

A `List<T>` holds multiple objects. LINQ lets you filter and sort them with readable syntax:

```csharp
var upcoming = events.Where(e => e.Date <= DateTime.UtcNow.AddDays(14))
                     .OrderBy(e => e.Date);
```

Throw an `InvalidOperationException` from `Event.Register` when the event is full.

## Your task

Create a list of 5 events in Program.cs. Use `.Where(` to print only events in the next 14 days. Add a capacity guard to `Event.Register`.
""");
        Track("Scaffold the API", """
# Scaffold the API

ASP.NET Core Minimal API maps URLs to C# functions:

```bash
mkdir -p src
cd src
dotnet new webapi -n Evently.Api --no-openapi
```

```csharp
app.MapGet("/events", () => new[] {
    new { Id = Guid.NewGuid(), Name = "dotnet conf" }
});
```

## Project structure

```
src/
  Evently.Api/
    Program.cs
    Evently.Api.csproj
```

## Your task

Create `src/Evently.Api`. Add a `GET /events` endpoint returning a hardcoded list of 2 events.
""");
        Track("Route Parameters and Status Codes", """
# Route Parameters and Status Codes

```csharp
app.MapGet("/events/{id:guid}", (Guid id) =>
    events.Find(e => e.Id == id) is var ev && ev != null
        ? Results.Ok(ev)
        : Results.NotFound());

app.MapPost("/events", (CreateEventRequest req) =>
    Results.Created($"/events/{id}", newEvent));
```

| Code | Use |
|------|-----|
| 200 | Successful GET |
| 201 | Resource created |
| 404 | Not found |

## Your task

Add `GET /events/{id}` with 404 handling and `POST /events` returning 201 Created.
""");
        Track("Clean Architecture — Domain Project", """
# Clean Architecture — Domain Project

Dependencies only point inward:

```
Evently.Api → Evently.Application → Evently.Domain
Evently.Infrastructure → Evently.Domain
```

```bash
cd src
dotnet new classlib -n Evently.Domain
mkdir -p Evently.Domain/Entities Evently.Domain/Exceptions
```

Domain entities use private setters and static factory methods. The `sealed` keyword prevents subclassing.

## Your task

Create `src/Evently.Domain`. Add `Entities/Event.cs` with private setters, a `Create` factory, and a `Register(Guid attendeeId)` method. Add `Entities/Registration.cs`.
""");
        Track("Domain Exceptions", """
# Domain Exceptions

Replace generic exceptions with typed ones so callers can catch exactly what went wrong:

```csharp
public sealed class EventFullException : Exception
{
    public EventFullException(Guid eventId)
        : base($"Event {eventId} has reached its capacity.") { }
}
```

```
src/Evently.Domain/
  Exceptions/
    EventFullException.cs
    EventNotFoundException.cs
```

## Your task

Create both exception files. Update `Event.Register` to throw `EventFullException` instead of `InvalidOperationException`.
""");
        Track("Infrastructure Project and DbContext", """
# Infrastructure Project and DbContext

```bash
cd src
dotnet new classlib -n Evently.Infrastructure
dotnet add Evently.Infrastructure package Npgsql.EntityFrameworkCore.PostgreSQL
```

Start a local Postgres:

```bash
docker run -d --name evently-db \
  -e POSTGRES_DB=evently -e POSTGRES_USER=evently -e POSTGRES_PASSWORD=evently \
  -p 5432:5432 postgres:16-alpine
```

Create the migration:

```bash
export EVENTLY_DB="Host=localhost;Port=5432;Database=evently;Username=evently;Password=evently"
dotnet ef migrations add InitialSchema \
  --project src/Evently.Infrastructure \
  --startup-project src/Evently.Api \
  --output-dir Persistence/Migrations
```

## Your task

Create `src/Evently.Infrastructure/Persistence/AppDbContext.cs` with `DbSet<Event>`. Run the migration command above.
""");
        Track("Filtering and Pagination", """
# Filtering and Pagination

Never return all records unfiltered. Pagination is not optional in production.

```csharp
app.MapGet("/events", async (AppDbContext db, int page = 1, int pageSize = 10, string? search = null) =>
{
    var query = db.Events.AsQueryable();
    if (search != null) query = query.Where(e => e.Name.Contains(search));
    var total = await query.CountAsync();
    var items = await query.OrderBy(e => e.Date).Skip((page-1)*pageSize).Take(pageSize).ToListAsync();
    return Results.Ok(new { total, page, pageSize, items });
});
```

## Your task

Update `GET /events` to accept `page`, `pageSize`, and `search` parameters. Return `total`, `page`, `pageSize`, and `items`.
""");
        Track("MediatR and Commands", """
# MediatR and Commands

CQRS separates **Commands** (change state) from **Queries** (read state). MediatR routes them to handlers.

```bash
dotnet new classlib -n Evently.Application
dotnet add Evently.Application package MediatR
dotnet add Evently.Application package FluentValidation
```

```csharp
public record CreateEventCommand(string Name, DateTime Date, int Capacity) : IRequest<Guid>;

public sealed class CreateEventCommandHandler(AppDbContext db) : IRequestHandler<CreateEventCommand, Guid>
{
    public async Task<Guid> Handle(CreateEventCommand req, CancellationToken ct)
    {
        var ev = Event.Create(req.Name, req.Date, req.Capacity);
        db.Events.Add(ev); await db.SaveChangesAsync(ct);
        return ev.Id;
    }
}
```

## Your task

Create `src/Evently.Application`. Add `Events/CreateEventCommand.cs` implementing `IRequest<Guid>` and its handler. Add a `ValidationBehavior` pipeline.
""");
        Track("Queries and Registration", """
# Queries and Registration

Queries read state without changing it:

```csharp
public record GetEventsQuery(int Page, int PageSize, string? Search) : IRequest<PagedResult<EventDto>>;
```

The `RegisterForEventCommand` handler must:
1. Load the event with `.Include(e => e.Registrations)`
2. Call `ev.Register(attendeeId)` — the domain enforces capacity
3. Persist and return the registration ID

## Project structure

```
src/Evently.Application/
  Events/
    GetEventsQuery.cs
    GetEventByIdQuery.cs
  Registrations/
    RegisterForEventCommand.cs
```

## Your task

Add both queries and their handlers. Add `RegisterForEventCommand`. Wire them to the API endpoints.
""");
        Track("Users and Password Hashing", """
# Users and Password Hashing

Never store plain text passwords. BCrypt is slow by design — making brute-force attacks impractical.

```bash
dotnet add package BCrypt.Net-Next
```

```csharp
PasswordHash = BCrypt.Net.BCrypt.HashPassword(plainPassword);
BCrypt.Net.BCrypt.Verify(plainPassword, PasswordHash); // returns bool
```

## Project structure

```
src/Evently.Domain/Entities/User.cs
src/Evently.Application/Auth/RegisterUserCommand.cs
src/Evently.Application/Auth/LoginCommand.cs
```

## Your task

Create `User.cs` with `Email`, `PasswordHash`, `DisplayName`. Add `RegisterUserCommand` and `LoginCommand` — the login handler must issue a JWT using `JwtSecurityTokenHandler`.
""");
        Track("Protecting Endpoints", """
# Protecting Endpoints

```bash
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
```

**Order matters** in the middleware pipeline:

```csharp
app.UseAuthentication();   // must come before
app.UseAuthorization();    // must come after
```

Protect an endpoint:

```csharp
app.MapPost("/events", ...).RequireAuthorization();
```

Read the current user:

```csharp
var userId = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
```

## Your task

Add `AddAuthentication().AddJwtBearer(...)`. Add `UseAuthentication()` and `UseAuthorization()`. Add `.RequireAuthorization()` to `POST /events` and `POST /registrations`.
""");
        Track("Containerise the API", """
# Containerise the API

A multi-stage Dockerfile compiles with the SDK image and runs with the smaller runtime image:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Evently.Api/Evently.Api.csproj src/Evently.Api/
RUN dotnet restore src/Evently.Api/Evently.Api.csproj
COPY src/ src/
RUN dotnet publish src/Evently.Api/Evently.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Evently.Api.dll"]
```

```bash
docker build -t evently-api .
docker run -p 8080:8080 evently-api
```

## Your task

Create a `Dockerfile` at the project root with the multi-stage build above.
""");
        Track("docker-compose for Local Dev", """
# docker-compose for Local Dev

```yaml
services:
  db:
    image: postgres:16-alpine
    environment:
      POSTGRES_DB: evently
      POSTGRES_USER: evently
      POSTGRES_PASSWORD: evently
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U evently"]
      interval: 5s
      retries: 10

  api:
    build: .
    depends_on:
      db:
        condition: service_healthy
    ports:
      - "8080:8080"
```

```bash
docker compose up --build
```

The `depends_on` with `service_healthy` ensures Postgres is ready before the API starts.

## Your task

Create `docker-compose.yml` with `api` and `db` services. The `api` must `depends_on` the `db` with a health check condition.
""");
        Track("Minimal React — Read This First", """
# A Note Before You Start React

> **This module teaches the minimum React needed to connect a frontend to your API.**
> React is not the focus of this course — .NET is. The goal is employability: most .NET backend roles expect you to understand how a React frontend consumes an API.

## Scaffold

```bash
npm create vite@latest evently-web -- --template react-ts
cd evently-web
npm install
npm run dev
```

## Configure CORS on the API

```csharp
builder.Services.AddCors(options =>
    options.AddPolicy("frontend",
        p => p.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));

app.UseCors("frontend");
```

## Your task

Scaffold `evently-web`. Add `AddCors` to Program.cs. In `App.tsx` use `useEffect` and `fetch` to call `GET /events` and display the event names.
""");
        Track("Event Detail and Auth", """
# Event Detail and Auth

```bash
npm install react-router-dom
```

```tsx
// Login
const res = await fetch('/api/auth/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password }),
});
const { token } = await res.json();
localStorage.setItem('jwt', token);

// Authenticated request
const token = localStorage.getItem('jwt');
await fetch(`/api/events/${id}/register`, {
    method: 'POST',
    headers: { 'Authorization': `Bearer ${token}` },
});
```

## Your task

Add React Router with routes for `/` and `/events/:id`. Create a login form that stores the JWT in `localStorage`. Add a Register button that attaches the token as a Bearer header.
""");
    }

    private static void SetId<T>(T entity, Guid id)
    {
        var prop = typeof(T).GetProperty("Id") ??
            throw new InvalidOperationException($"No Id property on {typeof(T).Name}");
        prop.SetValue(entity, id);
    }
}
