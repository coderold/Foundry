---
name: foundry-web-vite-workflow
description: >-
  Develop, typecheck, build, preview, and deploy Foundry.Web (React 19 + TypeScript
  + Vite showcase website for .NET Foundry). Use when editing Foundry.Web/src, adding
  screenshots or public assets, updating install instructions or release versions, or
  preparing a static deployment.
---

# Foundry.Web (React + Vite) Workflow

`Foundry.Web/` is the public showcase site for **.NET Foundry** (download & install tutorial, 10-module Evently curriculum, screenshots, FAQ).

## Stack & Layout

- `Foundry.Web/index.html`: Vite entry HTML (page title, meta description, favicon `/logo.png`)
- `Foundry.Web/public/`: static assets served at `/` (`logo.png`, screenshots like `shot-step.png`)
- `Foundry.Web/src/main.tsx`: React 19 root mount
- `Foundry.Web/src/App.tsx`: landing page sections and interactive components (`CopyButton`, curriculum list, FAQ accordion)
- `Foundry.Web/src/styles.css`: global theme tokens, layout grid, and responsive breakpoints

## Commands

```bash
npm --prefix Foundry.Web install
npm --prefix Foundry.Web run dev       # Vite dev server
npm --prefix Foundry.Web run typecheck # tsc --noEmit
npm --prefix Foundry.Web run build     # Typecheck + production bundle -> dist/
npm --prefix Foundry.Web run preview   # Serve dist/ locally
```

Always run `npm --prefix Foundry.Web run build` after changes to confirm both TypeScript and Vite succeed.

## Keeping Content In Sync

- **Extension version**: whenever `Foundry.Extensions/package.json` bumps versions, update the `.vsix` filename and install command in `Foundry.Web/src/App.tsx`.
- **Curriculum**: keep the `MODULES` array aligned with `Foundry.Api/src/Foundry.Infrastructure/Persistence/CurriculumSeeder.cs` (10 modules).
- **Assets**: place real VS Code captures in `Foundry.Web/public/` and reference them with root-relative paths (`/shot-step.png`). Keep images compressed (`png`/optimized `webp`).
- **Links**: use `target="_blank" rel="noopener noreferrer"` on external links.

## Deployment

Deploy `Foundry.Web/` as a static site (build command: `npm run build`, output directory: `dist`) on Vercel, Cloudflare Pages, Netlify, GitHub Pages, or Azure Static Web Apps. Do not commit `Foundry.Web/node_modules/` or `Foundry.Web/dist/`.
