# Verification · سجل التحقق · 2026-12-13

[Draft #2](https://github.com/GhaylStack/ghayl-shield/pull/2) · [Procedure](en/testing.md) · [خطوات التحقق](ar/testing.md) · [Open gates](../RELEASE-CHECKLIST.md)

Local Linux checks on application source [f927cbb](https://github.com/GhaylStack/ghayl-shield/commit/f927cbbb47d469c19c3886884a55bc6d59c7c6a1). The live script and handbook are tracked separately from that application commit. Earlier checks on unchanged components are identified below. Synthetic records only.

نُفّذت الفحوص محليًا على Linux ببيانات اصطناعية. لا تعني النتائج اجتياز بوابات GitHub أو الجاهزية للنشر.

## Foundation and database / المصدر وقاعدة البيانات

Initial preparation imported 2,995 files at `8de49efb83121816f5842628946ce6a6096fc94b`. Integration was repeatable. Use the first three commands only on the unprepared baseline with a sibling checkout pinned to this SHA.

~~~sh
python3 scripts/bootstrap-foundation.py ../starter
python3 scripts/integrate-product.py
python3 scripts/prepare-migrations.py
python3 scripts/validate-repository.py
python3 .github/scripts/check-product.py
~~~

.NET SDK 11.0.101. EF 11.0.0 reported a runtime version difference against 11.0.1. No pending model changes. The reviewed migration `20261213112710_InitialShield` was unchanged during subsequent endpoint and UI edits.

~~~sh
dotnet restore src/GhaylShield.slnx
dotnet build src/GhaylShield.slnx -c Release --no-restore -warnaserror
dotnet ef migrations has-pending-model-changes --no-build --project src/Host/GhaylShield.Migrations.PostgreSQL --startup-project src/Host/GhaylShield.Api --context ShieldDbContext --configuration Release
migrator=src/Host/GhaylShield.DbMigrator/bin/Release/net11.0/GhaylShield.DbMigrator.dll
dotnet "$migrator" apply
dotnet "$migrator" apply
dotnet "$migrator" list-pending
~~~

PostgreSQL 18.7 Alpine in Docker. Two applications completed with zero pending catalog migrations. A second disposable database used `apply --seed` then `seed-demo`. Development API with Valkey returned HTTP 200 Healthy at `/health/ready`.

~~~sh
docker exec shield-check pg_dump -U postgres -Fc shieldtest > rehearsal.dump
docker exec shield-check createdb -U postgres shieldrestore
docker exec -i shield-check pg_restore -U postgres -d shieldrestore --no-owner --exit-on-error < rehearsal.dump
~~~

Before and after restoration, Risks, Records, Activity and Downloads counted 1, 1, 1 and 0. A checksum across the Arabic risk title, record and activity payloads matched. No dump is committed.

نجح تطبيق الترحيلات مرتين واستعادة النسخة في قاعدة منفصلة. تطابقت أعداد الصفوف وبصمة النص العربي والسجل والحدث. لا يثبت هذا الفحص استعادة ملفات خارج قاعدة البيانات.

## Service checks / فحوص الخادم

~~~bash
for project in Architecture.Tests Shield.Tests Integration.Tests; do
  args=()
  if [ "$project" = Integration.Tests ]; then
    args=(--filter 'FullyQualifiedName~ProductBoundaryTests' --blame-hang-timeout 8min --blame-hang-dump-type none)
  fi
  dotnet test "src/Tests/$project/$project.csproj" -c Release --no-build "${args[@]}" --results-directory "$PWD/TestResults" --logger "trx;LogFileName=$project.trx" || exit 1
done
python3 .github/scripts/check-product.py --results
dotnet test src/Tests/Integration.Tests -c Release --no-build --filter 'FullyQualifiedName~SessionTenantIsolationTests|FullyQualifiedName~FileTenantIsolationTests|FullyQualifiedName~StorageFlowTests'
~~~

Release built with 0 warnings and 0 errors. TRX validation confirmed 64 architecture, 10 Shield and 4 HTTP cases passed with no skips. Coverage includes anonymous, root, read-only, impersonation, access revocation, separate tenants and units, competing decisions with one conflict, reviewer queues and paged activity. Eight session, file isolation and storage tests passed separately at 4634282 before the queue filter update.

With 21 controls and 501 events on C00, 20 sequential authorized reads measured p50 20.7 ms and p95 50.8 ms. The earlier run under concurrent work reached p95 251.1 ms. This small sample cannot establish capacity.

نجح البناء دون تحذيرات أو أخطاء. نجحت ٦٤ حالة معمارية و١٠ حالات للوحدات و٤ حالات HTTP و٨ حالات منفصلة للجلسات والملفات والتخزين. شمل الفحص تنافس قرارين وعزل الوحدات وإلغاء الصلاحيات والسجل بعد الحدث رقم ٥٠٠. قياس زمن القراءة محدود ولا يكفي لتحديد سعة الخدمة.

## Browser and dependencies / المتصفح والتبعيات

~~~sh
npm ci --ignore-scripts --no-audit --no-fund
node scripts/build-docs.mjs
for client in clients/admin clients/dashboard; do
  npm ci --prefix "$client"
  npm run build --prefix "$client"
  npm run lint --prefix "$client"
done
(cd clients/dashboard && npm run test:e2e -- --project=chromium --workers=2 tests/shield/records.spec.ts tests/organizations/organizations.spec.ts)
node scripts/verify-shield-live.mjs
dotnet package list --project src/GhaylShield.slnx --vulnerable --include-transitive --no-restore --format json
for project in . clients/dashboard clients/admin; do npm audit --prefix "$project" --json; done
~~~

Node 26.14. Both builds passed. Lint found 0 errors and 8 admin plus 12 dashboard Fast Refresh warnings. The earlier dependency checks reported zero known vulnerabilities across 65 .NET projects and all three npm audits. Lockfiles unchanged. Handbook generated 18 articles. All 490 checked local HTML resource and link paths resolved.

- Chromium with intercepted HTTP passed 18 cases including permissions, stale decisions and keyboard review. After a stale Vite process lock, the local dev server used `npm run dev -- --bypass-lock` with the port confirmed free.
- Live Kestrel and PostgreSQL used the compiled dashboard and separate accounts. Follow [local setup](en/testing.md) with disposable records only. EV-007 was returned with an Arabic reason. EV-008 was approved and five events reloaded. Subsequent real API calls verified exclusion, escaped Arabic CSV, restored applicability, task progress and completion, separate risk acceptance and renewal. All 12 layouts (Arabic and English, light and dark, 375/768/1280 px) reloaded the earlier evidence. Revoking the reviewer's test session during EV-009 produced HTTP 401. A fresh login approved it once, leaving 16 events.
- The script creates data and revokes only a session it opens for the test. It does not test natural token expiry or every role in each layout.

نجحت ١٨ حالة بمحاكاة HTTP. في المسار الحي أُعيد الدليل الأول ثم اعتُمد الثاني. تحققنا من المعالجة وقبول الخطر والتجديد وتصدير العربية وعرض السجل في ١٢ تركيبة. رفض الخادم الاعتماد بعد إلغاء الجلسة، ثم حُفظ قرار واحد بعد الدخول مجددًا. بلغ السجل ١٦ حدثًا. بقي اختبار انتهاء الصلاحية بمرور الوقت.

## Clean startup / البداية النظيفة

At f923654 a fresh Linux clone passed repository checks. `LocalResources__Lifetime=Session timeout -k 20s 360s bash run-local.sh` installed both clients and started Aspire. Mailpit became healthy. `aspire describe --format json` showed blocked resources. PostgreSQL, Valkey and RustFS image builds could not fetch Alpine 3.24 APKINDEX over TLS inside Docker. The host reached the indexes. A temporary CA mount did not resolve the failure. Aspire also reported partial development certificate trust. The timed run ended without a healthy full stack. Certificate validation stayed enabled. No native Windows runner was available.

توقفت البداية النظيفة عند تنزيل فهارس Alpine عبر TLS داخل Docker. ظل التحقق من الشهادات مفعّلًا. نجح مسار الخادم المنفصل وقاعدة البيانات، وبقي التشغيل الكامل على Linux وWindows وفحوص المنسق معلّقة. راجع [نقطة الاستئناف](../PROGRESS.md).

## Release follow-up · 2026-12-13

Application revision [e92cb90](https://github.com/GhaylStack/ghayl-shield/commit/e92cb900f7b49f7122746195f3a5aecb45a64501) on Windows. Both Python checks now read metadata and documentation explicitly as UTF-8. Ran python scripts/validate-repository.py and python .github/scripts/check-product.py without an encoding override. Both passed. git diff --check passed.

A temporary .NET 11 console harness compiled Change.cs and Rules.cs directly and passed both decision orders, including resubmission after a verified return. This did not exercise persistence, CSV or the dashboard.

Run Shield.Tests, ProductBoundaryTests and tests/shield/records.spec.ts. Confirm both deadline orders, the overdue queue and filtered CSV on PostgreSQL.

حافظنا على موعد إعادة الدليل وموعد الخطة المستقلة. يلزم تأكيد العرض والتصدير وحفظ القرارات على قاعدة حية.


## Windows laptop verification · 0ca4b5b

Existing Windows 11 Pro, SDK 11.0.101, Docker Linux 29.10.1, PostgreSQL 18.7, RustFS 1.0.7, Node 26.13.1, Playwright 1.65.2. Baseline **0ca4b5b**. Launcher preflight passed.

- Source and test selection passed with Python 3.13.16 using the default Windows encoding environment. Release solution build passed with -warnaserror. Shield.Tests 14/14, Architecture.Tests 64/64, HTTP filter FullyQualifiedName~ProductBoundaryTests 6/6. Separate session, file, health and organization HTTP filter 106/106. Counts are passed/total.
- Both web clients built. npm audit reported zero known vulnerabilities per client. The transitive NuGet scan returned no vulnerable packages across 65 projects.
- Chromium, one worker, tests/shield/records.spec.ts with mocked routes, 14 passed. The original long Windows PATH prevented command resolution. Retried with a process-local PATH and an isolated Vite port. Mocked SignalR warnings do not establish a live connection.
- Separate disposable services used random loopback ports. DbMigrator apply passed twice. pg_dump and pg_restore into another database on the same instance produced identical sorted schema/table inventories (63 tables). This checks the inventory only.
- A separate seeded run reached /health/ready HTTP 200. Chromium signed in with two independent Acme tenant administrator sessions at 360 px Arabic RTL and 1440 px English LTR, read the authenticated profile and opened /shield without horizontal overflow. On a separate empty PostgreSQL fixture, EF generated the reverse SQL and psql executed it with ON_ERROR_STOP. DbMigrator then restored the original schema, table, column name, type and nullability inventory. Result: reversed 20261213112710_InitialShield to 0 reapplied 666 columns. No operational data was downgraded. The product live script passed with endpoints mapped to the isolated stack. On a disposable Acme tenant the owner and a separately authorized reviewer exercised the 12 live layouts, a denied decision after session revocation and a successful new-session decision. The script verified 16 persisted events and two approvals.

Reproduce from the solution root using the project and filters in product.json. Use dotnet build src/GhaylShield.slnx -c Release -warnaserror -m:2, dotnet test for each project with -c Release --no-build and the indicated filters, npm run build per client and the Chromium product spec with --workers=1. The live probe ran the Release API and Vite directly with test-only PostgreSQL, Valkey, RustFS and Mailpit. No stock Aspire startup, clean OS install, production data rollback, off-host object recovery or final CI pass is inferred.
