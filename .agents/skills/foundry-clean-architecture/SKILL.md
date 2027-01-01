---
name: foundry-clean-architecture
description: >-
  Enforce Foundry.Api Clean Architecture, DDD entity modeling, CQRS/MediatR feature
  slicing, and Strategy/DI design patterns. Use when designing new backend features,
  adding domain entities or use cases, refactoring across layers, or reviewing
  backend architecture decisions.
---

# Foundry Clean Architecture & Design Patterns

## Layer Dependency Rule

```text
Foundry.Api ──► Foundry.Application ──► Foundry.Domain
     │                                       ▲
     └──────► Foundry.Infrastructure ────────┘
```

- **`Foundry.Domain`**: pure C# business model. Zero dependencies on EF Core, ASP.NET, MediatR, or serialization.
- **`Foundry.Application`**: use cases, validation, DTOs, and abstractions (`IAppDbContext`, `IVerificationStrategy`). Depends only on `Domain`.
- **`Foundry.Infrastructure`**: EF Core `AppDbContext`, entity configurations, migrations, `CurriculumSeeder`, Hangfire jobs (`NightlyStreakJob`), external integrations.
- **`Foundry.Api`**: composition root (`Program.cs`), JWT/OAuth setup, thin Minimal API endpoints (`Endpoints/*Endpoints.cs`).

## Domain Modeling Rules

Follow the existing entity pattern (e.g., `Enrollment.cs`, `Day.cs`, `DayProgress.cs`):

- Mark entities `public sealed class`.
- Use `{ get; private set; }` on scalar properties and `private readonly List<T>` + `IReadOnlyList<T> ... => _items.AsReadOnly()` for child collections.
- Keep a `private Entity() { }` constructor for EF Core and expose a `public static Create(...)` factory method that validates invariants with `ArgumentException` / domain exceptions (`Foundry.Domain/Exceptions/`).
- Put state transitions as explicit methods on the entity (`AdvanceToStep`, `CompleteQuiz`, `MarkComplete`, `RecordActivity`) rather than mutating properties from handlers.
- Express domain queries on the owning aggregate where natural (e.g., `Day.IsComplete(completedStepIds)`).

## Application Feature Slicing (CQRS + MediatR)

Group each feature in its own folder under `Foundry.Application/<Feature>/`:
- `<Action>Command.cs` / `<Action>Query.cs` (records implementing `IRequest<TResult>`)
- `<Action>CommandHandler.cs` / `<Action>QueryHandler.cs` (`public sealed class ... : IRequestHandler<...>`)
- `<Action>CommandValidator.cs` (FluentValidation — automatically invoked by `ValidationBehavior<,>` in the MediatR pipeline)

Keep handlers focused:
- Load aggregates via `IAppDbContext`, verify ownership (`e.UserId == request.UserId`), invoke domain methods, persist via `SaveChangesAsync`.
- Avoid deep multi-collection `.Include().ThenInclude()` Cartesian explosions — use lightweight targeted projections (e.g., querying distinct `QuizQuestions.DayId`s into a `HashSet<Guid>` in `GetTimelineQueryHandler`).
- Prefer idempotent command handling where retries are likely (e.g., `CompleteTaskCommandHandler` returns success if the step is already completed).

## Extensibility Pattern: Verification Strategies

Adding a new verification check type follows the Strategy pattern:
1. Add the enum value in `Foundry.Domain.Enums.VerificationCheckType`.
2. Implement `IVerificationStrategy` in `Foundry.Application/Verification/Strategies/`.
3. Register it as a singleton in `Foundry.Application/DependencyInjection.cs` (`VerificationEngine` indexes strategies by `Type`).
4. Update `Foundry.Extensions/src/verification.ts` if the extension must collect new local inputs.

## Design Review Checklist

- Does any endpoint contain business logic or direct `AppDbContext` queries? Move it to an Application handler.
- Does `Domain` reference any NuGet/infrastructure package? Remove it.
- Are invariants enforced inside `Create(...)` / domain methods rather than only in validators?
- Are new types registered in the owning layer's `DependencyInjection.cs`?
- Is there a unit test in `Foundry.Domain.Tests` or `Foundry.Application.Tests` covering the new rule or strategy?
