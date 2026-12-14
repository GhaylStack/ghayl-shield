# Architecture

The tenant dashboard calls versioned ASP.NET Core endpoints in one modular application.

## Request path

1. `/shield` → `clients/dashboard/src/pages/shield.tsx`
2. `GET /api/v1/shield/records` · `POST /api/v1/shield/records`
3. `src/Modules/Shield/Modules.Shield` → `ShieldDbContext` → PostgreSQL 18.7

List pages contain up to 20 records.

## Permissions and storage

`Permissions.Shield.Records.View` · `Permissions.Shield.Records.Manage`

Use a non-root tenant. Grant View and Manage to the owner and the independent reviewer, then grant both permissions for their active organization unit. AccessAll covers every active unit in that tenant. Impersonation blocks changes and downloads.

PostgreSQL enforces uniqueness of the normalized code within a tenant and unit. New records use version 0. After HTTP 409 fetch the latest version and review the intended operation before retrying.

The API and DbMigrator share module registration. Apply migrations through DbMigrator. Use Contracts for cross-module references.

[GitHub](https://github.com/GhaylStack/ghayl-shield/tree/codex/ghayl-experience/src/Modules/Shield) · [Development](development.md)
