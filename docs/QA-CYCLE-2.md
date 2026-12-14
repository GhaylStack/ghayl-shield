# Shield · QA cycle 2 · دورة التحقق الثانية

13 December 2026 · [Draft #2](https://github.com/GhaylStack/ghayl-shield/pull/2) · [S01–S10](https://github.com/GhaylStack/ghayl-shield/blob/1b7ef888932f8f8c742c4d3934ab035104e93c87/FEATURE-MATRIX.md) · [Earlier evidence](TEST-EVIDENCE.md)

Started from `cf9f2557736eed896be279daf51f8aee21ba1a11` on `codex/shield-release`. The earlier live browser, restore and dependency evidence remains separate. This cycle exercises real HTTP routes on the application with synthetic identities, not production data.

## Final run / النتيجة النهائية

Tested [4992dc169687d86d2324707999cb03f7be365ae6](https://github.com/GhaylStack/ghayl-shield/commit/4992dc169687d86d2324707999cb03f7be365ae6). Integration build completed with zero warnings and errors. All **6 HTTP scenarios passed** in 1 min 39 s with 0 failed and 0 skipped. The 13 unit cases ran on 6c0da04 with identical application code. Only test assertions changed afterwards.

**7,723 scoped GET requests in 60.02 seconds** at 128.68 requests/s. Four concurrent closed-loop workers sent one request at a time per worker. Each checked HTTP success, total count, page size and every returned unit ID. No failures or mismatched units. Two authorized managers had disjoint unit grants within one tenant. Unit A contained 21 controls with 501 events on C00. Unit B held a different control with the same risk code R1.

| Stream | Expected rows per response | Completed |
| --- | ---: | ---: |
| A · risk R1, first page | 20 | 1,876 |
| A · second page | 1 | 1,947 |
| A · overdue only | 1 | 1,943 |
| B · risk R1 | 1 | 1,957 |

| Sample | p50 ms | p95 ms | p99 ms | Max ms |
| --- | ---: | ---: | ---: | ---: |
| 20 sequential warm-up reads | 27.1 | 61.9 | — | — |
| Four concurrent streams | 27.6 | 50.2 | 104.8 | 310.1 |

Client timings include reading the response body. JSON assertions run between requests and contribute to elapsed throughput. Percentiles use nearest ranks. This is a single minute of reads over loopback on a small fixture, with separate write races. No production capacity or service-level threshold is inferred.

نجحت الحالات الست عبر Kestrel وPostgreSQL دون تخطٍّ. نفّذت أربعة مسارات متزامنة ٧٬٧٢٣ قراءة خلال ٦٠٫٠٢ ثانية. طابقت كل استجابة عدد الصفوف والوحدة المصرح بها. بلغ المئين ٩٥ لزمن الاستجابة ٥٠٫٢ مللي ثانية. شملت الحالات نقل المسؤولية ومراجعة الأدلة وتنافس الإنشاء والقرار وسحب الصلاحيات والمعالجة وتجديد المراجعة وانتهاء قبول الخطر وتدقيق التصدير. يخص القياس قراءات محلية على عينة صغيرة.

## Reproduce / إعادة الفحص

Run from the repository root with .NET 11.0.101, Docker and restored dependencies. The integration fixture starts isolated PostgreSQL 18.7 Alpine and RustFS 1.0.7 containers. The optional Kestrel listener uses a dynamically assigned loopback port. The existing integration configuration uses in-memory test services for jobs, no Redis and no rate limiter. Production settings are unchanged.

~~~bash
dotnet build src/Tests/Integration.Tests -c Release --no-restore -warnaserror
GN_TEST_KESTREL=1 SHIELD_SCOPED_LOAD=1 dotnet test src/Tests/Integration.Tests -c Release --no-build --filter 'FullyQualifiedName~ProductBoundaryTests' --results-directory "$PWD/TestResults" --logger 'trx;LogFileName=Cycle4.trx'
~~~

~~~bash
dotnet test src/Tests/Shield.Tests -c Release --no-restore -warnaserror
~~~

## Regression / عيب التصدير

At `8b6afece06384480edca014efe42f3ac0c41b310` the application still used the original CSV formatter. The new test placed a synthetic HTTPS address in a risk description. The report reproduced the address even though evidence references were omitted. The pre-fix check used the following selection.

~~~bash
GN_TEST_KESTREL=1 dotnet test src/Tests/Integration.Tests -c Release --no-build --filter 'FullyQualifiedName~ReturnReplayExpiryAndReportAudit|FullyQualifiedName~ReassignmentAndLinkedRiskStayWithinUnit' --results-directory "$PWD/TestResults" --logger 'trx;LogFileName=Red.trx'
~~~

Report cells containing `//`, a double backslash or `www.` now export as `[redacted]`. The underlying record is unchanged. This conservative filter can hide ordinary text containing these markers and cannot detect every private reference, bare hostname or encoded URL. Keep secrets and links out of free text.

أظهر الاختبار أن رابطًا أُدخل في وصف الخطر انتقل إلى CSV. يحجب الإصلاح خلية التقرير كاملة عند وجود العلامات المذكورة أعلاه، ويحفظ النص الأصلي في السجل. قد يحجب نصًا عاديًا ولا يكتشف كل الروابط المرمزة. تبقى المراجع الحساسة خارج حقول النص الحر.

## Coverage / نطاق التحقق

| Case | Evidence |
| --- | --- |
| AnonymousCannotReadOrWrite · S01 | Anonymous GET and POST denied. |
| TenantAndRoleBoundariesPersistAcrossRequests · S01–S05 | Root and basic users denied. Same codes in two tenants. Concurrent approval and return of the same revision yield one 200, one 409 and one persisted decision. |
| ViewOnlyAndImpersonatedManagersCannotMutate · S01, S10 | Read-only access permits reading. Mutations and impersonated downloads denied. |
| ReassignmentAndLinkedRiskStayWithinUnit · S01–S04 | Four members in two units. Two concurrent creates yield one success and one conflict. Linked controls share a primary risk within one unit. Cross-unit assignment, unauthorized submission, URL evidence, self-review and a stale decision are rejected. The new owner submits and the independent reviewer approves. |
| ScopedQueueHistoryAndRevocation · S05, S06, S10 | A pending control due yesterday appears on page two. Twenty due today are excluded from the overdue count. Approval clears it. History through revision 501, cross-page CSV, visibility after grant revocation and separate unit checks. |
| ReturnReplayExpiryAndReportAudit · S03, S06–S10 | Duplicate return rejected, link retained on resubmission, blank exclusion denied, Arabic quotes preserved, original reason retained, only one audited download for the reviewer and filter. Acceptance requires a separate actor. Renewal needs fresh evidence. The test ages one synthetic risk's expiry projection directly in PostgreSQL and checks the overdue API. |

## Iterations / نتائج المحاولات

- First compilation stopped on S9415. The local helper is now static. No analyzer was suppressed.
- The two-case pre-fix run at `8b6afece06384480edca014efe42f3ac0c41b310` passed the role and reassignment scenario. It failed only the check for the synthetic hostname in CSV.
- At `6c0da04a5b1725a66b642ff47879165647609282`, 13 unit cases passed, including three new redaction checks. Five of six integration cases passed, including the previously failing report test. The remaining case searched the entire JSON response for a three-character code instead of inspecting the assigned rows. The failure occurred before the load phase. The final test parses the response and requires both the precise list of codes and the assigned count at four transitions.

## Boundaries / حدود الفحص

The queue tests use Muscat yesterday and today relative to the host clock. The fixed June boundary remains in the unit suite. The synthetic expiry update tests the query predicate only. No production clock or historical event is changed. The race assertions cover concurrent requests in a single process. They do not establish correctness under multi-node failover.

Native Windows startup and independent release checks remain with the coordinator. The previous Linux Aspire Alpine TLS failure and CI billing block were outside this cycle. The test environment does not reproduce an operator's reverse proxy, rate limits, full production data volume or natural browser session expiry.

يتولى المنسق التحقق المستقل وتشغيل Windows. اختبرنا انتهاء قبول الخطر بتغيير تاريخ سجل اصطناعي واحد في قاعدة الاختبار. لا تحاكي هذه الخطوة مرور الزمن على جميع المكونات. لم نكرر بوابات الإصدار أو نغيّر الفوترة أو إعدادات الإنتاج.
