---
name: foundry-extension-release
description: >-
  Build, typecheck, package, verify, and release the .NET Foundry VS Code extension
  under Foundry.Extensions/. Use when modifying extension TypeScript/React code, rebuilding
  dist bundles, bumping the extension version, creating or installing a .vsix package,
  or preparing a Marketplace release.
---

# .NET Foundry Extension Build & Release

Run these steps whenever changing anything under `Foundry.Extensions/`.

## 1. Build Bundles

```bash
npm --prefix extension run build
```

This runs `esbuild` to regenerate:
- `Foundry.Extensions/dist/extension.js` (CommonJS extension host bundle)
- `Foundry.Extensions/dist/webview.js` (IIFE React webview bundle)

Always rebuild before packaging or committing extension changes, since `dist/` is committed to git.

## 2. Typecheck

`Foundry.Extensions/tsconfig.json` does not set `jsx` or the `DOM` lib, so plain `tsc -p Foundry.Extensions/tsconfig.json` fails on `src/webview/*.tsx`. Typecheck the webview TSX files explicitly:

```bash
npx --prefix extension tsc --noEmit --strict --skipLibCheck \
  --moduleResolution node --target ES2022 --module ES2022 \
  --lib ES2022,DOM --jsx react-jsx \
  Foundry.Extensions/src/webview/App.tsx Foundry.Extensions/src/webview/index.tsx
```

And check host-side TypeScript files if edited:

```bash
npx --prefix extension tsc --noEmit --strict --skipLibCheck \
  --moduleResolution node --target ES2022 --module commonjs \
  --lib ES2022 --esModuleInterop \
  Foundry.Extensions/src/extension.ts Foundry.Extensions/src/panel.ts \
  Foundry.Extensions/src/api.ts Foundry.Extensions/src/auth.ts Foundry.Extensions/src/verification.ts
```

## 3. Package & Verify `.vsix`

After updating `version` in `Foundry.Extensions/package.json` (and `Foundry.Extensions/package-lock.json`):

```bash
npm --prefix extension run build
npx --prefix extension vsce package --out Foundry.Extensions/dotnet-foundry-<version>.vsix
```

Verify the packaged `.vsix` actually contains the freshly built `dist/` bundle (to avoid stale `.vsix` archives built before a fix):

```bash
unzip -p Foundry.Extensions/dotnet-foundry-<version>.vsix extension/package.json | head -n 10
```

Check a distinctive string from your change inside `extension/dist/extension.js` or `Foundry.Extensions/dist/webview.js` inside the zip.

Install locally for testing:

```bash
code --install-extension Foundry.Extensions/dotnet-foundry-<version>.vsix --force
```

## 4. Marketplace Publishing

`.github/workflows/publish.yml` publishes automatically when a **GitHub Release is published** (`release.types: [published]`). It runs `npm ci`, `npm run build`, and `npx vsce publish --skip-duplicate --oidc` using `VSCE_PUBLISHER=coderold67`.

Before tagging/releasing, ensure `Foundry.Extensions/package.json` version matches the new release tag and `Foundry.Extensions/dist/` is freshly built.
