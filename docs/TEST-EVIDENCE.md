# Verification · سجل التحقق · 2026-12-13–14

## Operator-controlled evidence

Runtime source 6ae954b. Dashboard 83d1180 with the bilingual digest label correction in 2b03d11. Test-only analyzer correction 9bae555. The first dependency build started before Assurance.cs existed and omitted the new file from its compile list. A fresh targeted build included it. Two local test helpers now use static declarations to satisfy S9415. No rules or warning levels changed.

Windows, 2026-12-14. Built affected projects sequentially using Release, --no-restore, -m:2 and -warnaserror. Published both local review hosts framework-dependent using --no-build. Both hosts, module and contracts carried 1.1.0+6ae954bfb700671cb735076df28c814882b6bc7e. Published assembly hashes matched the build outputs. Published settings matched the checked-in settings. No database migration was required.

- Architecture.Tests passed 64/64, TRX 35244b0e-db5b-44e9-8b72-591dca4a69b1. No .NET tests were skipped in the three selected suites.
- Shield.Tests 18/18, TRX 480d9860-3980-4dbc-a5c6-0b8c8e6bcd36. Unit checks rejected unauthorized, expired, replayed, malformed, oversized and mismatched evidence, duplicate fields, ambiguous provider metadata, expired vendor clearance and self-review.
- Integration.Tests with `--filter FullyQualifiedName~ProductBoundaryTests` passed 9/9 against disposable PostgreSQL and RustFS, TRX 068fa71f-d8aa-4123-8955-302f5fc4c723. AuthorizedImportVendorAndLicensedMapStayScopedAndAudited confirmed explicit license attestation, mapping deduplication, vendor review routing, source authorization, report digest after reload, event retention after revocation and mapping removal, report omission from CSV, cross-unit denial and live reviewer-grant withdrawal.
- Dashboard `npm run build` passed. Focused ESLint passed after localizing the digest label. Chromium `tests/shield --workers=1` on the built Vite preview at port 19350 passed 23/23 with mocked HTTP. Four new cases exercised Arabic and English owner and reviewer views at 375 px, file validation, encoded payload and license confirmation. The PostgreSQL checks used real requests separately.
- `node scripts/build-docs.mjs`, `python scripts/validate-repository.py` and `python .github/scripts/check-product.py` passed. Both catalogs indexed nine articles and both root pages included the new file-import section in search.

نجحت اختبارات ربط المتطلبات وتقييم المورّد واستيراد نتائج الفحص، بما فيها منع الوصول من وحدة أخرى وسحب صلاحية المراجع. اقتصر الاتصال على بيئة الاختبار المحلية.

The [English guide](en/product.md) and [Arabic guide](ar/product.md) describe license references, vendor review and a file connector for check results. The checks use only synthetic identifiers. No commercial standard, vendor account or external delivery was used. License verification and source authenticity remain the operator’s responsibility. A SHA-256 comparison verifies byte identity against a retained export. The import does not contact a provider or authenticate a third-party signature.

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

## Windows acceptance · 2026-12-13 · 4a4c001

[Acceptance register](ACCEPTANCE.md) · [Application source](https://github.com/GhaylStack/ghayl-shield/commit/4a4c0013e97dac1b0c5b294a43a2b15efae66496)

Run from the private Windows checkout with DOTNET_PROCESSOR_COUNT=2. The first Release build rejected FormattableString in two new CSV assertions (S6618). Commit 4a4c001 uses invariant string creation. No analyzer settings changed.

```powershell
python scripts/validate-repository.py
python .github/scripts/check-product.py
dotnet build src/GhaylShield.slnx -c Release -warnaserror -m:2
dotnet test src/Tests/Shield.Tests/Shield.Tests.csproj -c Release --no-build -m:2
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release --no-build -m:2
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --no-build -m:2 --filter 'FullyQualifiedName~ProductBoundaryTests|FullyQualifiedName~TenantHeaderOverrideTests|FullyQualifiedName~PermissionCacheInvalidationTests'
npm run build --prefix clients/dashboard
npm run test:e2e --prefix clients/dashboard -- --project=chromium --workers=1 tests/shield/records.spec.ts
node --use-system-ca scripts/verify-shield-live.mjs
```

Both Python repository checks passed. The dashboard build and 15/15 mocked Chromium checks passed in a single-worker run (55.4 seconds). Client source was unchanged from 630f784. A temporary copy of the Playwright config set Vite and the base URL to localhost port 16725 with strict port binding. A mixed-scope manager may view two units and choose just one for creation. The checks exercised keyboard conflict alerts at 375, 768 and 1280 px, Arabic RTL and English LTR in both themes. Mocked SignalR negotiation warnings are outside the assertions.

### Local fixture

For the separate live run, use synthetic accounts only. Start the Release API on loopback port 16724 and the dashboard on 16725. Use a fresh PostgreSQL 18.7 Alpine database named qa with Valkey, RustFS and Mailpit. Run DbMigrator apply --seed and seed-demo. Provide the loopback origins and variables in [testing](en/testing.md). Give a different manager both View and Manage, and a reader View only, in the same active unit and their roles. Set SHIELD_MANAGER_EMAIL, SHIELD_MANAGER_PASSWORD, SHIELD_READER_EMAIL and SHIELD_READER_PASSWORD in the test process only.

To exercise timed expiry, set SHIELD_DISPOSABLE_POSTGRES to the full container ID of the disposable QA database named gh-qa-shield- followed by ten lowercase hexadecimal characters. The script limits this check to the Acme tenant. It shortens one fresh review session to six seconds in the fixture, confirms a protected read before expiry, waits 7.1 seconds on the real clock and attempts a decision. The separate revocation scenario uses the sessions endpoint. No application lifetime settings, server clock or token validation rules change. This rehearsal does not wait the default seven days.

### Results

The Release rebuild with --no-restore passed (65 solution projects, zero warnings and errors). TRX recorded 15/15 Shield unit checks and 64/64 architecture checks. The new unit check traces approval back to submission 2 even when 22 intervening progress notes have pushed that submission off the latest page. Older records retain their original activity. No historical evidence links or previously overwritten deadlines were invented.

Live run on 4a4c001, 18:19–18:21 Muscat. Both seed steps passed. Readiness returned 200, and the login smoke succeeded in Arabic and English. Four user identities ran in separate browser contexts. An unassigned manager (422) and a reader (403) could view the record but could neither see nor execute approval. An English owner submitted EV-007, an Arabic reviewer returned it with a reason, then approved EV-008. A filtered, audited CSV escaped a formula-like Arabic reason and quotes and omitted the reference. The owner and reviewer restored applicability, completed and verified a plan, requested and accepted an exception, and renewed the review. At 14 events the browser expanded history by keyboard, checked direction, LTR code isolation, order, theme and horizontal fit in all 12 culture, width and theme combinations.

The revoked session failed to approve EV-009 (401). A fresh session approved it once. The next review reached submission 18 (EV-010). After the shortened lifetime elapsed, both approval and refresh returned 401. The record remained pending. A fresh sign-in produced one approval for revision 18 and a total of 19 events. All disposable live containers were stopped. These checks cover Chromium and a local seeded stack. Screen readers, physical devices, clean host installation, sustained target load, production recovery and hosted CI remain separate release gates.

### PostgreSQL HTTP evidence

TRX identifiers on the local Windows runner

- Shield.Tests · a54a653c-36f1-454d-99f3-f22960b8370b · 15/15.
- Architecture.Tests · 5300cb3e-c063-4d9f-8982-146ed62c731e · 64/64.
- Integration.Tests · 2f1cd7e5-c223-4b6a-bc99-26edb9c5c602 · 21/21 in 117 seconds, comprising eight Shield cases, eight tenant-header cases and five permission-cache cases. Zero skips in all three suites. The shared change in 7cdfcc7 was included.

| Test | Observed assertions |
|---|---|
| AnonymousCannotReadOrWrite, ViewOnlyAndImpersonatedManagersCannotMutate | Anonymous 401, reader write 403, impersonated write and export 403. |
| TenantAndRoleBoundariesPersistAcrossRequests | Root denied. Same code isolated across tenants. Competing approval and return yielded one 200 and one 409. One decision persisted. |
| ReassignmentAndLinkedRiskStayWithinUnit | View-only and writable unit flags differed for one manager. Cross-unit write denied. Two controls shared one risk inside the unit. Reassignment reopened review. Unrelated manager, old owner and invalid reference rejected. |
| ScopedQueueHistoryAndRevocation | One overdue record on page two of 21, none due today counted. Approval cleared it. Activity 501 retained the first page. Revocation removed access to CSV data, history and writes. |
| ReturnReplayExpiryAndReportAudit | One return after retry. Reasons survived restored applicability. PostgreSQL contained one download audit for the actor, filter and row count. A synthetic risk projection dated to today appeared once for its owner after approval, including CSV. A fresh acceptance cleared the queue. The fixture advanced this risk date directly, independently of the timed identity session test. |
| ReturnAndPlanKeepSeparateDeadlinesThroughBothCompletionOrders | Both cases passed. The report carried plan and return dates and the reason. Verification before approval retained the pending correction. Approval first preserved the independent plan until verification. Decision events linked the original and revised submissions correctly. |

نجحت حالات المنتج الثماني وفحوص عزل المستأجرين وصلاحيات الأدوار. بعد انتهاء الجلسة رُفض القرار وتجديد الرمز ثم سُجّل اعتماد واحد بجلسة جديدة. تبقى اختبارات الأجهزة وقارئات الشاشة وبيئة النشر منفصلة.

## Populated recovery rehearsal · acfeecf

On 542ef27, the reviewer sees the expired request date while decline is still available. Temporary acceptance remains unavailable at the cutoff. Dashboard build and lint passed (0 errors, 12 Fast Refresh warnings). The one-worker Chromium run passed 17/17 mocked cases including both languages at the Muscat date boundary. The earlier live run and API results apply to 4a4c001.

Used isolated Windows Release binaries, PostgreSQL 18.7, Valkey and RustFS with synthetic data. Signed in, finalized a private file, checked its downloaded SHA-256 and denied metadata and download to another tenant. Stopped the writer, captured the database with pg_dump -Fc and read the object inventory. Restored the dump to a populated rehearsal copy before executing reverse SQL only on that copy. The reverse migration from 20261213112710_InitialShield to 0 changed or removed shield.Activity, shield.Downloads, shield.Records, shield.Risks.

Used pg_restore --exit-on-error with a fresh empty target and a separate object store. Compared deterministic row SHA-256 values for all 75 application and infrastructure tables, 1475 rows including 627 audit entries. Manifest SHA-256 was 2038d3f557451dbc01c4ae6aa816807193a9ec4661b0f2557210a7d00bc37bf3. All 1 object digests matched. Reapplied migrations and restarted with fresh Valkey. Owner read and digest passed again, both cross-tenant access attempts were denied. Stopping the restored database yielded 503 on readiness and 200 on liveness. The source snapshot was unchanged.

For rollback, suspend writes and jobs. Preserve the failed state and reconcile subsequent writes before reopening. Restore the matching binaries, databases and object versions to a fresh environment and compare row digests, audit history and permission checks. Do not run destructive reverse SQL on operational data. An independent recovery host is still required.

## Theme lifetime review · 746d435

Rapid navigation in the related Flow application exposed two tenant-theme HTTP 500 responses while a pooled connection was still opening. Inspection found that the shared theme loader held a request-scoped context. A cache fill can continue after the initiating request disconnects. Tenant and default theme lookups now resolve an independent context per fill. Tenant-store queries without cancellation support finish before their scope is disposed. Cancellation is observed on both sides of that await.

At 746d435cfdf584d327c4e73d9be4aca611163a7e, dotnet build -c Release --no-restore -warnaserror -m:2 produced zero warnings and errors. The API binary contained the tested revision. Release test counts were Shield.Tests 15 · Architecture.Tests 64 · Integration.Tests 36. Parsed the TRX files and required all selected tests to pass. HTTP and integration selection by class was TenantThemeTests 12, PermissionCacheInvalidationTests 5, ProductBoundaryTests 8, SessionTenantIsolationTests 2, TenantThemeCacheTests 1, TenantHeaderOverrideTests 8. SharedThemeFillCompletesAfterRequestScopeDisposal delays both factories until the request has been disposed, then checks that both complete. Existing invalidation and tenant-header checks ran in the same selection.

Reproduction filter for Integration.Tests with dotnet test -c Release --no-build

    --filter "FullyQualifiedName~ProductBoundaryTests|FullyQualifiedName~TenantThemeCacheTests|FullyQualifiedName~TenantThemeTests|FullyQualifiedName~TenantHeaderOverrideTests|FullyQualifiedName~PermissionCacheInvalidationTests|FullyQualifiedName~SessionTenantIsolationTests"

These results supersede prior checks for this cache path only. They do not replace clean-system installation, independent-host recovery, assistive technology or required hosted checks.

## Button contrast and focus at 4f1d830

The default button inherited bright preset fills and a translucent focus ring. The shared component now limits background lightness and chroma while retaining the hue, uses white text and offsets the solid foreground outline by 3 px. This includes the admin signal alias.

Both clients built with npm run build. Both lint processes exited 0. The existing Fast Refresh warnings remain (dashboard 12, admin 8). With production CSS and classes read from the actual Button component, a Chromium keyboard fixture used Tab and checked focus-visible with a solid 3 px outline and 3 px gap on a card. Covered 6 dashboard accents in both themes and 7 admin accents in both themes for the default and signal variants. All 40 states passed. Minimum computed text contrast 5.78 to 1, modeled at 1.05 hover brightness 5.35 to 1 and focus outline against card 15.67 to 1. This focused fixture complements connected browser evidence. It does not certify every screen, custom palette or assistive technology.

## Corrective action queue · 2026-12-14

The control-linked tasks in the existing [competitor review](research/competitors.md) informed this change. The old overdue filter combines evidence reviews, risk acceptance and actions. On /shield, the corrective action deadline selector narrows the authorized controls by their earliest unresolved plan or evidence return deadline. Use remediation=active for all open actions, remediation=late for dates before today, and remediation=week for today through day six inclusive in Muscat. An overdue review can coexist with a future corrective action. Existing filters intersect with the new selector. Lists and audited CSV use the same deadline, control ID and unit ordering. Without the selector, the original code and unit order remains.

- Source 9a0579a. Dashboard npm run build passed. Focused ESLint passed on src/pages/shield.tsx and tests/shield/records.spec.ts. The initial sandbox Playwright launch lacked a browser cache. Retried with installed Chromium, one worker, production Vite preview on port 19261, tests/shield/records.spec.ts. All 19 mocked tests passed in 50.3 seconds. The new English and Arabic checks at 375 px applied and cleared filters, changed pages, and verified the CSV request preserved risk and action filters without a page number.
- dotnet test src/Tests/Shield.Tests/Shield.Tests.csproj --no-restore -c Release -m:2 -warnaserror passed 16/16 on the working source during the commit. The in-memory query case checks scoped records, a review-only deadline, yesterday, today, days six and seven, invalid input, default order and the page-two boundary.

في صفحة شيلد يمكن فرز الإجراءات المفتوحة حسب أقرب موعد لخطة المعالجة أو إعادة الدليل، وعرض المتأخر منها أو المستحق اليوم وخلال الأيام الستة المقبلة بتوقيت مسقط. يتبع التصدير المرشحات نفسها عبر الصفحات.

### Focused PostgreSQL run

On the committed backend 9a0579a58a494ff03862a87f6be485d987b3263f, Integration.Tests passed 3/3, no skips, 40 seconds. Local TRX 7a259b93-4e9d-4823-9931-0c1dacd8dafe. The filter was FullyQualifiedName~ProductBoundaryTests.ReturnAndPlanKeepSeparateDeadlinesThroughBothCompletionOrders|FullyQualifiedName~ProductBoundaryTests.ReturnReplayExpiryAndReportAudit. Requests verified a late correction, an upcoming action on a late review, CSV membership, invalid input rejection, both completion orders and removal after verification. The full boundary suite, including the new post-revocation filter assertion, was outside this focused run.

Both framework-dependent Release hosts were published to local review folders with --no-restore --no-self-contained -m:2 -warnaserror. Both host versions matched the committed backend. The Shield module in the API, migrator and HTTP test output shared SHA-256 a8bc95931341036bee4fb357eb9ee4de82050e3d61dee0e29af4c11a452bed96. Settings matched the source files, and checks for excluded file types and key patterns passed. No migrations changed.
