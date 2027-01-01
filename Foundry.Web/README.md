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

## Adding Screenshots

Drop your VS Code captures into `Foundry.Web/public/`:
- `shot-step.png`
- `shot-modules.png`
- `shot-quiz.png`

And replace the `.shot-slot` placeholders in `src/App.tsx` with `<img src="/shot-step.png" alt="..." />`.

## Deploying

Set the build command to `npm run build` and output directory to `dist` (root directory: `Foundry.Web`) on **Vercel**, **Cloudflare Pages**, **Netlify**, **GitHub Pages**, or **Azure Static Web Apps**.
