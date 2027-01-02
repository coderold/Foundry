# Foundry.Web

Showcase website for **.NET Foundry** built with **React 19 + TypeScript + Vite**.

## Commands

```bash
cd Foundry.Web
npm install
npm run dev       # Local dev server
npm run typecheck # TypeScript check
npm run build     # Production build -> dist/
npm run preview   # Preview production build
```

## Assets

Static assets live in `Foundry.Web/public/`:
- `logo.png` — App icon & favicon
- `og-image.png` — Open Graph social preview card
- `shot-step.png` — Step narrator & local checks screenshot
- `shot-modules.png` — Module roadmap & streak bar screenshot
- `shot-quiz.png` — Quick-check quiz screenshot

## Deploying

Set the build command to `npm run build` and output directory to `dist` (root directory: `Foundry.Web`) on **Vercel**, **Cloudflare Pages**, **Netlify**, **GitHub Pages**, or **Azure Static Web Apps**.
