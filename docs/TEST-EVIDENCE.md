# Ghayl Shield verification record

[Actions](https://github.com/GhaylStack/ghayl-shield/actions) · [English procedure](en/testing.md) · [إجراءات التحقق](ar/testing.md)

This file lists the evidence required for a candidate commit. No CI outcome is asserted here. Check the run for that exact commit and record failed or skipped jobs separately.

لا يثبت وجود أوامر الاختبار نجاحها. طابق معرّف النسخة مع تشغيل GitHub Actions وأرفق النتائج الفعلية وسجّل أي إخفاق أو تخطٍّ.

| Check | Evidence to retain |
| --- | --- |
| Foundation | Pinned commit `8de49efb83121816f5842628946ce6a6096fc94b`, prepared solution and reviewed `InitialShield` migration |
| Domain | Release build, architecture report and `Shield.Tests` results |
| Persistence | Docker-backed integration report with `FullyQualifiedName~ProductBoundaryTests` and tenant isolation results |
| Browser | Chromium report and screenshots for `tests/shield/records.spec.ts`. HTTP is mocked. |
| Deployment | PostgreSQL upgrade, restart, second migration and backup restoration with synthetic records |

## Live acceptance

Submit EV-007 as the owner of AC-1. Deny self-review and have a second manager return the evidence with a reason.

قدّم المرجع EV-007 بصفتك مالك الضابط AC-1 وتحقّق من منع المراجعة الذاتية واطلب من مدير آخر إعادته بسبب واضح.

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
