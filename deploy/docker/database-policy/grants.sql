BEGIN;
SET LOCAL search_path = pg_catalog;
DO $grants$
DECLARE
    s text;
BEGIN
    IF current_database() <> 'ghaylshield-db' OR current_user <> 'shield_migrator' THEN
        RAISE EXCEPTION 'Unexpected grant identity or database';
    END IF;
    FOREACH s IN ARRAY ARRAY['audit','billing','catalog','chat','files','framework','hangfire',
      'identity','notifications','organizations','shield','tenant','tickets','webhooks','workflows']
    LOOP
        EXECUTE format('GRANT USAGE ON SCHEMA %I TO shield_app',s);
        EXECUTE format('GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA %I TO shield_app',s);
        EXECUTE format('GRANT USAGE ON ALL SEQUENCES IN SCHEMA %I TO shield_app',s);
    END LOOP;
END
$grants$;
GRANT SELECT ON public."__EFMigrationsHistory" TO shield_app;
REVOKE DELETE ON shield."Records" FROM shield_app;
REVOKE DELETE ON shield."Risks" FROM shield_app;
REVOKE UPDATE, DELETE ON shield."Activity" FROM shield_app;
REVOKE UPDATE, DELETE ON shield."Downloads" FROM shield_app;
-- Block direct edits to the domain journals. Existing foreign-key cascades are unchanged.
REVOKE UPDATE, DELETE ON organizations."History", workflows."Decisions",
  billing."WalletTransactions", tickets."SlaHistory" FROM shield_app;
-- The retention job deletes expired records but never changes an existing audit record.
REVOKE UPDATE ON audit."AuditRecords" FROM shield_app;
REVOKE INSERT, UPDATE, DELETE ON hangfire.schema FROM shield_app;
\ir verify.sql
COMMIT;
