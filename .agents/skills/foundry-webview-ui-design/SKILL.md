---
name: foundry-webview-ui-design
description: >-
  Design and structure the .NET Foundry VS Code sidebar webview UI (Foundry.Extensions/src/panel.ts
  and Foundry.Extensions/src/webview/App.tsx). Use when designing new screens, UI components,
  loading/empty/error states, theme styling, or webview-to-extension message contracts.
---

# Foundry VS Code Webview UI Design

The extension UI lives in a **narrow VS Code sidebar panel** (`foundry.panel`). Design for ~260–380px widths with zero horizontal page overflow.

## Theme & Design Tokens

Always use the VS Code theme CSS variables mapped in `c` in `Foundry.Extensions/src/webview/App.tsx` (never hardcode light/dark background or text hex values):
- Surfaces/layout: `c.bg`, `c.surface`, `c.border`, `c.listHover`
- Typography: `c.fg`, `c.muted`, `c.link`
- Actions/status: `c.primary`, `c.primaryFg`, `c.passed`, `c.failed`, `c.focus`
- Tinted banners: use `color-mix(in srgb, var(--vscode-...) 10-15%, transparent)` so badges work across light, dark, and high-contrast themes.

Keep global markdown/animation styles inside `getHtml()` in `Foundry.Extensions/src/panel.ts` (note the strict CSP: `default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline';`). Do not add external fonts, CDNs, or network image URLs.

## State Machine Architecture

Keep top-level navigation as a discriminated union (`type Screen = ...`) in `App.tsx`:
- Every screen explicitly carries only the data it needs (`loading`, `signed_out`, `enroll`, `modules`, `step`, `quiz`, `quiz_result`, `library`).
- Guard every async transition with all 4 UI states:
  1. **Loading**: use `<LoadingScreen label="..." />` for full-view loads and inline `<Spinner size={12} />` inside disabled buttons (`Btn` already flex-aligns icon + label). Prefer CSS `@keyframes` animations (`.foundry-spinner`) over JS timers.
  2. **Empty**: never leave dead-end screens (e.g., 0-question quizzes render a completion card with a **Next lesson →** action; empty library explains how to unlock concepts).
  3. **Error**: display actionable inline messages with `c.failed` borders and a clear retry/back path — never trap the user in an infinite spinner.
  4. **Success**: give concise visual confirmation (`c.passed`) and one obvious primary next step.

## Webview ↔ Extension Host Contract

- Webview stays pure UI: no Node APIs, no direct `fetch`, no secrets.
- Send typed intent messages via `vscode.postMessage({ command: "..." })` handled in `FoundryPanel.handleMessage`.
- Listen for result messages in `useEffect` with proper cleanup (`window.removeEventListener("message", handler)`).
- Keep stale-callback safety in mind (use refs like `onResultRef` when a listener subscribes once per lesson/step).
- Reset transient UI state (check result, copied flag, checking flag) whenever `step.id` changes.

## Layout & Usability Checks

- Single clear visual hierarchy per screen: breadcrumb/progress at top, scrollable body, clear primary CTA (`Btn variant="primary"`).
- Use `flexWrap: "wrap"` or `minWidth: 0` / `wordBreak: "break-all"` on code/commit snippets so narrow sidebars never clip buttons.
- Re-check button disabled states so users can never get stuck with a disabled primary button and no explanation.
- Maintain accessible cues (`aria-hidden="true"` on decorative spinners, `title` tooltips on icon-only buttons and step dots).
