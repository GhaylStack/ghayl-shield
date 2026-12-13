# Deployment

Rehearse a database upgrade on disposable tenant copies before considering a rollout.

## Migration review

`ShieldDbContext` · `InitialShield` · `src/Host/GhaylShield.Migrations.PostgreSQL/Shield`

The preparation workflow generates the migration via scripts/migration-plan.json. Review the resulting SQL and model snapshot before deployment.

Back up the tenant catalog and every affected tenant database. Test a restore with matching application binaries. Keep secrets in the deployment secret store. Run the one-shot migrator with DDL privileges and the API with a separate restricted identity.

```sh
dotnet run --project src/Host/GhaylShield.DbMigrator -c Release
```

## Verification and rollback

Run the migrator again and verify no pending migrations. Review role grants before testing.

`Permissions.Shield.Records.View` · `Permissions.Shield.Records.Manage`

Submit EV-007 as the owner of AC-1. Deny self-review and have a second manager return the evidence with a reason.

If verification fails, stop writes. Preserve current data, reconcile changes after the backup and restore the matching application and database versions. Compare tenant record counts and access checks before reopening.
