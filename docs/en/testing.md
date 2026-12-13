# Testing

Run these checks against a single commit with Docker available for the integration fixture.

## Focused checks

```sh
dotnet build src/GhaylShield.slnx -c Release -warnaserror
dotnet test src/Tests/Shield.Tests/Shield.Tests.csproj -c Release
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~ProductBoundaryTests"
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
cd clients/dashboard
npx --no-install playwright install chromium
npm run test:e2e -- --project=chromium tests/shield/records.spec.ts
```

The final two commands run inside the dashboard directory. The Playwright suite intercepts HTTP calls. To test real persistence, run the integration suite and repeat the workflow in [the local application](quickstart.md).

From the repository root, run `node scripts/verify-shield-live.mjs` only on disposable local data. It creates a risk and control, signs in two different managers, returns EV-007 and verifies approval of EV-008 after reload. Set SHIELD_API and SHIELD_DASHBOARD to loopback origins, SHIELD_TENANT to the tenant key and SHIELD_UNIT to an active unit UUID. Set SHIELD_OWNER_EMAIL, SHIELD_OWNER_PASSWORD, SHIELD_REVIEWER_EMAIL and SHIELD_REVIEWER_PASSWORD through your local secret store. Both accounts need [unit access](product.md).

## Manual acceptance

1. Submit EV-007 as the owner of AC-1. Deny self-review and have the assigned reviewer return the evidence with a reason.
2. Sign in as another tenant. Confirm the first record cannot be read. Repeat the write without the required grant and check for denial.
3. Reload after server restart. Check Arabic RTL and English, light and dark themes, narrow screens and keyboard focus.

For evidence record the commit, run URL, test output and any skipped checks. This guide specifies commands and expected behavior. Verify outcomes in [GitHub Actions](https://github.com/GhaylStack/ghayl-shield/actions).
