# Ghayl Shield

Open `/shield` in the organization dashboard. A control review answers which evidence the assigned reviewer examined. Approval never certifies compliance or accepts risk.

## Set up access

Use a non-root tenant. In Organizations, create an active unit. Give both participants `Permissions.Shield.Records.View` and `Permissions.Shield.Records.Manage` on their roles and grant each permission for the unit. View alone permits reading and CSV export. Verify whether a parent grant includes descendants. Users with Organizations.AccessAll see every active unit for which they have the native permission. Impersonation blocks writes and export.

## Review and follow up

1. Choose Add control, select the unit and enter a different active reviewer's account UUID. Enter risk R1, its description, control AC-1, its description and a due date. You become the owner. Reuse R1 with exactly the same description for AC-2 in that unit. The first control holds risk decisions.
2. Submit EV-007. Use an opaque reference to an approved repository. Never paste a URL, credential or private file into a note. The server records the actor, time and revision. Checks use the Asia/Muscat calendar.
3. The assigned reviewer checks that revision. Returning it requires a reason and creates a corrective action for the owner. Select its deadline. The owner records progress or submits completion for verification. Replacing evidence with EV-008 keeps the earlier events. Approving the revised evidence resolves the return. A separate planned task needs confirmation.
4. Reassignment requires a reason and valid owner and reviewer UUIDs. It reopens review. Renewal after approval requires a future date and fresh evidence. The reviewer records applicability or exclusion with a reason. Exclusions stay visible.
5. On the primary control the owner may request acceptance through a future expiry date within one year. The reviewer records a separate reason to accept or decline. Acceptance expires at the beginning of that date. Expired risks reappear in the overdue queue alongside late reviews and tasks.

## Licensed mappings

As the assigned reviewer, open **Link licensed requirement**. Enter the framework, edition and requirement IDs, the source register ID and a license reference. Confirm that the organization holds permission. Store the permission record and any licensed text in the approved repository. Shield records the declaration and the reviewer, without independently validating the license. Each control can have up to 12 distinct mappings. Removing a mapping requires a reason and preserves its provenance in activity.

## Vendor assessment

The owner chooses **Submit vendor assessment**, supplies a vendor ID, register reference, access level, finding and future reassessment date. The assigned reviewer sees the pending item under **Assigned to you**. Clear the vendor or request follow-up with a reason. After the reassessment date begins, request follow-up before submitting a fresh assessment. One current vendor review is tracked per control. Previous assessments remain in activity. This decision leaves evidence approval and risk acceptance unchanged.

## Import a check report

1. The reviewer chooses **Authorize evidence source**, supplies an approved source ID and permission reference, confirms rights and sets expiry. The grant ends at the start of that date in Muscat. Revocation blocks new imports immediately. Reassignment clears the grant.
2. The owner exports one result from the approved service to a UTF-8 JSON file of up to 4 KiB. Use the exact schema below. Replace the unit UUID, uppercase identifiers, capture timestamp and counts with the real values. The timestamp must fall between authorization and import. Keep the original file for later verification.
3. On an open or returned control, select **Import check report** and choose the file. The server checks the source, unit, control, timestamp and counts, hashes the exact bytes and submits the result for independent review. Compare the displayed SHA-256 with the retained file. A failed check is still evidence and never results in automatic approval.

```json
{"source":"QA","unitId":"<unit UUID>","control":"AC-1","reference":"EV-22","capturedAt":"2026-12-14T00:00:00Z","passed":7,"total":8}
```

This file connector relies on the operator to establish authenticity. It does not retrieve URLs, store external credentials, verify provider signatures or send messages. Do not add secrets or personal information. The report file is discarded after processing. Structured results, source grant, digest, actor and revision remain in scoped activity. The standard CSV omits these details.

## API and reporting

Use `mine=true` for the signed-in user’s action queue. Its count is an in-app reminder. The queue sends no email or push messages.

GET `/api/v1/shield/records` returns authorized active units, total controls, overdue count, today and up to 20 rows. Apply filters before downloading. Use `unitId`, `risk`, `code`, `owner`, `status`, `overdue=true` and one-based `page`. With `code` and `unitId`, pass `before=21` for the preceding 20 events. Use `export=true` for an audited UTF-8 CSV of the applied filters across pages. Narrow results above 2,000 rows. Protect downloaded reports as confidential. Evidence references are omitted.

POST to the same path with JSON. Replace the placeholders with actual unit and user UUIDs.

```json
{"action":"create","unitId":"<unit>","reviewer":"<reviewer>","code":"AC-1","riskCode":"R1","text":"Access risk","control":"Review access","due":"2027-01-31","version":0}
```

Use 1–64 ASCII letters, digits, underscores or hyphens for IDs. Codes normalize to uppercase. Notes are limited to 160 characters. Send the current version, unit and code with every change. Actions include submit, approve, return, assign, renew, plan, progress, complete, verify, applicable, exclude, request, accept and decline. For 403 check grants, for 409 refresh and inspect history before retrying, and for 422 review the actor, dates and allowed transition. Database records and events commit together. They are not a tamper-proof archive.

Use `map` and `unmap` for framework links, `assessVendor`, `clearVendor` and `flagVendor` for vendor review, and `authorizeSource`, `disableSource` and `collect` for intake. For `collect`, send the Base64 of the file in `manifest` with the control code, unit and current version. License and source authorization require `confirmed: true`.

[Deployment](deployment.md) · [Verification](testing.md)

## Vendor review deadline

Choose all pending, overdue or next-seven-day reviews. Apply filters before export. Reviews become overdue at the start of the due date in Muscat. The seven-day window begins tomorrow. The server intersects filters within your authorized units before pagination and records the vendor filter in the export audit.

## Review risk acceptances before expiry

Choose **Risk acceptance expiry** and **Expires in the next 30 days**. Apply the filters. The earliest expiry appears first. Each accepted risk appears on its primary control once per authorized unit, even if several controls address the same risk. Filtering by a linked secondary control can therefore return no results. Pending requests without an acceptance date are excluded.

If today in Muscat is June 10, June 10 is already expired. The upcoming window covers June 11 through July 10 inclusive. **Active acceptances** includes all future expiries. **Expired acceptances** includes earlier dates and today. Clear the overdue and assignment checkboxes to review all matching risks in scope. Apply edits before downloading the CSV. The download audit includes the selected expiry filter.

Use `acceptance=active`, `acceptance=month` (rolling 30 days) or `acceptance=expired` on the records list or export. Omit it for all controls and for activity history. The filter never changes approval, extends a date or sends a notification.
