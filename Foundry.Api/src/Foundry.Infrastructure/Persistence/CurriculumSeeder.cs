using Foundry.Domain.Entities;
using Foundry.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Foundry.Infrastructure.Persistence;

public static class CurriculumSeeder
{
    public static readonly Guid EventlyCurriculumId =
        new("a1b2c3d4-e5f6-7890-abcd-ef1234567890");

    public static async Task SeedAsync(AppDbContext db, ILogger logger)
    {
        if (await db.Curricula.AnyAsync(c => c.Id == EventlyCurriculumId))
            return;

        logger.LogInformation("Seeding Evently curriculum...");

        var curriculum = Curriculum.Create(
            "Evently — Build a Real Event Booking Platform",
            "Learn full-stack .NET by building a real event booking platform from scratch. " +
            "Start from zero — terminal, Git, C# — and finish with a deployed API and a React frontend.",
            "2.0.0");

        SetId(curriculum, EventlyCurriculumId);
        curriculum.Publish();
        db.Curricula.Add(curriculum);

        // ── Module 0: Before You Write Code ──────────────────────────────────
        var mod0 = AddModule(db, curriculum.Id, "Before You Write Code", 1, isFree: true);

        var m0l1 = AddLesson(db, mod0.Id,
            "Set Up Your Project & Tools",
            "Create your Evently folder, open it in VS Code, and verify your tools.",
            """
# Before You Write Code

Welcome to **.NET Foundry**! You're about to build **Evently** — a real full-stack event booking platform using .NET 10, PostgreSQL, Docker, and React.

First, let's create a dedicated folder for your project, open it in VS Code, and make sure Git and .NET 10 are installed. This takes about 5–10 minutes and you only do it once.
""",
            1);

        AddStep(db, m0l1.Id,
            "Create your Evently folder",
            """
## Create and open your project folder

Before running any commands, give your project its own home:

1. Create a new empty folder called **`Evently`** anywhere you keep code (for example, `Desktop/Evently` or `Projects/Evently`).
2. In VS Code, click **File → Open Folder...** (Mac: **File → Open...**) and select your new **`Evently`** folder.
3. Reopen the **.NET Foundry** panel in the Activity Bar.

> **Prefer the terminal?** You can also run:
> ```bash
> mkdir Evently
> cd Evently
> code .
> ```

Every file you create and every check Foundry runs will live inside this **`Evently`** folder.

> **Convention:** .NET project folders use PascalCase — `Evently`, not `evently` or `evently-app`.
""",
            1,
            requiresVerification: false,
            tip: "If VS Code asks 'Do you trust the authors of the files in this folder?', click 'Yes, I trust the authors'");

        AddStep(db, m0l1.Id,
            "Open the integrated terminal",
            """
## Open the VS Code terminal

Press **Ctrl + `** (the backtick key, below Escape) — or click **Terminal → New Terminal** from the top menu.

Type this and press Enter:

```bash
echo "ready"
```

You should see `ready` printed back, and your prompt should show you're inside the **`Evently`** folder.

> **Why the integrated terminal?** It automatically opens inside your workspace folder so every command runs in the right place.
""",
            2,
            requiresVerification: false,
            tip: "On Mac, use Ctrl + ` or Cmd + J");

        AddStep(db, m0l1.Id,
            "Verify Git is installed",
            """
## Check Git

Run this in your terminal:

```bash
git --version
```

You should see something like `git version 2.45.0` (anything 2.30+ works).

**Not installed?** Download Git from [git-scm.com](https://git-scm.com), install it, and restart VS Code.
""",
            3,
            requiresVerification: true,
            tip: "Git comes pre-installed on macOS and most Linux distributions",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"git --version"}""")
            });

        AddStep(db, m0l1.Id,
            "Verify .NET 10 is installed",
            """
## Check .NET 10 SDK

Run this in your terminal:

```bash
dotnet --version
```

You should see `10.0.x`.

**Older version or not found?** Download the **.NET 10 SDK** from [dot.net](https://dotnet.microsoft.com/download), install it, and restart VS Code.

> **What is the .NET SDK?** It includes the C# compiler, the `dotnet` CLI, runtime, and project templates.
""",
            4,
            requiresVerification: true,
            tip: "Make sure you install the SDK (not just the runtime)",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet --version"}""")
            });

        var m0l2 = AddLesson(db, mod0.Id,
            "Configure Git",
            "Tell Git who you are so every commit is attributed to your profile.",
            """
# Configure Git

Git attaches your name and email to every commit you make. This is how teammates (and future-you) know who changed what and when.

You only need to do this once — these settings are saved globally on your machine.
""",
            2);

        AddStep(db, m0l2.Id,
            "Set your name",
            """
## Set your Git username

Replace `Your Name` with your actual name:

```bash
git config --global user.name "Your Name"
```

Confirm it was saved:

```bash
git config --global user.name
```

You should see your name printed back.
""",
            1,
            requiresVerification: true,
            tip: "Use your real name — this appears in your commit history",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"git config --global user.name"}""")
            });

        AddStep(db, m0l2.Id,
            "Set your email",
            """
## Set your Git email

Use the same email address as your GitHub account:

```bash
git config --global user.email "you@example.com"
```

Confirm it was saved:

```bash
git config --global user.email
```
""",
            2,
            requiresVerification: true,
            tip: "Matching your GitHub email links your commits to your GitHub profile",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"git config --global user.email"}""")
            });

        var m0l3 = AddLesson(db, mod0.Id,
            "Initialize Your Repository",
            "Turn your Evently folder into a Git repository with a .gitignore.",
            """
# Initialize Your Repository

Every project lives in a **repository** — a folder tracked by Git. When you run `git init`, Git creates a hidden `.git` folder inside **`Evently`** that stores the complete history of every change you make.
""",
            3);

        AddStep(db, m0l3.Id,
            "Initialize Git",
            """
## Turn Evently into a Git repository

Make sure your terminal is inside your **`Evently`** folder, then run:

```bash
git init
```

You should see: `Initialized empty Git repository in .../Evently/.git/`

Check the status:

```bash
git status
```

You should see `On branch main` (or `master`) and `No commits yet`.
""",
            1,
            requiresVerification: true,
            tip: "git init creates the hidden .git folder — never delete or edit it manually",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"git status"}""")
            });

        AddStep(db, m0l3.Id,
            "Create a .gitignore",
            """
## Create a .gitignore file

A `.gitignore` tells Git which files to skip so your repository stays clean. For .NET projects, we ignore:
- `bin/` and `obj/` — compiled output, regenerated every time you build
- `.env` files — secrets (never commit these)
- `.vs/` — editor metadata

Generate a complete .NET `.gitignore` inside **`Evently`**:

```bash
dotnet new gitignore
```

You should now see `.gitignore` appear in your VS Code Explorer sidebar.

### Your first Git habit: `add` → `commit` → `push`

If you run `git commit` right away, Git says **`nothing added to commit`** — because new files start as *untracked*. Git always uses a 3-command habit:

1. **Stage** your files (tell Git which changes to include in the next snapshot):
   ```bash
   git add .
   ```
2. **Commit** the snapshot locally with a clear message:
   ```bash
   git commit -m "chore: initialize repository"
   ```
3. **Push** your commits to GitHub (once we connect a remote repo in **Module 3**, you'll run):
   ```bash
   git push
   ```

> **Why stage first?** Staging lets you group only related changes into a clean commit instead of blindly saving everything at once.
""",
            2,
            requiresVerification: true,
            tip: "Remember the habit: git add . → git commit -m \"...\" → git push",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":".gitignore"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"git status"}""")
            });

        AddQuiz(db, m0l3.Id, new[]
        {
            ("What does `git init` do?",
             new[] { "Downloads the project from GitHub", "Creates a new Git repository in the current folder", "Logs you into GitHub", "Creates a new .NET project" },
             1,
             "`git init` creates a hidden `.git` folder in your current directory. This folder stores all version history. Without it, Git has nothing to track."),
            ("What belongs in a .gitignore?",
             new[] { "Your source code files", "README.md", "Build output like bin/ and obj/", "Your .csproj files" },
             2,
             "Build output is regenerated every time you compile — there's no reason to commit it. Committing it wastes space and causes conflicts."),
        });

        // ── Module 1: C# Fundamentals ─────────────────────────────────────────
        var mod1 = AddModule(db, curriculum.Id, "C# Fundamentals", 2, isFree: true);

        var m1l1 = AddLesson(db, mod1.Id,
            "Your First C# Program",
            "Create a console app and model an event with variables.",
            """
# Your First C# Program

You are going to build a small **console application** — a program that runs in the terminal, reads input, prints output, and exits. No web server, no database, no UI. Just C# code.

Why start here? Because you need to get comfortable with the language before adding complexity. The console app you build in this module models the same domain — events, registrations, attendees — that you will later persist to a database and expose over HTTP.

Same problem. Different layers. Build the core first.
""",
            1);

        AddStep(db, m1l1.Id,
            "Create the console project",
            """
## Create Evently.Console

Inside your `Evently` folder, run:

```bash
dotnet new console -n Evently.Console
cd Evently.Console
```

This creates a new folder `Evently.Console/` with two files:

```
Evently.Console/
  Program.cs          ← your code goes here
  Evently.Console.csproj  ← project configuration
```

The `.csproj` file is an XML file that tells .NET what your project is — its name, target framework, and dependencies. You rarely edit it by hand.

Run the project:

```bash
dotnet run
```

You should see: `Hello, World!`

> **dotnet run** compiles your code and runs it in one step. During development you will use this constantly.
""",
            1,
            requiresVerification: true,
            tip: "dotnet run = compile + execute. Use it every time you want to test your code.",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"Evently.Console/Program.cs"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build","workingDirectory":"Evently.Console"}""")
            });

        AddStep(db, m1l1.Id,
            "Tour the generated template",
            """
## Understand what .NET just created for you

Before writing your own code, open each file in VS Code and see what's inside:

### 1. `Evently.Console.csproj` (project config)

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
```

| Line | What it means |
|---|---|
| `<OutputType>Exe</OutputType>` | Builds an executable program you can run (instead of a reusable library) |
| `<TargetFramework>net10.0</TargetFramework>` | Targets .NET 10 |
| `<ImplicitUsings>enable</ImplicitUsings>` | Automatically imports common namespaces like `System` so you can write `Console.WriteLine` right away |
| `<Nullable>enable</Nullable>` | Warns you when a variable might unexpectedly be `null` — prevents classic crash bugs |

### 2. `Program.cs` (entry point)

```csharp
Console.WriteLine("Hello, World!");
```

Modern C# uses **top-level statements** — you don't need to wrap your first lines in a `class Program` or `static void Main()`. The compiler generates that for you behind the scenes.

### 3. `bin/` and `obj/` folders
After running `dotnet run`, .NET creates `bin/` (your compiled app) and `obj/` (temporary build files). Remember `.gitignore` from Module 1? These are automatically ignored so they never clutter Git!
""",
            2,
            requiresVerification: false,
            tip: "You can click any file in the VS Code Explorer on the left to inspect it");

        AddStep(db, m1l1.Id,
            "Declare variables and print event details",
            """
## Variables and Console.WriteLine

Open `Evently.Console/Program.cs`. Replace everything with:

```csharp
string eventName = "dotnet conf";
DateTime eventDate = new DateTime(2027, 11, 15);
int capacity = 500;

Console.WriteLine($"Event: {eventName}");
Console.WriteLine($"Date: {eventDate:MMMM dd, yyyy}");
Console.WriteLine($"Capacity: {capacity} seats");
```

Run it:

```bash
dotnet run
```

You should see the event details printed.

---

**What you just used:**

| Concept | Example |
|---|---|
| `string` | Text — always in double quotes |
| `DateTime` | A date and time value |
| `int` | A whole number |
| `$"..."` | String interpolation — embed variables with `{name}` |
| `Console.WriteLine` | Print a line to the terminal |

> **String interpolation** (`$"Hello, {name}!"`) is cleaner than concatenation (`"Hello, " + name + "!"`). You will use it everywhere in C#.
""",
            3,
            requiresVerification: true,
            tip: "Format dates with :MMMM dd, yyyy inside the interpolation braces",
            suggestedCommitMessage: "feat(console): print event details",
            commitMessagePattern: @"^feat\(console\):",
            commitMessageExplanation: "`feat` = new behaviour. `(console)` = the scope (which part of the project). Description is lowercase, present tense.",
            checks: new[] {
                Check(VerificationCheckType.FileContains, """{"path":"Evently.Console/Program.cs","pattern":"Console\\.WriteLine"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"Evently.Console/Program.cs","pattern":"\\$\""}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build","workingDirectory":"Evently.Console"}""")
            });

        AddQuiz(db, m1l1.Id, new[]
        {
            ("What does `dotnet run` do?",
             new[] { "Only compiles the project", "Compiles and runs the project", "Creates a new project", "Runs tests" },
             1,
             "`dotnet run` is a shortcut that compiles and immediately runs your project. For just compiling, use `dotnet build`."),
            ("What is string interpolation in C#?",
             new[] { "Declaring a string variable", "Connecting to a string database", "Embedding variables directly inside a string using $\"...{var}...\"", "Converting a number to a string" },
             2,
             "String interpolation lets you write `$\"Hello, {name}!\"` instead of `\"Hello, \" + name + \"!\"`. It is the preferred way to build strings in modern C#."),
        });

        var m1l2 = AddLesson(db, mod1.Id,
            "Classes and Objects",
            "Move event data into a proper C# class with private setters and a factory method.",
            """
# Classes and Objects

Right now your event data lives as loose variables in `Program.cs`. In real C# code, related data lives together in a **class**.

A class has two jobs:
1. Hold data (**properties**)
2. Define behaviour (**methods**)

You are going to create an `Event` class that holds event data and enforces rules about it.
""",
            2);

        AddStep(db, m1l2.Id,
            "Create Event.cs",
            """
## One class per file

In C#, the convention is **one class per file**. The filename matches the class name.

Create `Evently.Console/Event.cs`:

```csharp
namespace Evently.Console;

public sealed class Event
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public DateTime Date { get; private set; }
    public int Capacity { get; private set; }

    private Event() { Name = string.Empty; }
}
```

**Two things to notice:**

1. `private set` — the property can be read by anyone but only changed by the class itself. This is **encapsulation** — the class controls its own data.
2. `private Event()` — a private constructor prevents anyone from writing `new Event()`. We'll add a factory method next.
3. `sealed` — this class cannot be inherited. Domain entities are almost never subclassed.

> **namespace** groups related code together (use the project name — `Evently.Console`, `Evently.Domain`, etc.). Whenever another file needs classes from this namespace, it imports them with **`using Evently.Console;`**.
>
> **Guid** (Globally Unique Identifier) is a random 128-bit ID like `a1b2c3d4-...`. Using `Guid` lets your C# code create unique IDs before saving to a database — no auto-increment conflicts.
""",
            1,
            requiresVerification: true,
            tip: "Sealed classes are slightly faster and clearer about intent — they're not meant to be extended",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"Evently.Console/Event.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"Evently.Console/Event.cs","pattern":"private set"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"Evently.Console/Event.cs","pattern":"public Guid Id"}""")
            });

        AddStep(db, m1l2.Id,
            "Add a factory method",
            """
## Why not use a constructor?

A public constructor like `new Event("dotnet conf", ...)` has no way to enforce rules — anyone can pass empty strings or past dates.

A **static factory method** runs validation before creating the object:

```csharp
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
```

Add this method inside your `Event` class. Then update `Program.cs` to use it:

```csharp
var ev = Event.Create("dotnet conf", DateTime.UtcNow.AddDays(30), 500);
Console.WriteLine($"Created: {ev.Name} on {ev.Date:MMMM dd, yyyy}");
```

Run it. If you try passing an empty name or past date, it throws immediately — the object never exists in an invalid state.
""",
            2,
            requiresVerification: true,
            tip: "ArgumentException.ThrowIfNullOrWhiteSpace is .NET 6+ — cleaner than writing the if yourself",
            suggestedCommitMessage: "feat(console): add Event class with factory method",
            commitMessagePattern: @"^feat\(console\):",
            commitMessageExplanation: "feat = new behaviour added. The Event class is new functionality.",
            checks: new[] {
                Check(VerificationCheckType.FileContains, """{"path":"Evently.Console/Event.cs","pattern":"public static Event Create"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"Evently.Console/Event.cs","pattern":"ArgumentException"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build","workingDirectory":"Evently.Console"}""")
            });

        AddStep(db, m1l2.Id,
            "Add Attendee and Register",
            """
## Multiple classes working together

Create `Evently.Console/Attendee.cs`:

```csharp
namespace Evently.Console;

public sealed class Attendee
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }

    private Attendee() { Name = string.Empty; }

    public static Attendee Create(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new Attendee { Id = Guid.NewGuid(), Name = name };
    }
}
```

Now add a registration list and `Register` method to `Event`:

```csharp
private readonly List<Attendee> _attendees = [];
public IReadOnlyList<Attendee> Attendees => _attendees.AsReadOnly();

public void Register(Attendee attendee)
{
    if (_attendees.Count >= Capacity)
        throw new InvalidOperationException($"{Name} is at capacity.");
    _attendees.Add(attendee);
}
```

> `IReadOnlyList<T>` exposes the list as read-only to callers — they can read it but can't add or remove items directly. The `List<T>` itself stays private.

Test it in `Program.cs`:

```csharp
var ev = Event.Create("dotnet conf", DateTime.UtcNow.AddDays(30), 2);
ev.Register(Attendee.Create("Alice"));
ev.Register(Attendee.Create("Bob"));
Console.WriteLine($"Registered: {ev.Attendees.Count}/{ev.Capacity}");
```
""",
            3,
            requiresVerification: true,
            tip: "IReadOnlyList exposes the data without exposing the ability to modify it",
            suggestedCommitMessage: "feat(console): add Attendee and registration",
            commitMessagePattern: @"^feat\(console\):",
            commitMessageExplanation: "feat = new behaviour. Each commit should represent one logical change.",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"Evently.Console/Attendee.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"Evently.Console/Event.cs","pattern":"void Register"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"Evently.Console/Event.cs","pattern":"IReadOnlyList"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build","workingDirectory":"Evently.Console"}""")
            });

        AddQuiz(db, m1l2.Id, new[]
        {
            ("Why use `private set` on a property?",
             new[] { "It makes the property faster to access", "It prevents the class from changing its own data", "It prevents external code from changing the value — only the class itself can", "It makes the property required" },
             2,
             "Private setters enforce encapsulation — the object controls its own state. External code can read the value but cannot overwrite it without going through a method that can apply business rules."),
            ("Why use a factory method instead of a public constructor?",
             new[] { "Constructors are slower than methods", "Factory methods can return null when validation fails", "Factory methods can validate inputs before creating the object", "It is just a naming convention" },
             2,
             "With a factory method, validation runs before the object is created. If validation fails, the object never exists. With a public constructor, you need to remember to validate after construction — easy to forget."),
            ("What does `sealed` on a class mean?",
             new[] { "The class can only have private members", "The class cannot be instantiated", "The class cannot be used as a base class for inheritance", "The class is immutable" },
             2,
             "`sealed` prevents other classes from inheriting from this one. Domain entities are almost always sealed — there's no reason to extend them and doing so would create confusing hierarchies."),
        });

        var m1l3 = AddLesson(db, mod1.Id,
            "Collections and LINQ",
            "Filter, sort, and transform lists of events using LINQ.",
            """
# Collections and LINQ

You have one event. Real applications have thousands.

**LINQ** (Language Integrated Query) is C#'s built-in toolkit for querying collections. It reads like English and handles filtering, sorting, grouping, and transforming data.

You will use LINQ constantly — in this console app, in your API handlers, in your database queries.
""",
            3);

        AddStep(db, m1l3.Id,
            "Create a list of events",
            """
## List<T>

A `List<T>` holds multiple objects of the same type. Create several events in `Program.cs`:

```csharp
var events = new List<Event>
{
    Event.Create("dotnet conf", DateTime.UtcNow.AddDays(5), 500),
    Event.Create("VS Code day", DateTime.UtcNow.AddDays(14), 100),
    Event.Create("Azure Summit", DateTime.UtcNow.AddDays(30), 1000),
    Event.Create("C# workshop", DateTime.UtcNow.AddDays(60), 25),
    Event.Create("Blazor meetup", DateTime.UtcNow.AddDays(90), 50),
};

Console.WriteLine($"Total events: {events.Count}");
```

Run it. You should see `Total events: 5`.

> `Count` on a list returns the number of items. It's a property, not a method — no parentheses.
""",
            1,
            requiresVerification: true,
            tip: "List<T> is zero-indexed — events[0] is the first item",
            checks: new[] {
                Check(VerificationCheckType.FileContains, """{"path":"Evently.Console/Program.cs","pattern":"List<Event>"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build","workingDirectory":"Evently.Console"}""")
            });

        AddStep(db, m1l3.Id,
            "Filter with Where",
            """
## Filter with .Where()

LINQ's `.Where()` takes a **lambda** — an inline function — and returns only items that match:

```csharp
var soonEvents = events
    .Where(e => e.Date <= DateTime.UtcNow.AddDays(14))
    .ToList();

Console.WriteLine($"Events in the next 14 days: {soonEvents.Count}");
foreach (var e in soonEvents)
    Console.WriteLine($"  - {e.Name} ({e.Date:MMM dd})");
```

**Breaking down the lambda:** `e => e.Date <= DateTime.UtcNow.AddDays(14)`
- `e` is the current item (each event in the list)
- `=>` separates the parameter from the body
- The body is a condition that returns `true` or `false`

`.Where()` returns only the items where the condition is `true`.

> LINQ methods are **lazy** — `.Where()` does not execute immediately. `.ToList()` forces evaluation. Without it, nothing runs.
""",
            2,
            requiresVerification: true,
            tip: "Chain LINQ methods: .Where(...).OrderBy(...).ToList()",
            checks: new[] {
                Check(VerificationCheckType.FileContains, """{"path":"Evently.Console/Program.cs","pattern":"\\.Where\\("}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build","workingDirectory":"Evently.Console"}""")
            });

        AddStep(db, m1l3.Id,
            "Sort with OrderBy and handle exceptions",
            """
## Sort and guard against full capacity

Add sorting and a capacity check:

```csharp
// Sort by date, earliest first
var sorted = events
    .OrderBy(e => e.Date)
    .ToList();

Console.WriteLine("All events (sorted):");
foreach (var e in sorted)
    Console.WriteLine($"  {e.Date:MMM dd} — {e.Name} ({e.Capacity} seats)");
```

Now test the capacity guard:

```csharp
var smallEvent = Event.Create("tiny meetup", DateTime.UtcNow.AddDays(7), 1);
smallEvent.Register(Attendee.Create("Alice"));

try
{
    smallEvent.Register(Attendee.Create("Bob")); // should throw
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Caught: {ex.Message}");
}
```

> **Try/catch** handles exceptions gracefully. Without it, an unhandled exception crashes the program. The `catch` block runs only when the exception type matches.
""",
            3,
            requiresVerification: true,
            tip: "Use OrderByDescending for reverse order",
            suggestedCommitMessage: "feat(console): filter and sort events with LINQ",
            commitMessagePattern: @"^feat\(console\):",
            commitMessageExplanation: "feat = adding new behaviour to filter and sort events.",
            checks: new[] {
                Check(VerificationCheckType.FileContains, """{"path":"Evently.Console/Program.cs","pattern":"\\.OrderBy\\("}"""),
                Check(VerificationCheckType.FileContains, """{"path":"Evently.Console/Program.cs","pattern":"catch"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build","workingDirectory":"Evently.Console"}""")
            });

        AddQuiz(db, m1l3.Id, new[]
        {
            ("What does .Where() return?",
             new[] { "The first matching item", "A new list with only the items that match the condition", "The index of the matching item", "true or false" },
             1,
             ".Where() filters a collection and returns an IEnumerable<T> containing only the items where the lambda returns true. Call .ToList() to materialize it."),
            ("What is a lambda expression?",
             new[] { "A type of class", "A database query", "An inline anonymous function written as parameter => body", "A keyword for creating lists" },
             2,
             "A lambda is a compact way to write a function inline. `e => e.Capacity > 100` means: for each item e, return true if its Capacity is greater than 100."),
        });

        // ── Module 2: Git Workflow ─────────────────────────────────────────────
        var mod2 = AddModule(db, curriculum.Id, "Git Workflow", 3, isFree: true);

        var m2l1 = AddLesson(db, mod2.Id,
            "Your First Commits",
            "Stage your work and commit it with a meaningful message.",
            """
# Your First Commits

You have written code. Now you need to save it to history.

A **commit** is a snapshot of your project at a specific point in time. Git stores every commit forever. You can always go back.

The workflow is always the same:
1. Write some code
2. Stage the changes (`git add`)
3. Commit with a message (`git commit`)

You will do this hundreds of times building Evently.
""",
            1);

        AddStep(db, m2l1.Id,
            "Check what has changed",
            """
## git status

Run this from your `Evently` folder:

```bash
git status
```

You will see your files listed as **untracked** — Git sees them but isn't tracking them yet.

```
Untracked files:
  Evently.Console/
```

> **Untracked** means Git knows the file exists but has never been told to watch it.
""",
            1,
            requiresVerification: true,
            tip: "Run git status constantly — before and after every operation",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"git status"}""")
            });

        AddStep(db, m2l1.Id,
            "Stage your files",
            """
## git add

**Staging** tells Git: "include these changes in the next commit."

Add everything in the current folder:

```bash
git add .
```

The `.` means "everything here and in subdirectories."

Now check status again:

```bash
git status
```

Your files should now show as **Changes to be committed** (usually in green). They are staged — ready to commit.

> **Why a staging area?** It lets you commit only part of your changes. You might have three modified files but only want to commit two of them. Stage exactly what belongs in this commit.
""",
            2,
            requiresVerification: true,
            tip: "git add -p lets you stage specific lines within a file",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"git status"}""")
            });

        AddStep(db, m2l1.Id,
            "Make your first commit",
            """
## git commit

```bash
git commit -m "feat(console): add Event, Attendee classes and LINQ filtering"
```

Then verify:

```bash
git log --oneline
```

You should see one commit in the log with your message.

---

## Conventional Commits

This course uses **Conventional Commits** — a standard format used in real teams:

```
<type>(<scope>): <description>
```

| Type | When to use |
|------|-------------|
| `feat` | Adding new functionality |
| `fix` | Fixing a bug |
| `chore` | Setup, config, tooling (no feature) |
| `refactor` | Restructuring without changing behaviour |
| `docs` | Documentation only |
| `test` | Adding or updating tests |

**Rules:**
- Lowercase description
- Present tense ("add", not "added")
- No period at the end
- Scope is optional but helpful

**Good:** `feat(console): add capacity enforcement`
**Bad:** `Added stuff` / `WIP` / `fix`

> Why does this matter? In a real job, your commit history is read by teammates, used in release notes, and searched when debugging. A good commit message tells the story of your project.
""",
            3,
            requiresVerification: true,
            tip: "git log --oneline shows a compact one-line-per-commit view",
            suggestedCommitMessage: "feat(console): add Event, Attendee classes and LINQ filtering",
            commitMessagePattern: @"^(feat|fix|chore|refactor|docs|test)",
            commitMessageExplanation: "Use a Conventional Commit type. For new functionality, use `feat`.",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"git log --oneline"}"""),
                Check(VerificationCheckType.PatternMatches, """{"pattern":"^(feat|fix|chore|refactor|docs|test)","target":"commitMessage"}""")
            });

        AddQuiz(db, m2l1.Id, new[]
        {
            ("What does `git add .` do?",
             new[] { "Commits all changes", "Creates a new branch", "Stages all changes in the current directory for the next commit", "Downloads changes from GitHub" },
             2,
             "`git add` moves changes from the working directory to the staging area. The `.` means all files recursively. Without staging, `git commit` has nothing to commit."),
            ("In Conventional Commits, what does `feat` mean?",
             new[] { "A bug fix", "A new feature or behaviour", "A formatting change", "A breaking change" },
             1,
             "`feat` signals that the commit introduces new functionality. It's used in automated changelogs and versioning tools to know when new features were added."),
        });

        var m2l2 = AddLesson(db, mod2.Id,
            "Push to GitHub",
            "Connect your local repository to GitHub and push your commits.",
            """
# Push to GitHub

Your commits exist on your machine. GitHub is where you store them in the cloud — a backup, a collaboration point, and a portfolio.

You are going to create a repository on GitHub and push your local commits to it.
""",
            2);

        AddStep(db, m2l2.Id,
            "Create a GitHub repository",
            """
## Create your repository on GitHub

1. Go to [github.com/new](https://github.com/new)
2. Name it **`Evently`**, choose **Public**, and leave README / `.gitignore` **unchecked** (you already have them locally)
3. Click **Create repository**

GitHub will show you a list of commands under **"…or push an existing repository from the command line"**. Run them in your **`Evently`** terminal (replace `<your-username>` with your GitHub username):

```bash
git remote add origin https://github.com/<your-username>/Evently.git
git branch -M main
git push -u origin main
```

**What each line does:**
- `git remote add origin ...` — saves your GitHub URL under the nickname `origin`
- `git branch -M main` — ensures your default branch is named `main` (not `master`)
- `git push -u origin main` — uploads your commits and remembers `origin main` so future pushes are just `git push`

> **Shortcut (GitHub CLI):** If you have `gh --version` installed, this one line does all of the above:
> `gh repo create Evently --public --source=. --remote=origin --push`

Confirm the remote is linked:

```bash
git remote -v
```

You should see `origin` pointing to your GitHub repo.

### Build the habit: check GitHub in your browser
Refresh your repository page on GitHub and confirm:
- Your files (like `.gitignore` and `Evently.Console/`) are visible
- The branch says **`main`**
- Your latest commit message appears at the top of the file list
""",
            1,
            requiresVerification: true,
            tip: "Install the GitHub CLI with: winget install GitHub.cli (Windows) or brew install gh (Mac)",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"git remote get-url origin"}""")
            });

        AddStep(db, m2l2.Id,
            "Push future commits",
            """
## git push

After this initial setup, pushing is just:

```bash
git push
```

Git sends all commits on your current branch to the remote.

Make a small change — add a comment to `Program.cs`, commit it, and push:

```bash
git add .
git commit -m "chore(console): add project notes"
git push
```

**Habit check:** Open your GitHub repository in the browser and refresh. Confirm your new commit message (`chore(console): add project notes`) and the updated `Program.cs` appear in the commit history — never assume a push worked until you see it there!

> **origin** is the conventional name for your primary remote. When you clone a repository, Git names the source `origin` automatically.
""",
            2,
            requiresVerification: true,
            tip: "git push origin main pushes the main branch explicitly — same as git push if you're on main",
            suggestedCommitMessage: "chore(console): add project notes",
            commitMessagePattern: @"^chore\(console\):",
            commitMessageExplanation: "Adding comments is a chore — maintenance that improves readability without adding features.",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"git log --oneline"}""")
            });

        AddQuiz(db, m2l2.Id, new[]
        {
            ("What is `origin` in Git?",
             new[] { "The first commit in the repository", "The default name for the remote repository your local repo is linked to", "The main branch", "The folder where Git stores its data" },
             1,
             "`origin` is just a name — a shorthand for the URL of your remote repository. When you clone a repo, Git automatically names the source `origin`."),
        });

        var m2l3 = AddLesson(db, mod2.Id,
            "Branches & Pull Requests",
            "Work safely on a feature branch, open a Pull Request, and merge it into main.",
            """
# Branches & Pull Requests

In real teams, you rarely commit straight to `main`. Instead, you create a **branch** — a lightweight copy of your code where you can build and test changes safely without breaking what already works.

When the branch is ready, you open a **Pull Request (PR)** on GitHub to review and merge your work back into `main`.
""",
            3);

        AddStep(db, m2l3.Id,
            "Create a feature branch",
            """
## Create and switch to a new branch

From your **`Evently`** folder, create a branch called `docs/readme`:

```bash
git checkout -b docs/readme
```

> **What does `checkout -b` do?** It creates a brand-new branch and switches you onto it in one command. (`git branch` lists all your branches; the `*` marks the one you're currently on.)

Check your current branch:

```bash
git branch
```
""",
            1,
            requiresVerification: true,
            tip: "Use descriptive branch names like feat/events, fix/auth, or docs/readme",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"git branch"}""")
            });

        AddStep(db, m2l3.Id,
            "Add a README and commit on your branch",
            """
## Create README.md on your branch

Create `README.md` in the root of **`Evently`**:

```markdown
# Evently

A full-stack event booking platform built with .NET 10, PostgreSQL, Docker, and React.
```

Stage and commit it on your `docs/readme` branch:

```bash
git add README.md
git commit -m "docs: add Evently README"
```

> **Notice:** `main` hasn't changed at all yet — your new commit lives *only* on `docs/readme`.
""",
            2,
            requiresVerification: true,
            tip: "Staging a specific file (`git add README.md`) gives you fine-grained control over each commit",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"README.md"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"README.md","pattern":"Evently"}""")
            });

        AddStep(db, m2l3.Id,
            "Push your branch and open a PR",
            """
## Push the branch to GitHub

```bash
git push -u origin docs/readme
```

Now open your GitHub repo in the browser:
1. Click the **Compare & pull request** banner GitHub shows
2. Review your diff, click **Create pull request**, then click **Merge pull request**
3. Back in your terminal, switch back to `main` and pull the merged change:

```bash
git checkout main
git pull
```

**Habit check:** Refresh your GitHub repo page — `README.md` is now on `main`!
""",
            3,
            requiresVerification: true,
            tip: "`git pull` downloads and merges the latest changes from GitHub into your local branch",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"git status"}""")
            });

        AddQuiz(db, m2l3.Id, new[]
        {
            ("Why do teams use feature branches instead of committing straight to `main`?",
             new[] { "To isolate work in progress and keep `main` stable", "Branches make code compile faster", "GitHub blocks pushes to `main` by default", "Commits on `main` cannot have messages" },
             0,
             "Branches let you experiment and build features safely without breaking the working code on `main`. Pull Requests let you review changes before merging."),
            ("What does `git pull` do?",
             new[] { "Deletes your local branch", "Creates a new Pull Request", "Uploads your local commits", "Fetches and merges the latest commits from the remote repository" },
             3,
             "`git pull` syncs your local branch with the latest commits on GitHub — essential after merging a Pull Request in the browser."),
        });

        // ── Module 3: ASP.NET Core Basics ─────────────────────────────────────
        var mod3 = AddModule(db, curriculum.Id, "ASP.NET Core Basics", 4, isFree: true);

        var m3l1 = AddLesson(db, mod3.Id,
            "Scaffold the API",
            "Create Evently.Api and get your first endpoint returning JSON.",
            """
# Scaffold the API

The console app was for learning C#. Now you build the actual product — an HTTP API.

An API (Application Programming Interface) lets clients — browsers, mobile apps, the VS Code extension — send requests and get responses. Your API will handle:

- Creating events
- Registering for events
- Fetching event lists
- Authenticating users

You will build it with **ASP.NET Core Minimal API** — Microsoft's modern approach to building HTTP APIs in C#.
""",
            1);

        AddStep(db, m3l1.Id,
            "Create the project structure",
            """
## Project structure convention

.NET solutions use a `src/` folder for source projects. This separates source from tests, scripts, and docs.

From your `Evently` folder:

```bash
mkdir src
cd src
dotnet new webapi -n Evently.Api --no-openapi
cd ..
```

Your structure is now:

```
Evently/
  src/
    Evently.Api/
      Program.cs
      Evently.Api.csproj
  Evently.Console/
  .gitignore
```

> `--no-openapi` skips the Swagger/OpenAPI setup for now — we'll add it properly later.

Check it builds:

```bash
dotnet build src/Evently.Api
```
""",
            1,
            requiresVerification: true,
            tip: "Always use a src/ folder in .NET solutions — it keeps things clean as the project grows",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Api/Program.cs"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Api"}""")
            });

        AddStep(db, m3l1.Id,
            "Tour the Web API template",
            """
## Understand the ASP.NET Core template

Open `src/Evently.Api/` in VS Code and peek at these files before editing anything:

| File | Purpose |
|---|---|
| `Evently.Api.csproj` | Uses `Microsoft.NET.Sdk.Web` (gives you the HTTP server, routing, and JSON tools) |
| `Program.cs` | Configures services, middleware, and HTTP endpoints |
| `appsettings.json` | Stores configuration like logging levels and connection strings (never put real passwords here!) |
| `Properties/launchSettings.json` | Controls local dev URLs, ports, and `ASPNETCORE_ENVIRONMENT=Development` |

Inside **`Program.cs`**, every ASP.NET Core app follows the same 3-part rhythm:
1. **`var builder = WebApplication.CreateBuilder(args);`** — loads config and prepares services (dependency injection).
2. **`var app = builder.Build();`** — builds the web app and HTTP pipeline where you map endpoints like `app.MapGet(...)`.
3. **`app.Run();`** — starts listening for HTTP requests until you press `Ctrl + C`.
""",
            2,
            requiresVerification: false,
            tip: "Notice the difference from Console: Web API uses Sdk.Web instead of Sdk");

        AddStep(db, m3l1.Id,
            "Add GET /events endpoint",
            """
## Minimal API

Open `src/Evently.Api/Program.cs`. Replace its contents with:

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/events", () =>
{
    return new[]
    {
        new { Id = Guid.NewGuid(), Name = "dotnet conf", Capacity = 500 },
        new { Id = Guid.NewGuid(), Name = "VS Code day", Capacity = 100 },
    };
});

app.Run();
```

Run it:

```bash
dotnet run --project src/Evently.Api
```

Look at the `Now listening on: http://localhost:XXXX` line printed in your terminal (the port number is randomized per project in `launchSettings.json`). Open that URL with `/events` at the end (e.g. `http://localhost:5234/events`). You should see JSON.

---

**What is happening:**
- `MapGet("/events", ...)` registers a handler for `GET /events`
- The return value is automatically serialized to JSON
- No controllers, no routing config — just a function mapped to a URL

> This is **Minimal API** — introduced in .NET 6. It is now the preferred way to build APIs in C#.
""",
            3,
            requiresVerification: true,
            tip: "Press Ctrl+C to stop the running server before making changes",
            suggestedCommitMessage: "feat(api): scaffold Evently.Api with GET /events",
            commitMessagePattern: @"^feat\(api\):",
            commitMessageExplanation: "feat = new behaviour. The API and its first endpoint are new functionality.",
            checks: new[] {
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Api/Program.cs","pattern":"MapGet"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Api/Program.cs","pattern":"/events"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Api"}""")
            });

        AddQuiz(db, m3l1.Id, new[]
        {
            ("What does app.MapGet() do?",
             new[] { "Creates a database table", "Registers a handler function for HTTP GET requests at a given URL", "Runs the application", "Adds middleware to the pipeline" },
             1,
             "MapGet registers a route — when a GET request arrives at the specified path, the provided function runs and its return value becomes the response body."),
        });

        var m3l2 = AddLesson(db, mod3.Id,
            "Route Parameters and Status Codes",
            "Add GET /events/{id} with 404 handling and POST /events.",
            """
# Route Parameters and Status Codes

A real API does more than return a list. It:
- Returns a **specific** item by ID
- Tells callers when something **doesn't exist** (404)
- **Accepts** new data to create resources (POST)

HTTP status codes are how APIs communicate what happened. Using the right code is what separates a professional API from a toy.
""",
            2);

        AddStep(db, m3l2.Id,
            "Add GET /events/{id}",
            """
## Route parameters

A route parameter is a variable part of the URL. Wrap it in `{}`:

```csharp
app.MapGet("/events/{id:guid}", (Guid id) =>
{
    // For now, return a fake event matching the requested ID
    var fakeEvent = new { Id = id, Name = "dotnet conf", Capacity = 500 };

    if (id == Guid.Empty)
        return Results.NotFound();

    return Results.Ok(fakeEvent);
});
```

**What's new:**
- `{id:guid}` — the `:guid` is a **route constraint**. ASP.NET Core validates the value is a GUID before calling your handler. If it's not, it returns 400 automatically.
- `Results.NotFound()` — returns HTTP 404
- `Results.Ok(fakeEvent)` — returns HTTP 200 with JSON

Try it:
- `GET /events/00000000-0000-0000-0000-000000000000` → 404
- `GET /events/any-valid-guid` → 200 with event data
""",
            1,
            requiresVerification: true,
            tip: "Route constraints (:guid, :int, :alpha) validate URL segments automatically",
            checks: new[] {
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Api/Program.cs","pattern":"Results\\.NotFound"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Api/Program.cs","pattern":"\\{id"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Api"}""")
            });

        AddStep(db, m3l2.Id,
            "Add POST /events",
            """
## Accepting a request body

```csharp
app.MapPost("/events", (CreateEventRequest request) =>
{
    var newEvent = new
    {
        Id = Guid.NewGuid(),
        Name = request.Name,
        Date = request.Date,
        Capacity = request.Capacity
    };

    return Results.Created($"/events/{newEvent.Id}", newEvent);
});

record CreateEventRequest(string Name, DateTime Date, int Capacity);
```

**What's new:**
- `MapPost` handles HTTP POST requests
- The `request` parameter is automatically deserialized from the JSON body
- `Results.Created(location, body)` returns HTTP 201 with a `Location` header pointing to the new resource
- `record` — a C# 9+ type for simple data-carrying objects. Perfect for request/response shapes.

Test it with a tool like [Bruno](https://usebruno.com) or just curl:

```bash
curl -X POST http://localhost:5000/events \
  -H "Content-Type: application/json" \
  -d '{"name":"my event","date":"2027-06-01","capacity":100}'
```
""",
            2,
            requiresVerification: true,
            tip: "Records are immutable by default and have value-based equality — great for DTOs",
            suggestedCommitMessage: "feat(api): add GET /events/{id} and POST /events",
            commitMessagePattern: @"^feat\(api\):",
            commitMessageExplanation: "feat = new endpoints added.",
            checks: new[] {
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Api/Program.cs","pattern":"MapPost"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Api/Program.cs","pattern":"Results\\.Created"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Api"}""")
            });

        AddQuiz(db, m3l2.Id, new[]
        {
            ("What HTTP status code means 'resource was created'?",
             new[] { "200 OK", "204 No Content", "201 Created", "202 Accepted" },
             2,
             "201 Created is the correct status for a successful POST that creates a new resource. It should include a Location header pointing to the new resource's URL."),
            ("What does a route constraint like {id:guid} do?",
             new[] { "Generates a GUID automatically", "Validates that the route segment is a valid GUID before the handler runs", "Makes the parameter optional", "Encrypts the ID" },
             1,
             "Route constraints validate URL segments. If the value doesn't match the constraint, ASP.NET Core returns 400 Bad Request automatically — your handler never runs."),
        });

        // ── Module 4: Clean Architecture ──────────────────────────────────────
        var mod4 = AddModule(db, curriculum.Id, "Clean Architecture", 5, isFree: false);

        var m4l1 = AddLesson(db, mod4.Id,
            "The Domain Project",
            "Create Evently.Domain — the heart of the architecture.",
            """
# Clean Architecture

Your API currently has a problem: all the logic lives in `Program.cs`. As you add more features, that file will become unmaintainable.

**Clean Architecture** solves this by separating your code into layers, each with a single responsibility:

```
Evently.Api            HTTP layer — routes, request/response shapes
Evently.Application    Use cases — commands and queries
Evently.Infrastructure Database, external services
Evently.Domain         Business rules — entities and their invariants
```

The critical rule: **dependencies only point inward**. The Domain knows nothing about the database or HTTP. The Application knows about the Domain but not the database. Infrastructure implements interfaces defined by Application.

This makes your code:
- **Testable** — test business logic without a database
- **Maintainable** — change infrastructure without touching business rules
- **Clear** — every file has an obvious home

You will build these layers one by one, starting with the innermost: **Domain**.
""",
            1);

        AddStep(db, m4l1.Id,
            "Create Evently.Domain",
            """
## Create the class library

```bash
cd src
dotnet new classlib -n Evently.Domain
cd Evently.Domain
rm Class1.cs
mkdir Entities
mkdir Exceptions
cd ../..
```

Your structure:

```
src/
  Evently.Api/
  Evently.Domain/
    Entities/
    Exceptions/
    Evently.Domain.csproj
```

> `classlib` creates a class library — a project with no entry point (no `Main` method). It compiles to a `.dll` that other projects reference.

Build it:

```bash
dotnet build src/Evently.Domain
```
""",
            1,
            requiresVerification: true,
            tip: "Class libraries are the building blocks of .NET solutions — they compile to DLLs that other projects reference",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Domain/Evently.Domain.csproj"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Domain"}""")
            });

        AddStep(db, m4l1.Id,
            "Create the Event entity",
            """
## Domain entities

A domain entity enforces business rules. It is not a bag of data — it is an object with **invariants** (rules that are always true).

Create `src/Evently.Domain/Entities/Event.cs`:

```csharp
namespace Evently.Domain.Entities;

public sealed class Event
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public DateTime StartsAt { get; private set; }
    public int Capacity { get; private set; }

    private readonly List<Registration> _registrations = [];
    public IReadOnlyList<Registration> Registrations => _registrations.AsReadOnly();

    private Event() { Name = string.Empty; Description = string.Empty; }

    public static Event Create(string name, string description, DateTime startsAt, int capacity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        if (startsAt <= DateTime.UtcNow)
            throw new ArgumentException("Event must start in the future.");
        if (capacity < 1)
            throw new ArgumentException("Capacity must be at least 1.");

        return new Event
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            StartsAt = startsAt,
            Capacity = capacity
        };
    }

    public void Register(Guid attendeeId)
    {
        if (_registrations.Count >= Capacity)
            throw new Exceptions.EventFullException(Id);

        _registrations.Add(Registration.Create(Id, attendeeId));
    }
}
```
""",
            2,
            requiresVerification: true,
            tip: "The private EF Core constructor (private Event()) is required for EF to materialize entities from the database",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Domain/Entities/Event.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Domain/Entities/Event.cs","pattern":"private set"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Domain/Entities/Event.cs","pattern":"public static Event Create"}""")
            });

        AddStep(db, m4l1.Id,
            "Add Registration entity and domain exceptions",
            """
## Registration entity

Create `src/Evently.Domain/Entities/Registration.cs`:

```csharp
namespace Evently.Domain.Entities;

public sealed class Registration
{
    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public Guid AttendeeId { get; private set; }
    public DateTimeOffset RegisteredAt { get; private set; }

    private Registration() { }

    internal static Registration Create(Guid eventId, Guid attendeeId)
    {
        return new Registration
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            AttendeeId = attendeeId,
            RegisteredAt = DateTimeOffset.UtcNow
        };
    }
}
```

> `internal` means the method is only accessible within the same project. `Registration.Create` is `internal` because only `Event.Register` should create registrations — not outside callers.

## Domain exceptions

Create `src/Evently.Domain/Exceptions/EventFullException.cs`:

```csharp
namespace Evently.Domain.Exceptions;

public sealed class EventFullException : Exception
{
    public EventFullException(Guid eventId)
        : base($"Event {eventId} has reached its capacity.") { }
}
```

Create `src/Evently.Domain/Exceptions/EventNotFoundException.cs`:

```csharp
namespace Evently.Domain.Exceptions;

public sealed class EventNotFoundException : Exception
{
    public EventNotFoundException(Guid eventId)
        : base($"Event {eventId} was not found.") { }
}
```

Build:

```bash
dotnet build src/Evently.Domain
```
""",
            3,
            requiresVerification: true,
            tip: "internal access modifier restricts visibility to the current assembly — useful for domain internals",
            suggestedCommitMessage: "feat(domain): add Event, Registration entities and domain exceptions",
            commitMessagePattern: @"^feat\(domain\):",
            commitMessageExplanation: "feat = new domain model. scope = domain. This is a major step.",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Domain/Entities/Registration.cs"}"""),
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Domain/Exceptions/EventFullException.cs"}"""),
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Domain/Exceptions/EventNotFoundException.cs"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Domain"}""")
            });

        AddQuiz(db, m4l1.Id, new[]
        {
            ("In Clean Architecture, which layer should know about the database?",
             new[] { "Domain", "Application", "Infrastructure", "All of them" },
             2,
             "Only Infrastructure knows about the database. Domain and Application are database-agnostic. This means you can swap out PostgreSQL for another database without touching business logic."),
            ("Why are domain exceptions better than generic exceptions?",
             new[] { "They are faster", "They let callers catch specific failure types and respond appropriately", "They have better error messages", "They are required by the .NET framework" },
             1,
             "With typed exceptions, the API layer can catch EventFullException and return 409 Conflict, while catching EventNotFoundException and returning 404 Not Found — different responses for different failures."),
        });

        var m4l2 = AddLesson(db, mod4.Id,
            "Unit Testing Your Domain",
            "Write fast, reliable xUnit tests that prove your Event business rules work.",
            """
# Unit Testing Your Domain

One huge payoff of Clean Architecture is **easy testing**. Because `Evently.Domain` has zero database or HTTP dependencies, you can test your business rules in milliseconds with **xUnit** — .NET's most popular unit testing framework.

Every test follows the **Arrange → Act → Assert** pattern:
1. **Arrange** — set up the data you need
2. **Act** — run the method you're testing
3. **Assert** — verify the result matches what you expect
""",
            2);

        AddStep(db, m4l2.Id,
            "Create Evently.Domain.Tests",
            """
## Create the xUnit test project

From your **`Evently`** folder:

```bash
mkdir tests
dotnet new xunit -n Evently.Domain.Tests -o tests/Evently.Domain.Tests
dotnet add tests/Evently.Domain.Tests reference src/Evently.Domain
```

> **Why a separate `tests/` folder?** Keeping tests beside `src/` (not inside it) guarantees test packages never ship in your production API.

Verify it builds:

```bash
dotnet build tests/Evently.Domain.Tests
```
""",
            1,
            requiresVerification: true,
            tip: "Convention: mirror your project name with `.Tests` (Evently.Domain → Evently.Domain.Tests)",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"tests/Evently.Domain.Tests/Evently.Domain.Tests.csproj"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build tests/Evently.Domain.Tests"}""")
            });

        AddStep(db, m4l2.Id,
            "Write Event domain tests",
            """
## Test capacity enforcement with xUnit

Create `tests/Evently.Domain.Tests/EventTests.cs`:

```csharp
using Evently.Domain.Entities;
using Evently.Domain.Exceptions;

namespace Evently.Domain.Tests;

public class EventTests
{
    [Fact]
    public void Register_WhenFull_ThrowsEventFullException()
    {
        // Arrange
        var ev = Event.Create("Mini Conf", "Small room", DateTime.UtcNow.AddDays(7), capacity: 1);
        ev.Register(Guid.NewGuid());

        // Act & Assert
        Assert.Throws<EventFullException>(() => ev.Register(Guid.NewGuid()));
    }
}
```

> **What is `[Fact]`?** It's an xUnit **attribute** that marks a method as a test case so `dotnet test` discovers and runs it automatically.

Run your test suite:

```bash
dotnet test tests/Evently.Domain.Tests
```
""",
            2,
            requiresVerification: true,
            tip: "Name tests clearly: Method_Scenario_ExpectedOutcome",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"tests/Evently.Domain.Tests/EventTests.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"tests/Evently.Domain.Tests/EventTests.cs","pattern":"\\[Fact\\]"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet test tests/Evently.Domain.Tests"}""")
            });

        AddQuiz(db, m4l2.Id, new[]
        {
            ("In xUnit, what does the `[Fact]` attribute do?",
             new[] { "Marks a method as a standalone test case for `dotnet test`", "Runs the method on app startup", "Skips the method during compilation", "Exposes the method as an HTTP endpoint" },
             0,
             "`[Fact]` tells xUnit's test runner to execute that method as a test case and report pass/fail."),
            ("What are the three phases of a unit test?",
             new[] { "Build, Deploy, Monitor", "Create, Update, Delete", "Parse, Compile, Run", "Arrange, Act, Assert" },
             3,
             "Arrange sets up test inputs, Act executes the behavior under test, and Assert verifies the expected outcome or exception."),
        });

        // ── Module 5: EF Core + PostgreSQL ────────────────────────────────────
        var mod5 = AddModule(db, curriculum.Id, "EF Core + PostgreSQL", 6, isFree: false);

        var m5l1 = AddLesson(db, mod5.Id,
            "Infrastructure and DbContext",
            "Create the data layer and connect to a real PostgreSQL database.",
            """
# EF Core + PostgreSQL

Your domain entities exist in memory. Every time the program restarts, all data is lost.

**Entity Framework Core** (EF Core) is .NET's ORM — it maps your C# classes to database tables and handles SQL generation. You write C#, EF Core generates the SQL.

**PostgreSQL** is the database. It is open source, battle-tested, and free.

You are going to:
1. Run PostgreSQL locally with Docker
2. Create the Infrastructure project
3. Configure EF Core to map your entities
4. Run a migration to create the tables
""",
            1);

        AddStep(db, m5l1.Id,
            "Start PostgreSQL with Docker",
            """
## Run Postgres locally

You need Docker installed. If you don't have it: [docker.com/get-started](https://docker.com/get-started).

Run this command:

```bash
docker run -d \
  --name evently-db \
  -e POSTGRES_DB=evently \
  -e POSTGRES_USER=evently \
  -e POSTGRES_PASSWORD=evently \
  -p 5432:5432 \
  postgres:16-alpine
```

Verify it's running:

```bash
docker ps
```

You should see `evently-db` in the list with status `Up`.

> **Why Docker?** It runs Postgres in an isolated container — no installation, no conflicts with other software. Stop it with `docker stop evently-db`, start it again with `docker start evently-db`.
""",
            1,
            requiresVerification: true,
            tip: "postgres:16-alpine is a minimal Postgres image — fast to download, small footprint",
            checks: new[] {
                Check(VerificationCheckType.CommandSucceeds, """{"command":"docker inspect -f \"{{.State.Running}}\" evently-db"}""")
            });

        AddStep(db, m5l1.Id,
            "Create Evently.Infrastructure",
            """
## Create the Infrastructure project

```bash
cd src
dotnet new classlib -n Evently.Infrastructure
cd Evently.Infrastructure
rm Class1.cs
mkdir -p Persistence/EntityConfigurations
mkdir -p Persistence/Migrations

dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add reference ../Evently.Domain/Evently.Domain.csproj
cd ../..
```

Project structure:

```
src/Evently.Infrastructure/
  Persistence/
    EntityConfigurations/
    Migrations/
    AppDbContext.cs
  Evently.Infrastructure.csproj
```
""",
            2,
            requiresVerification: true,
            tip: "Microsoft.EntityFrameworkCore.Design is a build-time package — it enables the dotnet ef CLI tools",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Infrastructure/Evently.Infrastructure.csproj"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Infrastructure"}""")
            });

        AddStep(db, m5l1.Id,
            "Create AppDbContext",
            """
## The DbContext

Create `src/Evently.Infrastructure/Persistence/AppDbContext.cs`:

```csharp
using Evently.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Evently.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Registration> Registrations => Set<Registration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
```

**What is a DbContext?**
- It is your gateway to the database
- Each `DbSet<T>` represents a table
- `OnModelCreating` is where you configure the schema

**Primary constructor syntax** (`(DbContextOptions<AppDbContext> options)`) is C# 12 — it eliminates boilerplate constructor code.
""",
            3,
            requiresVerification: true,
            tip: "ApplyConfigurationsFromAssembly scans for all IEntityTypeConfiguration<T> implementations automatically",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Infrastructure/Persistence/AppDbContext.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Infrastructure/Persistence/AppDbContext.cs","pattern":"DbSet<Event>"}""")
            });

        AddStep(db, m5l1.Id,
            "Run the first migration",
            """
## Create the database schema

First, add a reference from `Evently.Api` to `Evently.Infrastructure`:

```bash
dotnet add src/Evently.Api reference src/Evently.Infrastructure
```

Create `src/Evently.Infrastructure/Persistence/AppDbContextFactory.cs` so the `dotnet ef` CLI knows how to connect at design time:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Evently.Infrastructure.Persistence;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var conn = Environment.GetEnvironmentVariable("EVENTLY_DB")
            ?? throw new InvalidOperationException("Set the EVENTLY_DB environment variable first.");
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(conn).Options;
        return new AppDbContext(options);
    }
}
```

> **Why a factory?** When you run `dotnet ef migrations add`, the CLI runs *without* starting your web app. `IDesignTimeDbContextFactory<AppDbContext>` tells EF Core how to construct your `AppDbContext` at design time just to inspect your tables.

Set `EVENTLY_DB` and run the migration:

```bash
# macOS / Linux / Git Bash
export EVENTLY_DB="Host=localhost;Port=5432;Database=evently;Username=evently;Password=evently"

# Windows PowerShell
$env:EVENTLY_DB="Host=localhost;Port=5432;Database=evently;Username=evently;Password=evently"

dotnet ef migrations add InitialSchema \
  --project src/Evently.Infrastructure \
  --startup-project src/Evently.Api \
  --output-dir Persistence/Migrations
```

> **What just happened?** EF Core inspected your DbContext and entities, then generated C# code that creates the matching database tables. The migration file lives in `Persistence/Migrations/`.

Apply it to the database:

```bash
dotnet ef database update \
  --project src/Evently.Infrastructure \
  --startup-project src/Evently.Api
```

The tables now exist in Postgres.
""",
            4,
            requiresVerification: true,
            tip: "Always commit migration files — they are part of your codebase, not generated output",
            suggestedCommitMessage: "chore(infra): add Infrastructure project with EF Core and initial migration",
            commitMessagePattern: @"^chore\(infra\):",
            commitMessageExplanation: "chore = setup work. infra = scope. The infrastructure layer is scaffolding, not a feature.",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Infrastructure/Persistence/Migrations/AppDbContextModelSnapshot.cs"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Infrastructure"}""")
            });

        AddQuiz(db, m5l1.Id, new[]
        {
            ("What does `dotnet ef migrations add` do?",
             new[] { "Applies pending migrations to the database", "Generates C# code describing the schema changes needed", "Creates the database", "Installs EF Core" },
             1,
             "Migrations add generates a C# file that describes how to change the database schema to match your current model. `database update` then applies those changes."),
            ("Why should migration files be committed to source control?",
             new[] { "They are too large to regenerate", "They define the database schema history and other developers need them to set up their local databases", "EF Core requires them in source control", "They contain database credentials" },
             1,
             "Migration files are your database changelog. Any developer cloning the repo runs `dotnet ef database update` and gets an identical database. Without committed migrations, every developer would need to manually recreate the schema."),
        });

        var m5l2 = AddLesson(db, mod5.Id,
            "Entity Configurations & Fast Queries",
            "Keep schema rules clean with IEntityTypeConfiguration and speed up reads with AsNoTracking.",
            """
# Entity Configurations & Fast Queries

Putting all table constraints inside `AppDbContext.OnModelCreating` gets messy fast. EF Core lets you put each entity's schema rules into its own **`IEntityTypeConfiguration<T>`** class — one file per table.

For read-only queries, adding **`.AsNoTracking()`** tells EF Core not to track objects for changes, making reads faster and using less memory.
""",
            2);

        AddStep(db, m5l2.Id,
            "Add EventConfiguration",
            """
## Separate schema rules per entity

Create `src/Evently.Infrastructure/Persistence/Configurations/EventConfiguration.cs`:

```csharp
using Evently.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Infrastructure.Persistence.Configurations;

public sealed class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Description).HasMaxLength(2000);
        builder.HasIndex(e => e.StartsAt);
    }
}
```

> **What does `HasIndex` do?** It creates a database index on `StartsAt` so sorting or filtering upcoming events stays fast even with millions of rows.

In `AppDbContext.OnModelCreating`, auto-load every configuration class in one line:

```csharp
modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
```
""",
            1,
            requiresVerification: true,
            tip: "One configuration class per entity keeps AppDbContext tiny even on large projects",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Infrastructure/Persistence/Configurations/EventConfiguration.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Infrastructure/Persistence/Configurations/EventConfiguration.cs","pattern":"IEntityTypeConfiguration<Event>"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Infrastructure"}""")
            });

        AddStep(db, m5l2.Id,
            "Write a read-only query with AsNoTracking",
            """
## Why `AsNoTracking()` matters

When EF Core loads an entity, it normally stores a hidden snapshot so it can detect edits when you call `SaveChangesAsync()`. For `GET` endpoints that only *read* data, that snapshot is wasted work.

Add a quick query helper in `src/Evently.Infrastructure/Persistence/EventQueries.cs`:

```csharp
using Evently.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Evently.Infrastructure.Persistence;

public sealed class EventQueries(AppDbContext db)
{
    public Task<List<Event>> GetUpcomingAsync(CancellationToken ct = default) =>
        db.Events
            .AsNoTracking()
            .Where(e => e.StartsAt >= DateTime.UtcNow)
            .OrderBy(e => e.StartsAt)
            .ToListAsync(ct);
}
```
""",
            2,
            requiresVerification: true,
            tip: "Use AsNoTracking() on read-only queries; omit it when you plan to update and save the entity",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Infrastructure/Persistence/EventQueries.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Infrastructure/Persistence/EventQueries.cs","pattern":"AsNoTracking"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Infrastructure"}""")
            });

        AddQuiz(db, m5l2.Id, new[]
        {
            ("When should you use `.AsNoTracking()` in EF Core?",
             new[] { "On read-only queries where you won't modify the returned entities", "Before every `SaveChangesAsync()` call", "Only when deleting rows", "Only during migrations" },
             0,
             "`.AsNoTracking()` skips change-tracker snapshots, reducing memory and CPU overhead for read-only queries."),
            ("Why add `builder.HasIndex(e => e.StartsAt)`?",
             new[] { "To encrypt the `StartsAt` column", "To store dates in UTC automatically", "To speed up filtering and sorting queries on `StartsAt`", "To prevent null values" },
             2,
             "Database indexes work like a book's index — Postgres can jump straight to matching rows instead of scanning the entire table."),
        });

        // ── Module 6: Application Layer + CQRS ───────────────────────────────
        var mod6 = AddModule(db, curriculum.Id, "Application Layer and CQRS", 7, isFree: false);

        var m6l1 = AddLesson(db, mod6.Id,
            "MediatR and Commands",
            "Move business logic out of endpoints into handlers.",
            """
# Application Layer and CQRS

Your endpoints currently do too much — they validate input, run business logic, and talk to the database. This is the **fat controller** problem. As the project grows, it becomes impossible to test and maintain.

**CQRS** (Command Query Responsibility Segregation) is the solution. It separates:
- **Commands** — operations that change state (`CreateEvent`, `RegisterForEvent`)
- **Queries** — operations that read state (`GetEvents`, `GetEventById`)

**MediatR** routes commands and queries to their handlers. Each handler has one job.

The result: endpoints become thin wrappers that say "here is some input, give me a result." All the logic lives in handlers that you can test independently.
""",
            1);

        AddStep(db, m6l1.Id,
            "Create Evently.Application",
            """
## Create the Application project

```bash
cd src
dotnet new classlib -n Evently.Application
cd Evently.Application
rm Class1.cs
mkdir -p Events
mkdir -p Registrations
mkdir -p Common/Behaviors

dotnet add package MediatR
dotnet add package FluentValidation
dotnet add package FluentValidation.DependencyInjectionExtensions
dotnet add reference ../Evently.Domain/Evently.Domain.csproj
cd ../..
```

Add a reference from Infrastructure to Application:

```bash
dotnet add src/Evently.Infrastructure reference src/Evently.Application
```

And from Api to Application:

```bash
dotnet add src/Evently.Api reference src/Evently.Application
```
""",
            1,
            requiresVerification: true,
            tip: "MediatR decouples the caller from the handler — the caller doesn't know which class handles its request",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Application/Evently.Application.csproj"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Application"}""")
            });

        AddStep(db, m6l1.Id,
            "Add CreateEventCommand",
            """
## Your first command

First, define `IAppDbContext` in `src/Evently.Application/Common/IAppDbContext.cs` (so Application never depends on Infrastructure directly):

```csharp
using Evently.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Evently.Application.Common;

public interface IAppDbContext
{
    DbSet<Event> Events { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

*(Have `AppDbContext` in `Evently.Infrastructure` implement `: IAppDbContext`.)*

> **What is an `interface`?** An interface (named with an `I` prefix by convention) is a *contract* that lists what methods and properties a class must provide — without saying *how*. `IAppDbContext` lets `Evently.Application` ask for `Events` without knowing whether PostgreSQL, SQLite, or an in-memory test database is behind it.

Then create `src/Evently.Application/Events/CreateEventCommand.cs`:

```csharp
using Evently.Application.Common;
using Evently.Domain.Entities;
using MediatR;

namespace Evently.Application.Events;

public record CreateEventCommand(
    string Name,
    string Description,
    DateTime StartsAt,
    int Capacity) : IRequest<Guid>;

public sealed class CreateEventCommandHandler(IAppDbContext db)
    : IRequestHandler<CreateEventCommand, Guid>
{
    public async Task<Guid> Handle(CreateEventCommand request, CancellationToken ct)
    {
        var ev = Event.Create(
            request.Name,
            request.Description,
            request.StartsAt,
            request.Capacity);

        db.Events.Add(ev);
        await db.SaveChangesAsync(ct);

        return ev.Id;
    }
}
```

**Breaking it down:**
- `record` — the command is immutable data
- `async Task<Guid>` / `await` — runs database work asynchronously so the server stays free to handle other requests while waiting on Postgres
- `CancellationToken ct` — a signal passed by ASP.NET Core so database work stops cleanly if the user cancels the request or closes the tab
- `: IRequest<Guid>` — this command returns a `Guid` (the new event's ID)
- The handler receives the command and does the work
- `AppDbContext` is injected via the constructor — the DI container provides it

> **Why records for commands?** Records are immutable and have value-based equality — two commands with the same data are equal. They are also concise. Perfect for simple data-carrying types.
""",
            2,
            requiresVerification: true,
            tip: "IRequest<T> means 'this request returns T'. IRequest (no T) means 'this request returns nothing'",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Application/Events/CreateEventCommand.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Application/Events/CreateEventCommand.cs","pattern":"IRequest"}""")
            });

        AddStep(db, m6l1.Id,
            "Add FluentValidation pipeline",
            """
## Validate before the handler runs

Create `src/Evently.Application/Common/Behaviors/ValidationBehavior.cs`:

```csharp
using FluentValidation;
using MediatR;

namespace Evently.Application.Common.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (!validators.Any())
            return await next(ct);

        var context = new ValidationContext<TRequest>(request);
        var failures = validators
            .Select(v => v.Validate(context))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count != 0)
            throw new ValidationException(failures);

        return await next(ct);
    }
}
```

Add a validator for `CreateEventCommand`:

```csharp
// src/Evently.Application/Events/CreateEventCommandValidator.cs
using FluentValidation;

namespace Evently.Application.Events;

public sealed class CreateEventCommandValidator : AbstractValidator<CreateEventCommand>
{
    public CreateEventCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.StartsAt).GreaterThan(DateTime.UtcNow);
        RuleFor(x => x.Capacity).GreaterThan(0);
    }
}
```

Build:

```bash
dotnet build src/Evently.Application
```
""",
            3,
            requiresVerification: true,
            tip: "Pipeline behaviors run before every handler — validation, logging, and transaction management all go here",
            suggestedCommitMessage: "feat(app): add Application layer with CreateEventCommand and validation pipeline",
            commitMessagePattern: @"^feat\(app\):",
            commitMessageExplanation: "feat = new functionality. app = Application layer scope.",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Application/Common/Behaviors/ValidationBehavior.cs"}"""),
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Application/Events/CreateEventCommand.cs"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Application"}""")
            });

        AddQuiz(db, m6l1.Id, new[]
        {
            ("What is the difference between a Command and a Query in CQRS?",
             new[] { "Commands are faster than queries", "Commands change state, queries read state", "Commands use SQL, queries use LINQ", "There is no difference — it is just naming" },
             1,
             "CQRS separates write operations (Commands) from read operations (Queries). Commands return minimal data (maybe an ID). Queries return data but never change anything. This separation makes intent clear and each handler simpler."),
            ("What does the ValidationBehavior do?",
             new[] { "Validates the database connection", "Runs FluentValidation validators before the command handler executes", "Validates HTTP request headers", "Checks JWT tokens" },
             1,
             "The ValidationBehavior is a MediatR pipeline behavior — it intercepts every request before the handler runs. If validation fails, it throws a ValidationException and the handler never executes."),
        });

        var m6l2 = AddLesson(db, mod6.Id,
            "Queries & Global Error Handling",
            "Build the read side of CQRS with DTOs and return clean ProblemDetails errors.",
            """
# Queries & Global Error Handling

In Module 7 Lesson 1 you wrote a **Command** (`CreateEventCommand`). Now let's build a **Query** (`GetEventsQuery`) that returns a lightweight **DTO** (Data Transfer Object) — never exposing internal database entities directly to clients.

We'll also add a global **`IExceptionHandler`** so unexpected errors return clean RFC 7807 **`ProblemDetails`** JSON instead of raw stack traces.
""",
            2);

        AddStep(db, m6l2.Id,
            "Add GetEventsQuery with a DTO",
            """
## Separate reads with a DTO

> **What is a DTO?** A simple `record` shaped specifically for API responses — you only send the fields the client actually needs.

Create `src/Evently.Application/Events/GetEventsQuery.cs`:

```csharp
using Evently.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Evently.Application.Events;

public record EventDto(Guid Id, string Name, DateTime StartsAt, int Capacity);

public record GetEventsQuery : IRequest<IReadOnlyList<EventDto>>;

public sealed class GetEventsQueryHandler(IAppDbContext db)
    : IRequestHandler<GetEventsQuery, IReadOnlyList<EventDto>>
{
    public async Task<IReadOnlyList<EventDto>> Handle(GetEventsQuery request, CancellationToken ct) =>
        await db.Events
            .AsNoTracking()
            .OrderBy(e => e.StartsAt)
            .Select(e => new EventDto(e.Id, e.Name, e.StartsAt, e.Capacity))
            .ToListAsync(ct);
}
```
""",
            1,
            requiresVerification: true,
            tip: "Projecting straight into a DTO with `.Select(...)` makes SQL fetch only the columns you need",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Application/Events/GetEventsQuery.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Application/Events/GetEventsQuery.cs","pattern":"EventDto"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Application"}""")
            });

        AddStep(db, m6l2.Id,
            "Add global ProblemDetails error handling",
            """
## Never leak stack traces to clients

Create `src/Evently.Api/GlobalExceptionHandler.cs`:

```csharp
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Evently.Api;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Validation failed"),
            _ => (StatusCodes.Status500InternalServerError, "Server error"),
        };

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails { Status = status, Title = title }, ct);
        return true;
    }
}
```

> **What is `ProblemDetails`?** An internet standard (RFC 7807) JSON format for HTTP API errors (`status`, `title`, `detail`) so every client knows what to expect.
""",
            2,
            requiresVerification: true,
            tip: "Register it in Program.cs with `builder.Services.AddExceptionHandler<GlobalExceptionHandler>()` and `app.UseExceptionHandler()`",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Api/GlobalExceptionHandler.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Api/GlobalExceptionHandler.cs","pattern":"IExceptionHandler"}""")
            });

        AddQuiz(db, m6l2.Id, new[]
        {
            ("Why return a DTO instead of your domain entity from a `GET` endpoint?",
             new[] { "DTOs cannot be serialized to JSON", "DTOs let you expose only the exact fields clients need without leaking internals", "EF Core forbids returning entities", "DTOs automatically create database indexes" },
             1,
             "DTOs decouple your public API contract from your internal domain model and help avoid over-fetching or leaking sensitive fields."),
            ("What does `ProblemDetails` standardize?",
             new[] { "JWT signing keys", "Database connection strings", "Container image tags", "Structured JSON error responses across HTTP APIs" },
             3,
             "`ProblemDetails` (RFC 7807) gives APIs a consistent error payload format (`status`, `title`, `detail`)."),
        });

        // ── Module 7: Authentication ──────────────────────────────────────────
        var mod7 = AddModule(db, curriculum.Id, "Authentication with JWT", 8, isFree: false);

        var m7l1 = AddLesson(db, mod7.Id,
            "Users and Password Hashing",
            "Add a User entity and implement secure password storage.",
            """
# Authentication with JWT

Every real application needs to know who is making a request. **Authentication** answers: who are you?

You are going to build authentication from scratch:
1. User entity with securely hashed passwords
2. Register and login commands
3. JWT (JSON Web Token) issuance
4. Middleware that validates JWTs on protected endpoints

Building it from scratch means you understand every piece — not just how to wire up a library.
""",
            1);

        AddStep(db, m7l1.Id,
            "Create the User entity",
            """
## Never store plain text passwords

If your database leaks and passwords are plain text, every user is compromised. You must hash them.

**BCrypt** is the standard for password hashing in .NET. It is deliberately slow (adjustable work factor), making brute-force attacks impractical.

Add the package:

```bash
dotnet add src/Evently.Domain package BCrypt.Net-Next
```

> **Architecture note:** In strict Clean Architecture, you'd put password hashing behind an `IPasswordHasher` interface in `Application` and implement it with BCrypt in `Infrastructure`. Keeping it in `User` here is a deliberate simplification while you learn JWT auth.

Create `src/Evently.Domain/Entities/User.cs`:

```csharp
namespace Evently.Domain.Entities;

public sealed class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public string DisplayName { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private User() { Email = string.Empty; PasswordHash = string.Empty; DisplayName = string.Empty; }

    public static User Register(string email, string plainPassword, string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(plainPassword);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        return new User
        {
            Id = Guid.NewGuid(),
            Email = email.ToLowerInvariant().Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(plainPassword),
            DisplayName = displayName,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public bool VerifyPassword(string plainPassword)
        => BCrypt.Net.BCrypt.Verify(plainPassword, PasswordHash);
}
```

> `email.ToLowerInvariant().Trim()` normalizes the email — `USER@EXAMPLE.COM` and `user@example.com` are treated as the same account.
""",
            1,
            requiresVerification: true,
            tip: "BCrypt stores the salt inside the hash — you don't need a separate salt column",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Domain/Entities/User.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Domain/Entities/User.cs","pattern":"PasswordHash"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Domain/Entities/User.cs","pattern":"BCrypt"}""")
            });

        AddStep(db, m7l1.Id,
            "Add login command and JWT issuance",
            """
## Issue a JWT on login

Add the JWT package to the API:

```bash
dotnet add src/Evently.Api package Microsoft.AspNetCore.Authentication.JwtBearer
```

Create `src/Evently.Application/Auth/LoginCommand.cs`:

```csharp
Add the EF Core and JWT packages to `Evently.Application` so the command handler compiles cleanly:

```bash
dotnet add src/Evently.Application package Microsoft.EntityFrameworkCore
dotnet add src/Evently.Application package Microsoft.Extensions.Configuration.Abstractions
dotnet add src/Evently.Application package System.IdentityModel.Tokens.Jwt
```

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Evently.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Evently.Application.Auth;

public record LoginCommand(string Email, string Password) : IRequest<string>;

public sealed class LoginCommandHandler(IAppDbContext db, IConfiguration config)
    : IRequestHandler<LoginCommand, string>
{
    public async Task<string> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email.ToLowerInvariant(), ct)
            ?? throw new UnauthorizedAccessException("Invalid credentials.");

        if (!user.VerifyPassword(request.Password))
            throw new UnauthorizedAccessException("Invalid credentials.");

        var secret = config["Jwt:Secret"]!;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            },
            expires: DateTime.UtcNow.AddDays(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

Build:

```bash
dotnet build src/Evently.Application
```
""",
            2,
            requiresVerification: true,
            tip: "JTI (JWT ID) is a unique identifier per token — useful for token revocation",
            suggestedCommitMessage: "feat(auth): add User entity, login command, and JWT issuance",
            commitMessagePattern: @"^feat\(auth\):",
            commitMessageExplanation: "feat = new functionality. auth = authentication scope.",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Application/Auth/LoginCommand.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Application/Auth/LoginCommand.cs","pattern":"JwtSecurityTokenHandler"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Application"}""")
            });

        AddStep(db, m7l1.Id,
            "Protect endpoints with JWT middleware",
            """
## Add authentication middleware

In `src/Evently.Api/Program.cs`, add JWT bearer auth:

```csharp
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var secret = builder.Configuration["Jwt:Secret"]!;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            ValidateIssuer = false,
            ValidateAudience = false,
        };
    });

builder.Services.AddAuthorization();
```

**Order matters** in the middleware pipeline — authentication must come before authorization:

```csharp
app.UseAuthentication();   // who are you?
app.UseAuthorization();    // are you allowed?
```

Protect an endpoint:

```csharp
app.MapPost("/events", async (ISender sender, CreateEventRequest req) =>
{
    var id = await sender.Send(new CreateEventCommand(req.Name, req.Description, req.StartsAt, req.Capacity));
    return Results.Created($"/events/{id}", new { id });
})
.RequireAuthorization();
```

Add `Jwt:Secret` to `appsettings.Development.json`:

```json
{
  "Jwt": {
    "Secret": "dev-secret-at-least-32-characters-long!!"
  }
}
```
""",
            3,
            requiresVerification: true,
            tip: "JWT secrets must be at least 16 bytes (128 bits) for HMAC-SHA256. Use 32+ characters.",
            suggestedCommitMessage: "feat(api): add JWT middleware and protect POST /events",
            commitMessagePattern: @"^feat\(api\):",
            commitMessageExplanation: "feat = new API behaviour (authentication).",
            checks: new[] {
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Api/Program.cs","pattern":"AddJwtBearer"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Api/Program.cs","pattern":"UseAuthentication"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Api/Program.cs","pattern":"RequireAuthorization"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Api"}""")
            });

        AddQuiz(db, m7l1.Id, new[]
        {
            ("Why should passwords be hashed and not encrypted?",
             new[] { "Encryption is slower", "Hashing is one-way — you can verify a password but never decrypt the hash back to the original", "Encryption requires a certificate", "Hashed passwords are shorter to store" },
             1,
             "Encryption is two-way — a key that encrypts can decrypt. If your encryption key leaks, all passwords leak. Hashing is one-way — you can verify a password matches a hash, but you cannot reverse the hash. BCrypt adds a random salt and work factor, making each hash unique even for identical passwords."),
            ("What must come before app.UseAuthorization() in the middleware pipeline?",
             new[] { "app.UseRouting()", "app.UseStaticFiles()", "app.UseAuthentication()", "app.UseCors()" },
             2,
             "Authentication (who are you?) must run before authorization (are you allowed?). Without knowing who the user is, the authorization middleware cannot check their permissions."),
        });

        var m7l2 = AddLesson(db, mod7.Id,
            "Roles & Authorization Policies",
            "Control *who* can create events vs who can register using JWT role claims.",
            """
# Roles & Authorization Policies

**Authentication** answers *who are you?*. **Authorization** answers *what are you allowed to do?*.

With **role-based authorization**, you add a `role` claim inside the JWT (for example, `Attendee` or `Admin`) and enforce policies on endpoints so only admins can create or delete events.
""",
            2);

        AddStep(db, m7l2.Id,
            "Define a UserRole enum",
            """
## Model user roles safely

> **Why an `enum` instead of a string?** An `enum` prevents typo bugs like `"admn"` — the compiler checks every role value at build time.

Create `src/Evently.Domain/Enums/UserRole.cs`:

```csharp
namespace Evently.Domain.Enums;

public enum UserRole
{
    Attendee = 0,
    Admin = 1
}
```
""",
            1,
            requiresVerification: true,
            tip: "Default new sign-ups to `UserRole.Attendee` (principle of least privilege)",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"src/Evently.Domain/Enums/UserRole.cs"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Domain/Enums/UserRole.cs","pattern":"Admin"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Domain"}""")
            });

        AddStep(db, m7l2.Id,
            "Add an AdminOnly authorization policy",
            """
## Protect admin-only endpoints

In `src/Evently.Api/Program.cs`, define a named policy:

```csharp
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
```

Then attach it to sensitive endpoints:

```csharp
app.MapPost("/events", CreateEvent)
    .RequireAuthorization("AdminOnly");
```

Now:
- **No token** → `401 Unauthorized`
- **Valid `Attendee` token** → `403 Forbidden`
- **Valid `Admin` token** → allowed!

> **401 vs 403:** `401 Unauthorized` means "I don't know who you are — sign in." `403 Forbidden` means "I know who you are, but you don't have permission."
""",
            2,
            requiresVerification: true,
            tip: "Remember to emit `new Claim(ClaimTypes.Role, user.Role.ToString())` inside your JWT claims",
            checks: new[] {
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Api/Program.cs","pattern":"AdminOnly"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"dotnet build src/Evently.Api"}""")
            });

        AddQuiz(db, m7l2.Id, new[]
        {
            ("What HTTP status code should be returned when a signed-in `Attendee` tries to hit an `AdminOnly` endpoint?",
             new[] { "200 OK", "401 Unauthorized", "403 Forbidden", "404 Not Found" },
             2,
             "403 Forbidden means the user is authenticated (we know who they are), but lacks permission for the requested action."),
            ("Why use an `enum` for `UserRole` instead of plain strings?",
             new[] { "Compile-time safety against typos and invalid values", "Enums encrypt roles inside the database", "Strings cannot be stored in JWT claims", "Enums automatically create admin users" },
             0,
             "An enum restricts roles to a known set of valid values checked by the compiler."),
        });

        // ── Module 8: Docker ──────────────────────────────────────────────────
        var mod8 = AddModule(db, curriculum.Id, "Docker", 9, isFree: false);

        var m8l1 = AddLesson(db, mod8.Id,
            "Containerise the API",
            "Package your API into a Docker image that runs anywhere.",
            """
# Docker

Your API runs on your machine because .NET is installed on your machine. If you deploy it somewhere else, that machine needs .NET too — the right version, the right configuration.

**Docker** solves this. It packages your app, its runtime, and all its dependencies into a **container image**. The image runs identically everywhere — your laptop, a CI server, Azure.

You are going to write a Dockerfile for the API, build it, and confirm it runs.
""",
            1);

        AddStep(db, m8l1.Id,
            "Write a multi-stage Dockerfile",
            """
## Multi-stage build

A naive Dockerfile would use the .NET SDK image (500MB+) to both compile and run the app. A **multi-stage build** uses the SDK only for compilation, then copies the output to a small runtime image (~100MB):

Create `Dockerfile` at the root of your `Evently` folder:

```dockerfile
# ── Build ─────────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/Evently.Api/Evently.Api.csproj         src/Evently.Api/
COPY src/Evently.Application/Evently.Application.csproj src/Evently.Application/
COPY src/Evently.Infrastructure/Evently.Infrastructure.csproj src/Evently.Infrastructure/
COPY src/Evently.Domain/Evently.Domain.csproj   src/Evently.Domain/
RUN dotnet restore src/Evently.Api/Evently.Api.csproj

COPY src/ src/
RUN dotnet publish src/Evently.Api/Evently.Api.csproj \
    --configuration Release \
    --output /app/publish

# ── Runtime ───────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Evently.Api.dll"]
```

Build the image:

```bash
docker build -t evently-api .
```

This takes a minute the first time (downloading base images). Subsequent builds are fast thanks to Docker's layer caching.
""",
            1,
            requiresVerification: true,
            tip: "Copy .csproj files first to cache the restore layer — rebuilds skip restore if only source files changed",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"Dockerfile"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"Dockerfile","pattern":"mcr\\.microsoft\\.com/dotnet/aspnet"}"""),
                Check(VerificationCheckType.CommandSucceeds, """{"command":"docker build -t evently-api ."}""")
            });

        AddStep(db, m8l1.Id,
            "Add docker-compose for local dev",
            """
## docker-compose

Running `docker run` with many flags is tedious. `docker-compose` defines your whole stack in YAML and starts everything with one command.

Create `docker-compose.yml` at the project root:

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
      Jwt__Secret: "dev-secret-at-least-32-characters-long!!"
    ports:
      - "8080:8080"
```

**Key points:**
- `depends_on` with `service_healthy` — the API won't start until Postgres passes the health check
- `db` in the connection string resolves to the `db` service — Docker's internal DNS
- Double underscore (`__`) maps to nested config (`ConnectionStrings:Default` in C#)

Run the full stack:

```bash
docker compose up --build
```

Visit `http://localhost:8080/events`.
""",
            2,
            requiresVerification: true,
            tip: "docker compose down removes the containers; docker compose down -v also removes volumes (deletes data)",
            suggestedCommitMessage: "chore(docker): add Dockerfile and docker-compose for local dev",
            commitMessagePattern: @"^chore\(docker\):",
            commitMessageExplanation: "chore = infrastructure setup. docker = scope.",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"docker-compose.yml"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"docker-compose.yml","pattern":"depends_on"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"docker-compose.yml","pattern":"service_healthy"}""")
            });

        AddQuiz(db, m8l1.Id, new[]
        {
            ("Why use a multi-stage Dockerfile?",
             new[] { "It makes the build faster", "It produces a smaller final image by discarding the SDK after compilation", "It allows multiple services to run", "It is required by Docker Compose" },
             1,
             "The .NET SDK is ~700MB. The ASP.NET runtime is ~200MB. A multi-stage build compiles with the SDK, then copies only the published output to the runtime image. The final image is 5x smaller."),
            ("What does `depends_on: condition: service_healthy` do in docker-compose?",
             new[] { "Starts services in alphabetical order", "Waits until the dependency passes its health check before starting the dependent service", "Restarts the service if it crashes", "Copies files from one service to another" },
             1,
             "Without a health check condition, Docker Compose starts services in order but doesn't wait for them to be ready. The API would crash on startup because Postgres isn't ready yet. The health check condition waits for `pg_isready` to succeed."),
        });

        var m8l2 = AddLesson(db, mod8.Id,
            "Dockerignore & CI with GitHub Actions",
            "Keep container builds fast and automatically build & test every Pull Request.",
            """
# Dockerignore & CI

Shipping real software means **automation**. First, a `.dockerignore` keeps `bin/`, `obj/`, and `.git/` out of your Docker build context — faster builds and no accidental secrets inside images.

Next, a **GitHub Actions CI workflow** automatically runs `dotnet build` and `dotnet test` every time you push or open a Pull Request.
""",
            2);

        AddStep(db, m8l2.Id,
            "Add a .dockerignore file",
            """
## Shrink your Docker build context

Create `.dockerignore` in the root of **`Evently`**:

```text
**/bin/
**/obj/
**/.git/
**/*.env
node_modules/
```

> **Why does this matter?** Without `.dockerignore`, Docker copies your entire `bin/`, `obj/`, and even `.env` secret files into the build context — slow *and* a security risk.
""",
            1,
            requiresVerification: true,
            tip: "Think of .dockerignore as .gitignore specifically for Docker builds",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":".dockerignore"}"""),
                Check(VerificationCheckType.FileContains, """{"path":".dockerignore","pattern":"bin"}""")
            });

        AddStep(db, m8l2.Id,
            "Create a GitHub Actions CI workflow",
            """
## Automate build & test on every push

> **What is CI (Continuous Integration)?** A robot that checks out your repo on a clean machine, builds your code, and runs every test whenever you push — catching bugs before they reach production.

Create `.github/workflows/ci.yml`:

```yaml
name: CI

on:
  push:
    branches: [main]
  pull_request:
    branches: [main]

jobs:
  build-and-test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: "10.0.x"
      - run: dotnet restore
      - run: dotnet build --no-restore --configuration Release
      - run: dotnet test --no-build --configuration Release
```

Commit and push it on a branch — then watch the green checkmark light up in your GitHub **Actions** tab!
""",
            2,
            requiresVerification: true,
            tip: "Check the Actions tab on GitHub after pushing to see CI logs live",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":".github/workflows/ci.yml"}"""),
                Check(VerificationCheckType.FileContains, """{"path":".github/workflows/ci.yml","pattern":"dotnet test"}""")
            });

        AddQuiz(db, m8l2.Id, new[]
        {
            ("Why should you add `**/*.env` to `.dockerignore`?",
             new[] { "So Docker never copies secret environment files into the image build context", "Because `.env` files break YAML syntax", "Docker requires `.env` files to be renamed", "It makes `dotnet test` run faster" },
             0,
             "Secrets should be injected at runtime via environment variables or a secret manager — never baked into Docker images."),
            ("What does CI (Continuous Integration) give you?",
             new[] { "Automatic database backups", "Free domain hosting", "A faster local SSD", "Automated builds and tests on a clean runner for every push or PR" },
             3,
             "CI catches broken builds and failing tests automatically on every commit or Pull Request before code reaches production."),
        });

        // ── Module 9: React Frontend ──────────────────────────────────────────
        var mod9 = AddModule(db, curriculum.Id, "React Frontend", 10, isFree: false);

        var m9l1 = AddLesson(db, mod9.Id,
            "React — What You Actually Need to Know",
            "The minimum React a .NET developer needs to build a working frontend.",
            """
# React — What You Actually Need to Know

> **This module teaches the minimum React needed to connect a frontend to your API.**
>
> React and TypeScript are **not** the focus of this course — .NET is. The goal is employability: most .NET backend roles expect you to understand how a React frontend consumes an API.
>
> You will not become a React developer from this module. You will understand how the two sides of a modern application talk to each other.

---

## What React is

React is a JavaScript library for building user interfaces. You write **components** — functions that return HTML-like syntax (JSX) — and React renders them in the browser.

## What you are building

A minimal frontend for Evently:
- A list of upcoming events fetched from your API
- An event detail page
- A login form that gets a JWT
- A registration button that uses the JWT

That is enough to demonstrate the full browser → API → database loop.
""",
            1);

        AddStep(db, m9l1.Id,
            "Scaffold the React app",
            """
## Create the frontend project

Vite is the modern way to scaffold React projects — fast, minimal configuration.

First, make sure **Node.js 20+** is installed:

```bash
node --version
```

*(If not installed, download the LTS version from [nodejs.org](https://nodejs.org) and restart VS Code.)*

From your `Evently` folder:

```bash
npm create vite@latest evently-web -- --template react-ts
cd evently-web
npm install
```

Your structure:

```
Evently/
  src/              ← .NET projects
  evently-web/      ← React app
    src/
      App.tsx       ← main component
      main.tsx      ← entry point
    index.html
    vite.config.ts
    package.json
```

Start the dev server:

```bash
npm run dev
```

Open `http://localhost:5173`. You should see the Vite + React starter page.

> `--template react-ts` uses TypeScript. TypeScript catches type errors at compile time — think of it as C# types for JavaScript.
""",
            1,
            requiresVerification: true,
            tip: "Keep the React app alongside the .NET code in the same repo — it simplifies deployment",
            checks: new[] {
                Check(VerificationCheckType.FileExists, """{"path":"evently-web/src/App.tsx"}"""),
                Check(VerificationCheckType.FileExists, """{"path":"evently-web/package.json"}""")
            });

        AddStep(db, m9l1.Id,
            "Configure CORS and fetch events",
            """
## Allow the browser to call your API

Browsers block requests to different origins by default (CORS policy). Your React app on `localhost:5173` trying to call your API on `localhost:8080` is blocked unless the API explicitly allows it.

In `src/Evently.Api/Program.cs`, add CORS:

```csharp
builder.Services.AddCors(options =>
    options.AddPolicy("frontend",
        p => p.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()));

// In the middleware pipeline (before MapGet etc.):
app.UseCors("frontend");
```

Now in `evently-web/src/App.tsx`, replace everything with:

```tsx
import { useEffect, useState } from 'react'

interface Event {
  id: string
  name: string
  capacity: number
}

function App() {
  const [events, setEvents] = useState<Event[]>([])

  useEffect(() => {
    fetch('http://localhost:8080/events')
      .then(res => res.json())
      .then(data => setEvents(data))
  }, [])

  return (
    <div>
      <h1>Evently</h1>
      <ul>
        {events.map(e => (
          <li key={e.id}>{e.name} — {e.capacity} seats</li>
        ))}
      </ul>
    </div>
  )
}

export default App
```

Start both the API and the React dev server and confirm you see events in the browser.

> **useEffect** runs after the component renders. The empty `[]` dependency array means "run once on mount." **useState** holds the events array and re-renders when it changes.
""",
            2,
            requiresVerification: true,
            tip: "Open browser DevTools (F12) → Network tab to see the API request and response",
            checks: new[] {
                Check(VerificationCheckType.FileContains, """{"path":"src/Evently.Api/Program.cs","pattern":"AddCors"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"evently-web/src/App.tsx","pattern":"useEffect"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"evently-web/src/App.tsx","pattern":"fetch"}""")
            });

        AddStep(db, m9l1.Id,
            "Add login and authenticated registration",
            """
## Login form and JWT storage

> **Before running these calls:** Make sure you've wired `POST /auth/login` and `POST /events/{id}/register` endpoints in `Evently.Api/Program.cs` (calling `LoginCommand` and your registration handler).

Add a login form to `App.tsx`:

```tsx
async function login(email: string, password: string) {
  const res = await fetch('http://localhost:8080/auth/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password }),
  })
  const { token } = await res.json()
  localStorage.setItem('jwt', token)
}
```

Attach the token when registering:

```tsx
async function registerForEvent(eventId: string) {
  const token = localStorage.getItem('jwt')
  await fetch(`http://localhost:8080/events/${eventId}/register`, {
    method: 'POST',
    headers: {
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
  })
}
```

> **localStorage** persists data across page reloads in the browser. It is accessible only to JavaScript on the same origin — good enough for a learning project, though production apps use more secure storage.
""",
            3,
            requiresVerification: true,
            tip: "In production, use httpOnly cookies for JWT storage to prevent XSS attacks",
            suggestedCommitMessage: "feat(web): add React frontend with event list, login, and registration",
            commitMessagePattern: @"^feat\(web\):",
            commitMessageExplanation: "feat = new feature. web = frontend scope.",
            checks: new[] {
                Check(VerificationCheckType.FileContains, """{"path":"evently-web/src/App.tsx","pattern":"localStorage"}"""),
                Check(VerificationCheckType.FileContains, """{"path":"evently-web/src/App.tsx","pattern":"Authorization"}""")
            });

        AddQuiz(db, m9l1.Id, new[]
        {
            ("What is CORS and why does it exist?",
             new[] { "A React hook for fetching data", "A browser security policy that blocks requests to different origins unless the server explicitly allows them", "A way to compress HTTP responses", "A type of authentication" },
             1,
             "CORS (Cross-Origin Resource Sharing) is a browser security feature. Without it, any malicious website could make API calls using your logged-in credentials. The server must explicitly allow cross-origin requests."),
            ("What does useEffect with an empty dependency array [] do?",
             new[] { "Runs the effect every time any state changes", "Runs the effect once after the component first renders", "Prevents the component from re-rendering", "Runs the effect before the component renders" },
             1,
             "useEffect(() => {...}, []) is equivalent to componentDidMount in class components. It runs once after the component is inserted into the DOM — perfect for initial data fetching."),
        });

        await db.SaveChangesAsync();
        logger.LogInformation("Evently curriculum seeded — {Modules} modules", 10);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Domain.Entities.Module AddModule(
        AppDbContext db, Guid curriculumId, string title, int order, bool isFree = false)
    {
        var m = Domain.Entities.Module.Create(curriculumId, title, order, isFree);
        db.Modules.Add(m);
        return m;
    }

    private static Day AddLesson(
        AppDbContext db, Guid moduleId, string title, string summary, string concept, int order)
    {
        var d = Day.Create(moduleId, title, summary, concept, order);
        db.Days.Add(d);
        return d;
    }

    private static void AddStep(
        AppDbContext db,
        Guid lessonId,
        string title,
        string body,
        int order,
        bool requiresVerification = false,
        string tip = "",
        string suggestedCommitMessage = "",
        string commitMessagePattern = "",
        string commitMessageExplanation = "",
        (VerificationCheckType type, string configJson)[]? checks = null)
    {
        var step = Step.Create(
            lessonId, title, body, order,
            requiresVerification: requiresVerification || (checks?.Length > 0),
            tip: tip,
            suggestedCommitMessage: suggestedCommitMessage,
            commitMessagePattern: commitMessagePattern,
            commitMessageExplanation: commitMessageExplanation);

        db.Steps.Add(step);

        if (checks is not null)
        {
            for (int i = 0; i < checks.Length; i++)
            {
                db.VerificationChecks.Add(
                    VerificationCheck.Create(step.Id, checks[i].type, checks[i].configJson, i + 1));
            }
        }
    }

    private static void AddQuiz(
        AppDbContext db,
        Guid lessonId,
        (string question, string[] options, int correctIndex, string explanation)[] questions)
    {
        for (int i = 0; i < questions.Length; i++)
        {
            var (q, opts, correct, explanation) = questions[i];
            db.QuizQuestions.Add(
                QuizQuestion.Create(lessonId, q, opts, correct, explanation, i + 1));
        }
    }

    private static (VerificationCheckType, string) Check(
        VerificationCheckType type, string configJson) => (type, configJson);

    private static void SetId<T>(T entity, Guid id)
    {
        typeof(T).GetProperty("Id")!.SetValue(entity, id);
    }
}
