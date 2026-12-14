# Quick start

Run the local stack and open the organization dashboard with a test tenant.

## Choose a package

Both archives contain the offline guide under `site/index.html`. Verify SHA-256 against a trusted digest. The Windows x64 binary ZIP requires configured storage, database, secrets and hosting. It contains no source launcher. A branch checkout may differ from the pinned source ZIP.

For a one-command first start on Windows x64, use the matching review companion when supplied. Extract Ghayl-Launch to a short private directory. Place the unopened **source** ZIP beside `launch.py`. Install the prerequisites below and Python 3.11 or newer. Use a fresh local account and Linux Docker engine, a trusted development HTTPS certificate and an approved script policy.

```powershell
py -3 -I launch.py shield --start-fresh
```

Startup restores dependencies from package registries, creates persistent volumes and runs migrations. Use an isolated engine with no prior data. Direct source startup omits the companion's isolation checks. Use the Dashboard address printed by Aspire and open `/shield`. The product page trial link requires a separate running review host. Opening the page does not start services.

## Prerequisites

.NET SDK 11.0.101 · Node.js 26.14.0 · Docker (Linux) · Git

```sh
git clone --branch codex/shield-release https://github.com/GhaylStack/ghayl-shield.git
cd ghayl-shield
dotnet --version
node --version
docker info
```

Check for the generated solution `src/GhaylShield.slnx` and the migration `InitialShield`. If either is missing, verify the selected release branch and the archive digest before continuing.

## Start one launcher

- Windows PowerShell · `.\run-local.ps1`
- Linux / macOS · `bash run-local.sh`

Open the Aspire dashboard URL printed in the terminal. Wait for DbMigrator to complete, then open the Dashboard and API links shown in Resources. Assigned ports take precedence over these defaults.

| Resource | Local example |
| --- | --- |
| Dashboard | `http://localhost:5174/shield` |
| Admin | `http://localhost:5173` |
| API (HTTPS) | `https://localhost:7030/api/v1/shield/records` |
| API (HTTP) | `http://localhost:5030/api/v1/shield/records` |

## Check access

Use a non-root tenant. Grant View and Manage to the owner and the independent reviewer, then grant both permissions for their active organization unit. AccessAll covers every active unit in that tenant. Impersonation blocks changes and downloads.

`Permissions.Shield.Records.View` · `Permissions.Shield.Records.Manage`

Open the authenticated dashboard. A direct API browser visit can return 401 without an access token. For 403, review grants in the active tenant. If the schema is missing, check DbMigrator logs. Stop the launcher with Ctrl+C.

[User guide](product.md)

## Try vendor review

Open the vendor assessment, check the evidence source and review date. The author cannot approve their own assessment. The server checks identity and current permissions. This exercise cannot validate evidence provenance or approval and records no decision.

Open the tour on the product home page to compare views and try the local exercise without sending data. Saving in the application requires a signed-in account with the appropriate access.

For a Linux source launch, check `docker info` and `docker buildx version`. Service images require BuildKit. For the optional Compose path only, if Compose 2.40.3 asks for `FSH_API_URL` despite a configured `GHAYL_API_URL`, duplicate the four `GHAYL_` URL values under the matching `FSH_` names for `API_URL`, `ADMIN_URL`, `DASHBOARD_URL` and `S3_PUBLIC_URL` in the local environment file. Keep passwords and keys outside source control.
