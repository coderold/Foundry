# Foundry.Web

Static showcase website for **.NET Foundry** — download/install tutorial, 10-module curriculum overview, screenshot showcase slots, and FAQ.

## Preview locally

Open `Foundry.Web/index.html` directly in a browser, or run a local static server:

```bash
python3 -m http.server 8000 --directory Foundry.Web
```

Then visit `http://localhost:8000`.

## Adding Screenshots

Drop your VS Code captures into `Foundry.Web/assets/`:
- `shot-step.png`
- `shot-modules.png`
- `shot-quiz.png`

And replace the `.shot-slot` placeholders in `index.html` with `<img>` tags.

## Deploying

This folder has no build step and can be deployed directly to **GitHub Pages**, **Cloudflare Pages**, **Vercel**, **Netlify**, or **Azure Static Web Apps** (set output directory to `Foundry.Web`).
