<div align="center">

<img src="Foundry.Web/public/logo.png" alt=".NET Foundry Logo" width="96" height="96" />

# .NET Foundry

**Learn full-stack .NET development by building a real project — one step at a time, one commit at a time.**

No endless videos. No copy-pasting. Write real C# code right inside VS Code, verify each step locally, commit with Conventional Commits, and keep your streak alive.

[![Release](https://img.shields.io/badge/release-v0.3.4-6366f1?style=flat-square)](https://github.com/coderold/Foundry/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download)
[![VS Code](https://img.shields.io/badge/VS%20Code-Extension-007ACC?style=flat-square&logo=visualstudiocode&logoColor=white)](https://code.visualstudio.com/)
[![Curriculum](https://img.shields.io/badge/Modules-10%20%7C%2022%20Lessons-10b981?style=flat-square)](#curriculum)
[![License](https://img.shields.io/badge/License-MIT-f59e0b?style=flat-square)](LICENSE)

[**Download Latest `.vsix`**](https://github.com/coderold/Foundry/releases/latest) · [**Curriculum**](#curriculum) · [**Screenshots**](#screenshots) · [**Report an Issue**](https://github.com/coderold/Foundry/issues)

</div>

---

## Screenshots

<table>
  <tr>
    <td align="center" width="33%">
      <img src="Foundry.Web/public/shot-step.png" alt="Step narrator and local checks inside VS Code" width="100%" /><br />
      <sub><b>Step Narrator &amp; Local Checks</b></sub>
    </td>
    <td align="center" width="33%">
      <img src="Foundry.Web/public/shot-modules.png" alt="Module roadmap, streak bar, and Ember companion" width="100%" /><br />
      <sub><b>Module Roadmap &amp; Streak Bar</b></sub>
    </td>
    <td align="center" width="33%">
      <img src="Foundry.Web/public/shot-quiz.png" alt="Quick-check quiz inside VS Code" width="100%" /><br />
      <sub><b>Quick-Check Quiz</b></sub>
    </td>
  </tr>
</table>

---

## What you need

- [VS Code](https://code.visualstudio.com/) (`v1.90` or later)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Git](https://git-scm.com/)
- A free GitHub account

---

## Getting started

### Option A — VS Code Marketplace
1. Open Extensions in VS Code (`Ctrl+Shift+X` / `Cmd+Shift+X`)
2. Search for **.NET Foundry** and click **Install**
3. Open the anvil icon in the Activity Bar and click **Sign in with GitHub**
4. Enroll in **Evently** and start Module 1

### Option B — Manual `.vsix` install
Download `dotnet-foundry-0.3.4.vsix` from [GitHub Releases](https://github.com/coderold/Foundry/releases/latest), then run:

```bash
code --install-extension dotnet-foundry-0.3.4.vsix
```

---

## How it works

1. **Follow small, guided steps** — every new keyword and concept is explained in plain English.
2. **Click _Check my work_** — the extension verifies your files, patterns, and builds locally.
3. **Commit with confidence** — passing checks suggest a Conventional Commit message so you build the `git add → commit → push` habit.
4. **Lock it in** — pass quick-check quizzes, unlock concepts in your **Knowledge Library**, and track your progress on your **Profile**.
5. **Meet Ember** — a calm pixel companion living at the bottom of your sidebar, ready with quick tips whenever you click it.

---

## Curriculum

**10 modules · 22 lessons · 58 hands-on steps · 20 quizzes · 121 local checks** — building **Evently**, a real event booking platform from scratch:

| # | Module | Focus |
|:-:|--------|-------|
| 1 | **Before You Write Code** | Folder setup, tooling checks & Git basics |
| 2 | **C# Fundamentals** | Console template tour, types, OOP & LINQ |
| 3 | **Git Workflow** | Commits, branches, PRs & GitHub |
| 4 | **ASP.NET Core Basics** | Minimal APIs & HTTP fundamentals |
| 5 | **Clean Architecture** | Domain layer, invariants & xUnit tests |
| 6 | **EF Core + PostgreSQL** | `DbContext`, configurations & queries |
| 7 | **Application & CQRS** | MediatR, DTOs & `ProblemDetails` |
| 8 | **Authentication (JWT)** | Login, roles & authorization policies |
| 9 | **Docker & CI** | Containers & GitHub Actions pipelines |
| 10 | **React Frontend** | Connect a live UI to your API |

---

## Streaks & 3 Lives

Complete at least one verified step each day to extend your streak. You start with **3 lives** — missing a day spends one life instead of wiping your progress. If all three lives run out, your streak resets and your lives refill so you can restart anytime.

---

## Repository structure

| Folder | Description |
|--------|-------------|
| [`Foundry.Api/`](Foundry.Api/) | .NET 10 Clean Architecture backend API (EF Core + PostgreSQL) |
| [`Foundry.Extensions/`](Foundry.Extensions/) | VS Code extension (TypeScript + React sidebar webview) |
| [`Foundry.Web/`](Foundry.Web/) | Public showcase website (React 19 + TypeScript + Vite) |
| [`Foundry.Infra/`](Foundry.Infra/) | Azure infrastructure provisioning script |

---

## Author & License

Built by **Jeff Matthew Molina** · Released under the [MIT License](LICENSE).
