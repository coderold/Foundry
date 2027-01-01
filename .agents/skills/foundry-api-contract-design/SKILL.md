---
name: foundry-api-contract-design
description: >-
  Design backwards-compatible REST endpoints, DTOs, auth boundaries, and error
  contracts between Foundry.Api and the VS Code extension. Use when adding or
  changing API endpoints, request/response records, status codes, or extension
  HTTP client calls in Foundry.Extensions/src/api.ts.
---

# Foundry API Contract & Compatibility Design

The API deploys independently (Azure Web App via CI/CD) from the VS Code extension (Marketplace releases). Always assume **older extensions may call a newer API**, and **newer extensions may call an older API** during rollouts.

## Endpoint Conventions

Place Minimal API route groups in `Foundry.Api/src/Foundry.Api/Endpoints/<Resource>Endpoints.cs` with `Map<Resource>Endpoints(this IEndpointRouteBuilder app)` and register them in `Program.cs`.

- Route shape: `/api/<resource>` or nested enrollment routes like `/api/enrollments/{enrollmentId:guid}/lessons/{lessonId:guid}/quiz`.
- Protect learner endpoints with `.RequireAuthorization()` and always add `.WithName(...)`, `.WithTags(...)`, and `.WithSummary(...)` for Swagger/OpenAPI.
- Derive identity from `ClaimsPrincipal` (`ClaimTypes.NameIdentifier`), never from a request body field:
  ```csharp
  if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
      return Results.Unauthorized();
  ```
- Pass explicit request DTO records (`CompleteTaskRequest`, etc.) rather than binding MediatR commands directly, so callers can never spoof `UserId` or route IDs.

## Backwards-Compatible DTO Evolution

- **Additive changes only**: add new fields at the end of response records with safe defaults (e.g., `bool HasQuiz = true` on `TimelineDayDto`).
- **Extension TypeScript mirrors**: mark newly added fields optional (`hasQuiz?: boolean`) in `Foundry.Extensions/src/api.ts` and handle `undefined` explicitly (e.g., `lesson.hasQuiz !== false`).
- **Never rename or remove** existing JSON fields without a versioned endpoint or coordinated deprecation.
- Keep `camelCase` JSON property names aligned between ASP.NET Core defaults and `Foundry.Extensions/src/api.ts` interfaces.

## Error & Status Code Contract

| Condition | HTTP Status | Extension expectation |
| --- | --- | --- |
| Missing/invalid JWT | `401 Unauthorized` | Re-prompt sign-in |
| Validation failure (`ValidationException`) | `400 ValidationProblem` | Field-grouped errors |
| Verification check failed | `422 UnprocessableEntity` | Body contains `CompleteTaskResult` (`passed`, `failureMessage`) |
| Missing/unowned resource (`InvalidOperationException`) | `404 NotFound` | `{ error: string }` |

Note: `request()` in `Foundry.Extensions/src/api.ts` currently throws `${status}: ${text}` for non-2xx responses. When introducing new `422` or `400` flows, ensure the extension extracts user-facing messages instead of showing raw JSON.

## Authorization & Trust Boundary

- Extension runs local checks (files, commands, git SHA) and sends evidence (`commandExitCode`, `commandOutput`, `fileContents`, `commitSha`, `commitMessage`).
- The API remains authoritative for validating check results, recording completions, updating streaks, awarding quiz passes, and unlocking library entries.
- Always scope queries by both `request.EnrollmentId` and `request.UserId` in handlers.
