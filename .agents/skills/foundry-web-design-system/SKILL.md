---
name: foundry-web-design-system
description: >-
  Design, accessibility, responsiveness, and SEO guidelines for Foundry.Web (React +
  Vite showcase site). Use when building new landing sections, components, styling,
  interactive demos, or preparing Foundry.Web for public launch.
---

# Foundry.Web Design System & Launch Guidelines

Keep `Foundry.Web/` visually unified with the `.NET Foundry` logo and the GitByBit-style sidebar UI in `Foundry.Extensions/`.

## Color Palette (CSS Variables in `src/styles.css`)

- Surfaces: `--bg` (`#0b0e17`), `--surface` (`#121726`), `--surface-2` (`#171d31`), `--border` (`#252d47`)
- Text: `--fg` (`#eef2ff`), `--muted` (`#94a3b8`)
- Accents: `--indigo` (`#6366f1`), `--indigo-soft` (`#818cf8`), `--amber` (`#f59e0b`), `--emerald` (`#10b981`), `--violet` (`#a855f7`)

Reuse these variables rather than introducing one-off hex colors. Keep accent usage purposeful (indigo for navigation/actions, amber for streaks/tips, emerald for passing/completed states).

## Layout & Responsive Rules

- Use `.container` (`min(1120px, 92%)`) and grid helpers (`.hero-grid`, `.grid-3`, `.curriculum-grid`, `.install-grid`).
- Collapse multi-column grids to a single column below `860px` with zero horizontal overflow.
- Keep copy scannable: short headline, concise lead, clear primary CTA (`.btn-primary`) paired with at most one secondary action (`.btn-secondary`).

## Accessibility & Semantics

- Maintain proper heading hierarchy (one `<h1>` in the hero, `<h2>` per section, `<h3>` inside cards).
- Add descriptive `alt` text on all content images and `aria-label` on icon-only controls or `<nav>` landmarks.
- Use native interactive elements (`<button>`, `<a>`, `<details>/<summary>`) so keyboard focus and screen readers work out of the box.
- Respect high contrast for body and muted text against dark surfaces.

## Pre-Launch SEO & Polish

- Verify `<title>`, `<meta name="description">`, favicon (`/logo.png`), and Open Graph tags (`og:title`, `og:description`, `og:image`) before advertising.
- Confirm every copy-to-clipboard command matches the latest release `.vsix` filename and works without trailing whitespace.
- Replace screenshot placeholders in `src/App.tsx` with real VS Code captures once available.
