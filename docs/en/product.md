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

## API and reporting

Use `mine=true` for the signed-in user’s action queue. Its count is an in-app reminder. The queue sends no email or push messages.

GET `/api/v1/shield/records` returns authorized active units, total controls, overdue count, today and up to 20 rows. Apply filters before downloading. Use `unitId`, `risk`, `code`, `owner`, `status`, `overdue=true` and one-based `page`. With `code` and `unitId`, pass `before=21` for the preceding 20 events. Use `export=true` for an audited UTF-8 CSV of the applied filters across pages. Narrow results above 2,000 rows. Protect downloaded reports as confidential. Evidence references are omitted.

POST to the same path with JSON. Replace the placeholders with actual unit and user UUIDs.

```json
{"action":"create","unitId":"<unit>","reviewer":"<reviewer>","code":"AC-1","riskCode":"R1","text":"Access risk","control":"Review access","due":"2027-01-31","version":0}
```

Use 1–64 ASCII letters, digits, underscores or hyphens for IDs. Codes normalize to uppercase. Notes are limited to 160 characters. Send the current version, unit and code with every change. Actions include submit, approve, return, assign, renew, plan, progress, complete, verify, applicable, exclude, request, accept and decline. For 403 check grants, for 409 refresh and inspect history before retrying, and for 422 review the actor, dates and allowed transition. Database records and events commit together. They are not a tamper-proof archive.

[Deployment](deployment.md) · [Verification](testing.md)
