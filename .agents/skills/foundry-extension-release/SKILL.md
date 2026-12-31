---
name: foundry-extension-release
description: >-
  Build, typecheck, package, verify, and release the .NET Foundry VS Code extension
  under extension/. Use when modifying extension TypeScript/React code, rebuilding
  dist bundles, bumping the extension version, creating or installing a .vsix package,
  or preparing a Marketplace release.
---

# .NET Foundry Extension Build & Release

Run these steps whenever changing anything under `extension/`.

## 1. Build Bundles

```bash
npm --prefix extension run build
```

This runs `esbuild` to regenerate:
- `extension/dist/extension.js` (CommonJS extension host bundle)
- `extension/dist/webview.js` (IIFE React webview bundle)

Always rebuild before packaging or committing extension changes, since `dist/` is committed to git.

## 2. Typecheck

`extension/tsconfig.json` does not set `jsx` or the `DOM` lib, so plain `tsc -p extension/tsconfig.json` fails on `src/webview/*.tsx`. Typecheck the webview TSX files explicitly:

```bash
npx --prefix extension tsc --noEmit --strict --skipLibCheck \
  --moduleResolution node --target ES2022 --module ES2022 \
  --lib ES2022,DOM --jsx react-jsx \
  extension/src/webview/App.tsx extension/src/webview/index.tsx
```

And check host-side TypeScript files if edited:

```bash
npx --prefix extension tsc --noEmit --strict --skipLibCheck \
  --moduleResolution node --target ES2022 --module commonjs \
  --lib ES2022 --esModuleInterop \
  extension/src/extension.ts extension/src/panel.ts \
  extension/src/api.ts extension/src/auth.ts extension/src/verification.ts
```

## 3. Package & Verify `.vsix`

After updating `version` in `extension/package.json` (and `extension/package-lock.json`):

```bash
npm --prefix extension run build
npx --prefix extension vsce package --out extension/dotnet-foundry-<version>.vsix
```

Verify the packaged `.vsix` actually contains the freshly built `dist/` bundle (to avoid stale `.vsix` archives built before a fix):

```bash
unzip -p extension/dotnet-foundry-<version>.vsix extension/package.json | head -n 10
```

Check a distinctive string from your change inside `extension/dist/extension.js` or `extension/dist/webview.js` inside the zip.

Install locally for testing:

```bash
code --install-extension extension/dotnet-foundry-<version>.vsix --force
```

## 4. Marketplace Publishing

`.github/workflows/publish.yml` publishes automatically when a **GitHub Release is published** (`release.types: [published]`). It runs `npm ci`, `npm run build`, and `npx vsce publish --skip-duplicate --oidc` using `VSCE_PUBLISHER=coderold67`.

Before tagging/releasing, ensure `extension/package.json` version matches the new release tag and `extension/dist/` is freshly built.
