---
name: foundry-verification-debug
description: >-
  Trace and fix step verification issues across the .NET Foundry VS Code extension
  and Foundry.Api backend. Use when "Check my work" fails unexpectedly, throws git or
  directory errors, returns HTTP 422, or needs changes to verification strategies.
---

# .NET Foundry Verification Debugging

## End-to-End Flow

1. **Webview** (`Foundry.Extensions/src/webview/App.tsx`, `StepScreen`): posts `{ command: "submitTask", taskId: step.id }`.
2. **Extension host** (`Foundry.Extensions/src/panel.ts`, `handleSubmitStep`): finds the step and its `verificationChecks` from the loaded timeline, calls `runVerification(checks, workspaceRoot)`.
3. **Local runner** (`Foundry.Extensions/src/verification.ts`):
   - Checks if `workspaceRoot` is required (`filePaths.length > 0 || needsCommit`).
   - Calls `getLatestCommit(workspaceRoot)` (wrapped in `try/catch`; returns `undefined` if not a git repo or no commits).
   - For steps without a `commitMessage` `PatternMatches` check (e.g., Module 0 setup before `git init`), falls back to `commitSha: "0000000"` and `commitMessage: "setup"` so the API validator passes.
   - Reads referenced files (`FileExists`, `FileContains`, and non-`commitMessage` `PatternMatches` targets).
   - Runs the first `CommandSucceeds` check (by `order`), guarding missing `workingDirectory` subdirectories.
4. **API call** (`Foundry.Extensions/src/api.ts`, `completeStep`): `POST /api/enrollments/{enrollmentId}/steps/{stepId}/complete`.
5. **Backend** (`Foundry.Api/src/Foundry.Api/Endpoints/TaskEndpoints.cs` → `CompleteTaskCommandHandler.cs` → `VerificationEngine.cs`):
   - `CompleteTaskCommandValidator` requires `CommitSha` matching `^[0-9a-f]{7,40}$` and non-empty `CommitMessage`.
   - `VerificationEngine` executes checks in `Order` and stops at the first failure.
   - Strategies live in `Foundry.Api/src/Foundry.Application/Verification/Strategies/`.

## Common Pitfalls

- **`✗ fatal: not a git repository (or any of the parent directories): .git`** (without a `` `git status` failed with exit code 128. `` prefix):
  - Usually means the user is running an old extension build (`0.2.0` or stale `0.3.0.vsix`) built before commit `c148f72`, where `runVerification` called `simpleGit(workspaceRoot).log({ maxCount: 1 })` without `try/catch`.
  - Confirm the installed version and verify `Foundry.Extensions/dist/extension.js` has only one `.log({maxCount:1})` call inside `try/catch`.
- **Missing `workingDirectory` error**:
  - `verification.ts` resolves `config.workingDirectory` relative to `workspaceRoot` (or `os.homedir()`), also accepting when `path.basename(workspaceRoot) === subDir`. If missing, it fails early with a directory-not-found message.
- **HTTP `422` showing raw JSON**:
  - `TaskEndpoints.cs` returns `Results.UnprocessableEntity(result)` when `result.Passed == false`, while `request()` in `Foundry.Extensions/src/api.ts` throws `${response.status}: ${text}` for any non-2xx response. If you improve error display, parse `failureMessage` from the JSON response.
- **Only the first `CommandSucceeds` check runs locally**:
  - `verification.ts` picks `.sort((a, b) => a.order - b.order).find(c => c.type === "CommandSucceeds")`. Avoid putting multiple `CommandSucceeds` checks on one step unless the runner is updated to run all of them.

## Validation

- Rebuild extension bundles (`npm --prefix extension run build`) and run strict webview/host typechecks.
- Run API unit tests: `dotnet test Foundry.Api/tests/Foundry.Application.Tests --no-restore`.
