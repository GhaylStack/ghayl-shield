\getenv adopt ADOPT_LEGACY
BEGIN;
SET LOCAL search_path = pg_catalog;
SET LOCAL lock_timeout = '10s';
SET LOCAL password_encryption = 'scram-sha-256';
SELECT set_config('ghayl.adopt', :'adopt', true);
DO $roles$
DECLARE
    r text;
    s text;
    item record;
    namespaces text[] := ARRAY['audit','billing','catalog','chat','files','framework','hangfire',
      'identity','notifications','organizations','shield','tenant','tickets','webhooks','workflows'];
    legacy boolean := current_setting('ghayl.adopt') = 'true';
BEGIN
    IF current_database() <> 'ghaylshield-db' OR current_user <> 'ghaylshield' THEN
        RAISE EXCEPTION 'Expected dedicated Shield Compose database';
    END IF;
    IF NOT EXISTS (SELECT FROM pg_database WHERE datname=current_database()
                   AND datdba=current_user::regrole) THEN
        RAISE EXCEPTION 'Expected a dedicated database owned by the bootstrap login';
    END IF;
    FOREACH r IN ARRAY ARRAY['shield_migrator','shield_app'] LOOP
        IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = r) THEN
            EXECUTE format('CREATE ROLE %I LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS', r);
            EXECUTE format('COMMENT ON ROLE %I IS %L', r, 'Ghayl Shield Compose role v1');
        ELSIF EXISTS (
            SELECT FROM pg_roles WHERE rolname = r AND (
                shobj_description(oid, 'pg_authid') IS DISTINCT FROM 'Ghayl Shield Compose role v1'
                OR rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls OR NOT rolcanlogin
                OR EXISTS (SELECT FROM pg_db_role_setting WHERE setrole=pg_roles.oid)
                OR EXISTS (SELECT FROM pg_auth_members WHERE member = pg_roles.oid OR roleid = pg_roles.oid)
            )
        ) THEN
            RAISE EXCEPTION 'Unexpected role or membership for %. Stop and review before adopting.', r;
        END IF;
    END LOOP;

    -- A managed login cannot double as a database owner, even on a reused cluster.
    IF EXISTS (SELECT FROM pg_database WHERE datdba IN ('shield_app'::regrole,'shield_migrator'::regrole))
       OR EXISTS (SELECT FROM pg_namespace WHERE nspowner='shield_app'::regrole)
       OR EXISTS (SELECT FROM pg_class WHERE relowner='shield_app'::regrole)
       OR EXISTS (SELECT FROM pg_proc WHERE proowner='shield_app'::regrole)
    THEN
        RAISE EXCEPTION 'Unexpected runtime ownership. Stop and review before adopting.';
    END IF;

    -- Adopt only this product's namespaces on a dedicated instance, after operator opt-in.
    FOREACH s IN ARRAY namespaces LOOP
        IF EXISTS (SELECT FROM pg_namespace WHERE nspname=s AND nspowner <> 'shield_migrator'::regrole) THEN
            IF NOT legacy OR NOT EXISTS (SELECT FROM pg_namespace WHERE nspname=s AND nspowner='ghaylshield'::regrole) THEN
                RAISE EXCEPTION 'Review ownership and backup before adopting legacy schema %', s;
            END IF;
            EXECUTE format('ALTER SCHEMA %I OWNER TO shield_migrator',s);
        END IF;
    END LOOP;

    FOR item IN
        SELECT n.nspname AS ns,c.relname AS name,c.relkind AS kind,c.relowner AS owner
        FROM pg_class c JOIN pg_namespace n ON c.relnamespace=n.oid
        WHERE (n.nspname=ANY(namespaces) OR (n.nspname='public' AND c.relname='__EFMigrationsHistory'))
          AND c.relkind IN ('r','p','S') AND c.relowner <> 'shield_migrator'::regrole
        ORDER BY c.relkind='S'
    LOOP
        IF NOT legacy OR item.owner <> 'ghaylshield'::regrole THEN
            RAISE EXCEPTION 'Unapproved owner for %.%',item.ns,item.name;
        END IF;
        EXECUTE format('ALTER %s %I.%I OWNER TO shield_migrator',
          CASE WHEN item.kind='S' THEN 'SEQUENCE' ELSE 'TABLE' END, item.ns,item.name);
    END LOOP;
END
$roles$;
REVOKE ALL ON DATABASE "ghaylshield-db" FROM PUBLIC;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT CONNECT, CREATE ON DATABASE "ghaylshield-db" TO shield_migrator;
GRANT CONNECT ON DATABASE "ghaylshield-db" TO shield_app;
GRANT CREATE, USAGE ON SCHEMA public TO shield_migrator;
GRANT USAGE ON SCHEMA public TO shield_app;
\password shield_migrator
\password shield_app
COMMIT;
