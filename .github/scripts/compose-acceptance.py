"""Build, start and restart the production Compose topology on a disposable VM."""
import json
import os
from pathlib import Path
import secrets
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.request


def check(condition, reason):
    if not condition:
        raise RuntimeError(reason)


def run(*cmd, capture=False):
    result = subprocess.run(cmd, text=True, stdout=subprocess.PIPE if capture else None,
                            stderr=subprocess.PIPE if capture else None, check=True)
    return result.stdout.strip() if capture else None


def start():
    env = os.environ
    check(env.get("RUNNER_ENVIRONMENT") == "github-hosted" and env.get("RUNNER_OS") == "Linux",
          "Only run on a fresh GitHub-hosted Linux VM")
    check(env.get("GITHUB_EVENT_NAME") in ("pull_request", "workflow_dispatch"), "Unexpected event")
    project = "accept-" + secrets.token_hex(6)
    root = Path(tempfile.mkdtemp(dir=env["RUNNER_TEMP"]))
    run("git", "archive", "--format=zip", "--output=" + str(root / "app.zip"), "HEAD")
    run("unzip", "-q", str(root / "app.zip"), "-d", str(root / "app"))
    os.chdir(root / "app/deploy/docker")
    check(not Path(".env").exists(), "Archive contains environment settings")
    # Use Compose's process environment. Never put generated values in a build context.
    settings = dict(GHAYL_API_URL="http://localhost:8080", GHAYL_ADMIN_URL="http://localhost:8081",
                    GHAYL_DASHBOARD_URL="http://localhost:8082", GHAYL_S3_PUBLIC_URL="http://localhost:9000",
                    COMPOSE_PROFILES="mail-catcher", GHAYL_SMTP_HOST="mailpit", GHAYL_SMTP_PORT="1025",
                    HANGFIRE_USERNAME="localqa", RUSTFS_ACCESS_KEY=secrets.token_hex(10),
                    SEED_ADMIN_PASSWORD=secrets.token_hex(16) + "aA1!")
    for key in ("JWT_SIGNING_KEY", "HANGFIRE_PASSWORD", "POSTGRES_PASSWORD",
                "POSTGRES_APP_PASSWORD", "POSTGRES_MIGRATOR_PASSWORD", "REDIS_PASSWORD", "RUSTFS_SECRET_KEY"):
        settings[key] = secrets.token_hex(32)
    for key, value in settings.items():
        if key.endswith(("KEY", "PASSWORD")):
            print("::add-mask::" + value, flush=True)
    env.update(settings)
    env["COMPOSE_PROJECT_NAME"] = project
    env["COMPOSE_PARALLEL_LIMIT"] = "2"
    compose = ["docker", "compose", "--project-name", project, "--env-file", ".env.example"]

    def dc(*args, capture=False):
        return run(*compose, *args, capture=capture)

    dc("config", "--quiet")
    config = json.loads(dc("config", "--format", "json", capture=True))["services"]
    slug = json.loads(Path("../../product.json").read_text(encoding="utf8"))["slug"].removeprefix("ghayl-")
    for service, role, required, others in (
        ("api", "_app", "POSTGRES_APP_PASSWORD", ("POSTGRES_PASSWORD", "POSTGRES_MIGRATOR_PASSWORD")),
        ("migrator", "_migrator", "POSTGRES_MIGRATOR_PASSWORD", ("POSTGRES_PASSWORD", "POSTGRES_APP_PASSWORD")),
    ):
        values = config[service]["environment"]
        conn = values["DatabaseOptions__ConnectionString"]
        check("Username=" + slug + role + ";" in conn and settings[required] in conn,
              "Incorrect PostgreSQL identity for " + service)
        check(all(settings[key] not in json.dumps(config[service]) for key in others),
              "A database secret reached an unrelated service")
        check(values["HangfireOptions__SchemaManagedByMigrator"] == "true", "Runtime DDL is not allowed")
    scripts = Path("../../.github/scripts")
    if sys.argv[1:] == ["recover"]:
        dc("build", "config-check", "postgres", "rustfs", "rustfs-init")
        dc("up", "-d", "--no-build", "--pull", "never", "postgres", "rustfs")
        for _ in range(90):
            services = ("postgres", "rustfs")
            if all(run("docker", "inspect", "--format", "{{.State.Health.Status}}",
                       dc("ps", "-a", "-q", service, capture=True), capture=True) == "healthy"
                   for service in services):
                break
            time.sleep(2)
        else:
            raise RuntimeError("Recovery infrastructure timed out")
        dc("run", "--rm", "--no-deps", "-T", "--pull", "never", "rustfs-init")
        run(sys.executable, str(scripts / "paired-recovery.py"), "destination")
        return
    dc("build")
    dc("up", "-d", "--no-build", "--pull", "never")
    for service in ("config-check", "db-roles", "migrator", "db-grants", "rustfs-init"):
        container = dc("ps", "-a", "-q", service, capture=True)
        state = run("docker", "inspect", "--format", "{{.State.Status}} {{.State.ExitCode}}",
                    container, capture=True)
        check(state == "exited 0", service + " did not complete")
        print(service, state, flush=True)

    # Authenticate as the actual runtime user over TCP. A denied command must
    # fail specifically with insufficient_privilege, never a missing relation.
    client = ["exec", "-T", "-e", "PGPASSWORD", "postgres", "psql", "-h", "127.0.0.1",
              "-X", "-w", "-qAt", "-v", "ON_ERROR_STOP=1", "-v", "VERBOSITY=verbose",
              "-U", slug + "_app", "-d", "ghayl" + slug + "-db"]
    auth = dict(env, PGPASSWORD=settings["POSTGRES_APP_PASSWORD"])

    def attempt(statement):
        return subprocess.run([*compose, *client], capture_output=True, text=True, timeout=30,
                              env=auth, input="BEGIN; " + statement + "; ROLLBACK;")

    connected = attempt("SELECT current_user")
    check(connected.returncode == 0 and connected.stdout.strip() == slug + "_app", "Role login failed")
    forbidden = [
        "CREATE SCHEMA acceptance_ddl",
        "CREATE TABLE public.acceptance_ddl (id integer)",
        "CREATE TEMP TABLE acceptance_temp (id integer)",
        "SET ROLE " + slug + "_migrator",
        'DELETE FROM public."__EFMigrationsHistory" WHERE false',
        "DELETE FROM hangfire.schema WHERE false",
    ]
    for item in forbidden:
        denied = attempt(item)
        check(denied.returncode != 0 and "42501" in denied.stderr, "Expected denial for " + item)
    print("Runtime login passed and six unauthorized operations were denied", flush=True)

    def probe(port, path):
        url = "http://127.0.0.1:" + str(port) + path
        with urllib.request.urlopen(url, timeout=8) as response:
            check(response.status == 200 and response.geturl() == url, "Unexpected response")
            return response.read(1048576)

    def ready():
        for _ in range(60):
            try:
                probe(8080, "/health/ready")
                probe(9000, "/health")
                for port in (8081, 8082):
                    check(b"<html" in probe(port, "/").lower(), "Missing client")
                    client = "admin" if port == 8081 else "dashboard"
                    notices = Path("../../clients") / client / "public" / "THIRD-PARTY-NOTICES.txt"
                    check(probe(port, "/THIRD-PARTY-NOTICES.txt") == notices.read_bytes(),
                          "Incomplete third-party notices in " + client)
                    config = json.loads(probe(port, "/config.json"))
                    check(config["apiBase"] == settings["GHAYL_API_URL"], "Incorrect API origin")
                    check(not config.get("demoMode"), "Unexpected demo accounts")
                    if port == 8081:
                        check(config["dashboardUrl"] == settings["GHAYL_DASHBOARD_URL"], "Wrong dashboard")
                return
            except (OSError, urllib.error.URLError):
                time.sleep(3)
        raise RuntimeError("Compose readiness timeout")

    ready()
    print("Storage, API and both production clients ready", flush=True)
    dc("restart", "api", "dashboard", "admin")
    ready()
    for service in ("postgres", "redis", "rustfs", "mailpit", "api", "admin", "dashboard"):
        cid = dc("ps", "-q", service, capture=True)
        print(service, run("docker", "inspect", "--format", "{{.Image}}", cid, capture=True))
    print("Production containers ready after restart", flush=True)
    run(sys.executable, str(scripts / "verify-runtime.py"))
    run(sys.executable, str(scripts / "paired-recovery.py"), "source")


if __name__ == "__main__":
    try:
        start()
    except subprocess.CalledProcessError as exc:
        sys.exit("Container command failed with status " + str(exc.returncode))
