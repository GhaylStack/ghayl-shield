# Ghayl Shield · 2026-12-13

[Draft #2](https://github.com/GhaylStack/ghayl-shield/pull/2) · [Evidence / نتائج الفحص](docs/TEST-EVIDENCE.md) · [Gates / شروط الإصدار](RELEASE-CHECKLIST.md)

## Execution

Work on `codex/shield-release` started at `build/initial-foundation` commit `838ba38`. The detached application comes from `8de49efb83121816f5842628946ce6a6096fc94b` with attribution intact. Clean EF preparation restores the solution before tool discovery. The API and migrator register Shield. The new InitialShield migration creates Risks, Records, Activity and Downloads.

Reviewed [three upstream projects](docs/research/competitors.md) and read [the coordinator's matrix](https://github.com/GhaylStack/ghayl-shield/blob/83ec0b9e8a5e6cac333ec362b6daad0e7a9e7ff8/FEATURE-MATRIX.md). S01–S06 cover scoped access, risk links, responsibility, evidence revision, independent decisions, concurrency, history and overdue filtering. S07–S10 add applicability, a corrective action per control, the assigned queue, renewal, separate risk acceptance and CSV. S11 remains deferred.

## التنفيذ والاستئناف

بدأ الفرع من النسخة المحددة أعلاه. ولّدنا المصدر المستقل وحفظنا التراخيص وأصلحنا ترتيب الاستعادة قبل أدوات الترحيل. تشمل الواجهة العربية والإنجليزية عزل الوحدات وربط المخاطر بالضوابط وإسناد المسؤوليات ومراجعة الإصدارات وفصل المعتمد عن مقدم الطلب. يشمل النطاق أيضًا تتبع المعالجة والانطباق والتجديد وقبول الخطر مؤقتًا وتصدير التقارير. يقتصر التنبيه على قائمة أعمال داخل التطبيق. تبقى الأدلة في مستودعها المعتمد. لم نعدّل مصفوفة المنسق.

## Resume / نقطة الاستئناف

Keep the draft open. On a clean Linux host with trusted Alpine package access from Docker, run `bash run-local.sh`. On native Windows use `run-local.cmd`. Follow the [remaining gates](RELEASE-CHECKLIST.md) on the reviewed head. The coordinator controls CI, merge and release.

أعد تجربة البداية النظيفة بعد استعادة اتصال Docker الموثوق بفهرس Alpine، ثم نفّذ فحص Windows واختبارات القبول المتبقية على نفس النسخة. تظل المسودة للمراجعة ويتولى المنسق بوابات الإصدار والدمج والنشر.

## Follow-up · 2026-12-13

e92cb900f7b49f7122746195f3a5aecb45a64501

A return now retains its own due date and revision while an independent plan awaits verification. The queue uses the earlier deadline. CSV adds Return revision and Return due at the end. Existing JSON without ReturnDue remains readable. Historical overwritten deadlines cannot be reconstructed automatically.

Run Shield.Tests, ProductBoundaryTests and tests/shield/records.spec.ts. Confirm both deadline orders, the overdue queue and filtered CSV on PostgreSQL.

حافظنا على موعد إعادة الدليل وموعد الخطة المستقلة. يلزم تأكيد العرض والتصدير وحفظ القرارات على قاعدة حية.


## Windows checkpoint · 0ca4b5b

Release build, 14/14 unit, 64/64 architecture, 6/6 product HTTP and 106/106 additional HTTP tests passed. Chromium mocked suite, 14 passed. Connected login passed in both languages. See [test evidence](docs/TEST-EVIDENCE.md). Resume with clean Windows startup, data-preserving recovery, paired off-host recovery and remaining scope scenarios. Keep the draft open.

## Windows acceptance · 4a4c001

[Ten functional criteria](docs/ACCEPTANCE.md) verified locally. [Test evidence](docs/TEST-EVIDENCE.md#results) includes the shared permission-cache regression, the owner queue after risk expiry, decision-to-submission links, both plan and return deadlines, CSV and timed session expiry. The Release build passed, followed by 15 unit, 64 architecture and 21 HTTP passes. The unchanged dashboard passed its build, 15 mocked Chromium tests and a separate live four-user journey with 12 layouts and 19 events.

Keep the draft open. Resume with [release gates](RELEASE-CHECKLIST.md) for clean installations, full screen-reader and field-device coverage, sustained load, off-host recovery and hosted CI. Existing pre-change events have no automatic evidence revision backfill. Old overwritten deadlines remain unrecoverable without historical records.

تحققنا محليًا من البنود العشرة. تبقى المسودة مفتوحة إلى حين استكمال بوابات الإصدار.

## Paired recovery at acfeecf

On 542ef27, the reviewer sees the expired request date while decline is still available. Temporary acceptance remains unavailable at the cutoff. Dashboard build and lint passed (0 errors, 12 Fast Refresh warnings). The one-worker Chromium run passed 17/17 mocked cases including both languages at the Muscat date boundary. The earlier live run and API results apply to 4a4c001.

75 tables and 1 private objects matched on the same host. See [rollback impact](docs/TEST-EVIDENCE.md). Next verify independent-host recovery and hosted checks at the final commit.

## Theme lifetime review · 746d435

Shield.Tests 15 · Architecture.Tests 64 · Integration.Tests 36. Verified both theme loaders after request disposal and checked tenant boundaries. See [test evidence](docs/TEST-EVIDENCE.md) for reproduction. Keep the remaining operational gates open.

## Primary button accessibility · 4f1d830

Rebuilt both clients after the contrast correction. The focused 40-state Chromium check passed. [Evidence](docs/TEST-EVIDENCE.md)
