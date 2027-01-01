---
name: foundry-curriculum-authoring
description: >-
  Add or update modules, lessons, steps, verification checks, and quizzes in
  Foundry.Api's Evently curriculum (CurriculumSeeder.cs). Use when editing lesson
  markdown, adding verification checks, authoring quiz questions, or handling
  lessons without quizzes.
---

# .NET Foundry Curriculum Authoring

All curriculum content is seeded from `Foundry.Api/src/Foundry.Infrastructure/Persistence/CurriculumSeeder.cs`.

## Seeder Idempotency Warning

`CurriculumSeeder.SeedAsync` starts with:

```csharp
if (await db.Curricula.AnyAsync(c => c.Id == EventlyCurriculumId))
    return;
```

Editing `CurriculumSeeder.cs` will **not** automatically update an already-seeded database. For production updates, plan a targeted migration, data patch, or reseed strategy separately.

## Verification Check Schemas

Use `Check(VerificationCheckType.<Type>, """...""")` with valid JSON matching the strategy records in `Foundry.Api/src/Foundry.Application/Verification/Strategies/`:

- **`CommandSucceeds`**:
  `{"command":"dotnet build","workingDirectory":"Evently.Console"}` (`workingDirectory` is optional; supports `${workspaceRoot}` prefix).
  - Note: only the first `CommandSucceeds` check per step is executed by `Foundry.Extensions/src/verification.ts`.
- **`FileExists`**:
  `{"path":"Evently.Console/Event.cs"}`
- **`FileContains`**:
  `{"path":"Evently.Console/Event.cs","pattern":"private set","caseInsensitive":false}` (`pattern` is a .NET regex; `caseInsensitive` defaults to `false`).
- **`PatternMatches`**:
  `{"pattern":"^feat\\(console\\):","target":"commitMessage","caseInsensitive":false}` (`target` defaults to `"commitMessage"`, or set to a relative file path).
  - If `target` is omitted or `"commitMessage"`, the step requires a real git commit before passing verification.

## Lessons Without Quizzes

Some setup lessons (e.g., `m0l1` Set Up Your Machine, `m0l2` Configure Git) do not call `AddQuiz(...)`.
- API timeline queries (`GetTimelineQueryHandler.cs`) set `HasQuiz` and mark completed quiz-less lessons as `QuizComplete = true`.
- `CompleteTaskCommandHandler.cs` calls `progress.CompleteQuiz()` when the final step of a quiz-less lesson passes.
- The extension (`App.tsx`) handles both `lesson.hasQuiz === false` and `quiz.questions.length === 0` gracefully, advancing to the next lesson without rendering `Quick check — 0 questions`.

## Validation

- Build and run API tests:
  ```bash
  dotnet build Foundry.Api/Foundry.slnx --no-restore
  dotnet test Foundry.Api/tests/Foundry.Domain.Tests --no-restore
  dotnet test Foundry.Api/tests/Foundry.Application.Tests --no-restore
  ```
- Confirm every `configJson` is valid JSON matching the strategy fields above.
- Check regex patterns escape JSON backslashes properly (prefer C# raw string literals `"""..."""`).
