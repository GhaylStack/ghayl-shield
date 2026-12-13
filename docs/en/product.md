# Ghayl Shield

A compliance owner records one risk and one control together. The creator becomes the owner. A different manager must review the evidence.

1. Add control AC-1, a risk description, the control description and its due date.
2. As owner, submit a reference such as EV-007. Keep the evidence itself in an approved repository.
3. As another manager, inspect the referenced evidence and approve it or return it with a reason.
4. After a return, submit a revised reference. Expand Activity to check the sequence, dates and actors. Pending evidence remains overdue after its due date.

Approval ends the evidence review. It does not close the risk or establish certification. This version supports up to 500 events per control, with no file upload, delegated review, independent risk register or immutable archive.

## Access and persistence

Open `/shield` in the tenant dashboard. Grant `Permissions.Shield.Records.View` for listing, and also grant `Permissions.Shield.Records.Manage` to operators. GET and POST at `/api/v1/shield/records` enforce View and Manage respectively. Records are tenant-wide. Do not use this release for department-restricted data. Root access and writes while impersonating are rejected.

Use 1–64 ASCII letters, digits, hyphens or underscores for codes. The service trims and uppercases codes. PostgreSQL enforces uniqueness per tenant. The dashboard lists 20 records per page. New records begin with request version 0. A duplicate or stale save returns 409. Refresh and review the current state before resubmitting. Dates follow Asia/Muscat.

## Deployment and checks

Verify that the generated migration and snapshot for `ShieldDbContext` are present in the PostgreSQL project. Review SQL for the new `shield` schema, Records table and tenant/code index. No backfill or starter rows are required. Back up each affected tenant database, rehearse restoration, then run DbMigrator with schema privileges on an isolated copy. Repeat the upgrade and confirm no pending changes. To roll back, stop writes, restore the backup with its matching application version and verify row counts before reopening.

Run the Shield.Tests project, architecture tests and the dashboard tests under `tests/shield`. Browser permission tests mock API responses. Separately test two tenants with identical codes, simultaneous requests at one version and Arabic RTL at mobile width in both themes. This guide describes expected behavior. Live database, browser and migration acceptance are pending.

Run the HTTP suite against the isolated Testcontainers fixture. It creates two tenants, checks anonymous and unprivileged access, repeats the same code across tenants and reloads the persisted result.

```sh
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~ProductBoundaryTests"
```
