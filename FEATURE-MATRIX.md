# Ghayl Shield | مصفوفة ميزات غيل شيلد

**Target 1.0.0 · In development · 2026-12-13**

A compliance lead needs to trace a risk to a control, its owner, the evidence examined and any remaining action. Only a separate risk decision can change the treatment of the exposure.

يحتاج مسؤول الامتثال إلى تتبع الخطر والضابط ومالكه ونسخة الدليل وقرار المراجع وخطة المعالجة. اعتماد الدليل لا يغلق الخطر ولا يمنح شهادة امتثال. يقتصر التنفيذ الحالي على مراجع الأدلة، ويشترك مستخدمو المستأجر المخوّلون في السجلات. لا تستخدمه لبيانات محصورة بوحدة تنظيمية.

## First-party evidence

Sources accessed 2026-12-13. These are maintainers' descriptions across editions. No competitor instance was tested. See the [initial comparison](docs/research/competitors.md) for the original scenario. The last column records Ghayl design decisions.

| Source | User task and interface | Setup, operation and integration | Decision |
| --- | --- | --- | --- |
| [CISO Assistant](https://github.com/intuitem/ciso-assistant-community) | Risk teams reuse controls across assessments and follow remediation and risk acceptance workflows. | Compose scripts for Windows and Unix hosts. UI and CLI exchange data and reports. | Use stable IDs to avoid copying a risk for every review. Separate acceptance from evidence approval. |
| [Probo](https://github.com/getprobo/probo) | Compliance teams associate evidence with controls, assign tasks and track findings. | Self-hosting via Compose or Kubernetes. A CLI links evidence or uploads files. | Keep files in approved repositories. Show the reference, reviewer and action together without fetching URLs. |
| [Unicis CE](https://github.com/UnicisTech/unicis-platform-ce) | Dashboard cards open domain views. Teams export a statement of applicability in several formats. | Local setup includes Compose, Prisma and npm. REST access to framework data is documented. | Start with an overdue list that opens the review and a scoped report that explains exclusions. Defer framework imports pending content rights review. |

## Release decisions and verification

Baseline **838ba38**, [rules](src/Modules/Shield/Modules.Shield/Features/v1/Rules.cs), [API](src/Modules/Shield/Modules.Shield/Features/v1/Records.cs), [dashboard](clients/dashboard/src/pages/shield.tsx) and [unit cases](src/Tests/Shield.Tests/RulesTests.cs). Pending means full acceptance lacks verified results in this review. Source status is a static observation. P0 and P1 both block launch. P2 is deferred. No competitor code, screens or standards text are incorporated.

| Feature | Problem | Priority and decision | Implementation target | Acceptance criterion | Baseline and test status |
| --- | --- | --- | --- | --- | --- |
| S01 Access | A tenant can include unrelated departments. | P0 extend | Scope records, links, events, counts and writes by tenant, organization, unit and permission before paging. Restrict unassigned legacy rows. | Same code in two tenants reloads independently. Another unit sees no records, history or counts. Deny anonymous, root, revoked, read-only writes and impersonated writes. | Tenant-wide only. Pending |
| S02 Register | Combined prose duplicates risk state. | P0 extend | Store stable risk and control IDs, scoped links, owner, assigned reviewer and due date. Audit reassignments. | Link R1 to C1 and C2. Reject out-of-scope owners, self-assignment as reviewer and cross-unit links. Reopen after reassignment. | Creator owns one combined record. Pending |
| S03 Evidence | Reviewers need a precise revision. | P0 extend | Append opaque reference, revision, actor and server timestamp to the review. | Owner submits EV-007, receives a reason and submits EV-008. Both remain ordered after reload. Reject URLs and unauthorized submissions. | Submission history in source. Pending |
| S04 Independent review | Conflicts invalidate decisions. | P0 extend | Bind decision to pending revision and assigned reviewer. Exclude owner and submitter even after reassignment. Require return reason. | Deny submitter, current owner and unrelated manager. Return E1, submit E2, reject stale E1 approval, approve E2. R1 stays open. | Any other authorized manager may decide. Unit cases cover owner denial and return. Pending |
| S05 Concurrency and history | Retries can lose actions. | P0 extend | Keep version checks and database uniqueness. Commit state and audit together. Replace the 500-event cutoff with paged history. | Race approval and return at one version. One succeeds, other returns 409. One decision persists. Event 501 preserves earlier entries. | Conflict handling present, history capped. Pending |
| S06 Overdue queue | Page-local markers hide missed reviews. | P0 extend | Filter and count all authorized due items on server using Asia/Muscat dates. Search by ID, owner and status. | On June 10, 2026 a June 9 pending review on page two counts once. Today is excluded. Return keeps it overdue. Approval clears it. | Per-record marker only. Pending |
| S07 Applicability | Exclusions can disappear silently. | P1 adopt | Save scope, reason, actor and date for each applicability change. | Reject blank exclusions. Report the reason, then restore applicability without losing the original decision. | Planned. Pending |
| S08 Remediation | Returns lack accountable follow-up. | P1 adopt | Link corrective action to return with assignee, deadline, progress, scoped notifications and reviewer-confirmed completion. | One return creates one action even after retry. Owner sees overdue action. Resubmission retains link. Reviewer verifies completion. | Return reason only. Pending |
| S09 Renewal and acceptance | Old approvals mask exposure. | P1 adopt | Create renewal cycles. Record time-limited risk acceptance separately with rationale, authorized actor and expiry. | On expiry the risk reappears for action. Renewal requires a fresh decision. Prior decisions remain visible. | Planned. Pending |
| S10 Reporting | Leads need repeatable review packs. | P1 adopt | Export authorized filtered CSV with IDs, applicability, review status, due dates and actions. Audit export and neutralize spreadsheet formulas. | Counts match queue across pages. Recheck permission at download. Preserve Arabic and quotes. Exclude private URLs. | Planned. Pending |
| S11 Frameworks, vendors and collection | Integrations introduce new rights and provenance obligations. | P2 defer | Evaluate licensed mappings, vendor questionnaires and read-only collectors separately. | Require documented rights, provenance and isolation tests before enabling integrations. | Deferred. No test run |

## Release walkthrough

Run S01–S10 against PostgreSQL and the live API with an owner, reviewer, unrelated manager, read-only user and two organizations. Repeat in Arabic RTL and English LTR using keyboard navigation at 375, 768 and 1280 px in both themes. Check code direction, error announcements and activity order. Expire the session during review and verify no duplicate after sign-in. Attach run IDs, commit, commands and nonzero test counts to [test evidence](docs/TEST-EVIDENCE.md). Mocked browser tests cannot establish persistence.

[دليل المستخدم](docs/ar/product.md) · [User guide](docs/en/product.md) · [Known limitations](KNOWN-LIMITATIONS.md)

## Initial validation · 2026-12-13

Baseline commit 838ba38710a3f7947382e7cd243a5423b0dcfb53

GitHub blocked runner allocation due to account payment or spending limits. No tests ran. Review billing before retrying.

- [Prepare foundation](https://github.com/GhaylStack/ghayl-shield/actions/runs/49101459828) · attempt 1 · failure
- [Product CI](https://github.com/GhaylStack/ghayl-shield/actions/runs/49101459803) · attempt 1 · failure

تعذّر بدء المهام بسبب الفوترة. لم تُنفَّذ اختبارات التطبيق في هذه التشغيلات. راجع [معايير القبول](FEATURE-MATRIX.md) قبل اعتماد الإصدار.

[Independent Windows checks by commit](WINDOWS-VERIFICATION.md) · [Implementation review](https://github.com/GhaylStack/ghayl-shield/pull/2)
