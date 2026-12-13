# Deployment

Rehearse a database upgrade on disposable tenant copies before considering a rollout.

## Migration review

`ShieldDbContext` · `InitialShield` · `src/Host/GhaylShield.Migrations.PostgreSQL/Shield`

The preparation workflow generates the migration via scripts/migration-plan.json. Review the resulting SQL and model snapshot before deployment.

Back up the tenant catalog and every affected tenant database. Test a restore with matching application binaries. Keep secrets in the deployment secret store. Run the one-shot migrator with DDL privileges and the API with a separate restricted identity.

```sh
dotnet run --project src/Host/GhaylShield.DbMigrator -c Release -- apply
```

## Verification and rollback

Run the migrator again and verify no pending migrations. Review role grants before testing.

`Permissions.Shield.Records.View` · `Permissions.Shield.Records.Manage`

Submit EV-007 as the owner of AC-1. Deny self-review and have the assigned reviewer return the evidence with a reason.

If verification fails, stop writes. Preserve current data, reconcile changes after the backup and restore the matching application and database versions. Compare tenant record counts and access checks before reopening.

## Isolated restore rehearsal

Point libpq at a disposable instance with an operator-managed credential file. Use a new, empty restore database. Repeat for each tenant database and the catalog.

```sh
pg_dump -Fc -f shield.dump "$SOURCE_DB"
createdb "$RESTORE_DB"
pg_restore --exit-on-error --no-owner -d "$RESTORE_DB" shield.dump
psql "$RESTORE_DB" -c 'SELECT count(*) FROM shield."Activity"'
dotnet run --project src/Host/GhaylShield.DbMigrator -c Release -- list-pending
```

Point DbMigrator at the restored database before checking migrations. Compare counts for Risks, Records, Activity and Downloads, and verify the latest revision of each control. Keep the dump encrypted and access restricted. The initial migration assumes an empty Shield schema. Quarantine any unscoped prototype data until owners map it to units.
