# Ghayl Shield | الحوكمة والمخاطر والامتثال

A compliance lead needs to answer a reviewer’s question about a risk. Which control addresses it, who owns that control, and what evidence was reviewed before the deadline? Risk owners supply evidence. Reviewers decide whether it supports the control.

## Evidence from competitors

The middle column summarizes first-party documentation reviewed before implementation. These are documented capabilities across product editions, without runtime verification. The final column and subsequent sections are design proposals.

| Product and primary source | Documented capability | Decision for Shield |
| --- | --- | --- |
| [CISO Assistant](https://github.com/intuitem/ciso-assistant-community) | Tracks remediation, evidence and risk acceptance. Maps controls across frameworks. | Connect each risk to controls by stable IDs. Keep risk acceptance separate from evidence approval so reviewers do not inadvertently accept exposure. |
| [Probo](https://github.com/getprobo/probo) | Links files and URLs to controls, tracks inherent and residual risk and supports audit findings. | Start with evidence references, reviewer decisions and history. File storage and scoring require additional controls and a defined assessment method. |
| [Unicis](https://github.com/UnicisTech/unicis-platform-ce) | Supports controls and import/export of a Statement of Applicability. Its README lists vendor checklists under future work. | Record applicability and reasons in the next release. Do not treat roadmap entries as deployed features. |

CISO Assistant lists AGPL-3.0 for community code and commercial terms for its enterprise directory. Probo lists MIT and Unicis CE lists Apache-2.0. No code, templates, framework texts, branding or layouts are imported. Check component and standards-content rights separately before redistribution.

## Proposed feature priorities

| Priority | Deliverable | Reason |
| --- | --- | --- |
| P0 | Risk, linked control, assigned owner, review date, evidence reference, independent review, overdue list and scoped event history | Gives the reviewer an attributable decision on one control. |
| P1 | Applicability decisions with reasons, remediation tasks, evidence renewal, time-limited risk acceptance and scoped export | Handles exceptions without silently removing them from review. |
| P2 | Authorized framework mappings, vendor review and evidence collection connectors | Requires licensed content, integration permissions and provenance checks. |

## First useful workflow and acceptance tests

A control owner submits a dated reference for a quarterly access review. A second user accepts or returns that specific evidence version. Use a fixed organization date of 2026-06-10 in tests.

1. Create risk R1 and control C1 due June 9. Link them and submit evidence E1. C1 remains overdue and pending review. Submission alone cannot close the review.
2. Try to approve E1 as its submitter. Expect refusal and no decision. Return it as the assigned reviewer with a reason. The owner sees the reason and an open action.
3. Submit E2. Reject a stale approval for E1. Accept E2 as reviewer and verify the overdue count falls from one to zero. R1 remains open. Reload and verify both versions, actors, dates and the reason.
4. As a second organization, request C1 and its events by ID. Return no records or metadata. Store references without fetching external URLs or exposing access tokens.

## Local operation and limits

Use Arabic and English labels and preserve the original evidence language. Render معرف الضابط and Control ID with C1 isolated in LTR direction. In an RTL view verify dates and evidence version order remain unambiguous. Keep records and event storage on the operator’s host. No cloud scoring dependency.

A reviewer decision concerns one evidence version. It does not establish legal compliance, regulatory approval or certification. Shield is a governance product. Endpoint protection, independent assurance and tamper-proof archival are outside this slice.

## First-party recheck · 2026-12-13

Reviewed the upstream README files through GitHub. The values below identify the README blobs. This was a documentation review only.

- [CISO Assistant](https://github.com/intuitem/ciso-assistant-community#readme) · `d2f4ecc3bf23f7a76bb9831d28b55b87e1c96af9` · Remediation tracking and risk acceptance are distinct workflows. Shield separates the request and the reviewer decision from evidence approval.
- [Probo](https://github.com/getprobo/probo#readme) · `ae142c18ff50d7f1489b72b370e0c45c77871f24` · Measures can carry files, URLs and tasks. Shield uses opaque references to avoid pulling private evidence into a report.
- [Unicis CE](https://github.com/UnicisTech/unicis-platform-ce#readme) · `61ccf898b0d1a4f05edcc8d9be1190abb409069a` · Domain health cards and tasks linked to controls informed the overdue queue and return follow-up.

No competitor content or source code was incorporated. Acceptance status belongs in the verification record.

## Workflow review · 2026-12-14

[CISO Assistant](https://github.com/intuitem/ciso-assistant-community) lists risk acceptance workflows. Shield uses the existing risk date and primary control to show expiring decisions once per risk. Verify the Muscat cutoff, linked controls, scope and the audit of the filtered export independently of evidence approval. This is a documentation review only. No competitor code or assets were used.
