# Development

Build the product in a prepared checkout and keep server rules aligned with both dashboard languages.

## Source baseline

[GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b) · `8de49efb83121816f5842628946ce6a6096fc94b`

Preparation generates the owned solution once, applies the product integration script and records the baseline in `.ghayl-foundation.json`. Work in a branch and preserve the generated source and license notices.

```sh
dotnet restore src/GhaylShield.slnx
dotnet build src/GhaylShield.slnx -c Release -warnaserror
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
```

## Make a change

1. Start with a failing example in `src/Tests/Shield.Tests`.
2. Keep tenant access and validation in the server module `Modules.Shield`. PostgreSQL enforces uniqueness of the normalized code within a tenant and unit. New records use version 0. After HTTP 409 fetch the latest version and review the intended operation before retrying.
3. Update the page, en-US and ar-OM strings together. Check keyboard navigation at phone width. `clients/dashboard/src/pages/shield.tsx`
4. Submit EV-007 as the owner of AC-1. Deny self-review and have the assigned reviewer return the evidence with a reason.

## Build this handbook

```sh
npm install --ignore-scripts
npm run docs:build
```

The first install creates the root lockfile. On a prepared checkout use npm ci --ignore-scripts with that lock. The renderer uses marked 17.0.5 and local assets. It copies Tajawal with its OFL license when present and otherwise uses a system font. Open site/index.html and check search, theme and language switching.

## Verify the product tour

The tour uses `docs/showcase` as its source. The vendor review exercise runs locally in `site/walk.js`. Run `node scripts/build-docs.mjs` from the repository root. Check both locales, switch views and themes by keyboard, test the boundaries and reset the example. Confirm that no input leaves the page. Test the connected feature separately as an authorized user. The example cannot establish server acceptance.
