# Shield acceptance · سجل القبول

[Agreed scope](https://github.com/GhaylStack/ghayl-shield/blob/1b7ef888932f8f8c742c4d3934ab035104e93c87/FEATURE-MATRIX.md) · [Test record](TEST-EVIDENCE.md) · [Release review](../RELEASE-CHECKLIST.md)

Proved applies to each functional criterion on the local Windows stack. The browser checks cover selected journeys in both languages. They do not repeat every negative HTTP case in every layout. Status values are proved, implemented needing acceptance, needs implementation and externally blocked. S11 is deferred. Hosted CI and release approval remain separate gates.

| ID | Priority | Criterion | Status | Remaining work | Owner | Tested SHA | Evidence path | Blocker |
|---|---|---|---|---|---|---|---|---|
| S01 | P0 | Isolate tenant and unit reads, history, counts, changes and downloads. Reject anonymous, root, revoked, read-only and impersonated writes. | proved | — | agent_shield | 4a4c001 | [docs/TEST-EVIDENCE.md](TEST-EVIDENCE.md#results) · Anonymous, tenant, mixed grants, revocation and impersonation | — |
| S02 | P0 | Scope stable risk and control IDs, share R1 within one unit, audit transfer and reopen review. | proved | — | agent_shield | 4a4c001 | [docs/TEST-EVIDENCE.md](TEST-EVIDENCE.md#results) · ReassignmentAndLinkedRiskStayWithinUnit | — |
| S03 | P0 | Keep EV-007 and EV-008 ordered with server time and actor. Reject URLs and unauthorized submissions. | proved | — | agent_shield | 4a4c001 | [docs/TEST-EVIDENCE.md](TEST-EVIDENCE.md#results) · Revision links and live history | — |
| S04 | P0 | Only the assigned independent reviewer decides the pending revision. Require a reason on return. | proved | — | agent_shield | 4a4c001 | [docs/TEST-EVIDENCE.md](TEST-EVIDENCE.md#results) · Stale decision, role denial, expiry and revocation | — |
| S05 | P0 | Commit one competing decision and its audit event. Preserve paged activity past event 500. | proved | — | agent_shield | 4a4c001 | [docs/TEST-EVIDENCE.md](TEST-EVIDENCE.md#results) · Competing decisions and paged event 501 | — |
| S06 | P0 | Count late controls across pages once in Muscat time. Exclude today and clear approved reviews. | proved | — | agent_shield | 4a4c001 | [docs/TEST-EVIDENCE.md](TEST-EVIDENCE.md#results) · ScopedQueueHistoryAndRevocation | — |
| S07 | P1 | Require an exclusion reason and preserve actor, date and earlier scope when restored. | proved | — | agent_shield | 4a4c001 | [docs/TEST-EVIDENCE.md](TEST-EVIDENCE.md#results) · ReturnReplayExpiryAndReportAudit | — |
| S08 | P1 | Create one linked corrective action with owner, deadline, progress, assigned queue and independent confirmation. | proved | — | agent_shield | 4a4c001 | [docs/TEST-EVIDENCE.md](TEST-EVIDENCE.md#results) · ReturnAndPlanKeepSeparateDeadlinesThroughBothCompletionOrders | — |
| S09 | P1 | Keep acceptance separate from evidence, require a fresh renewal decision and surface expiry once. | proved | — | agent_shield | 4a4c001, 542ef27 | [docs/TEST-EVIDENCE.md](TEST-EVIDENCE.md#results) · Expiry and renewed approval | — |
| S10 | P1 | Audit scoped, filtered CSV across pages. Preserve Arabic, quotes and deadlines. Omit evidence references and neutralize formulas. | proved | — | agent_shield | 4a4c001 | [docs/TEST-EVIDENCE.md](TEST-EVIDENCE.md#results) · CSV, audit and download revocation | — |
