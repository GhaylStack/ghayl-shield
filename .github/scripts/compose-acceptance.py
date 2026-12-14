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
    env["COMPOSE_PARALLEL_LIMIT"] = "2"
    compose = ["docker", "compose", "--project-name", project, "--env-file", ".env.example"]

    def dc(*args, capture=False):
        return run(*compose, *args, capture=capture)

    services = set(dc("config", "--services", capture=True).splitlines())
    required = {"postgres", "redis", "rustfs", "mailpit", "api", "admin", "dashboard",
                "config-check", "migrator", "rustfs-init"}
    check(required <= services, "Missing required Compose service")
    # The base stack runs a single migrator. A split-role deployment must
    # also complete provisioning and grants before it can pass this check.
    roles = services & {"db-roles", "db-grants"}
    check(len(roles) in (0, 2), "Incomplete database role configuration")
    if not roles:
        print("::warning::Shared database identity. Review runtime privileges before deployment.")
    steps = ["config-check", "migrator", "rustfs-init"] + sorted(roles)
    dc("config", "--quiet")
    dc("build")
    dc("up", "-d", "--no-build", "--pull", "never")
    for service in steps:
        container = dc("ps", "-a", "-q", service, capture=True)
        state = run("docker", "inspect", "--format", "{{.State.Status}} {{.State.ExitCode}}",
                    container, capture=True)
        check(state == "exited 0", service + " did not complete")
        print(service, state, flush=True)

    def probe(port, path):
        url = "http://127.0.0.1:" + str(port) + path
        with urllib.request.urlopen(url, timeout=8) as response:
            check(response.status == 200 and response.geturl() == url, "Unexpected response")
            return response.read(65536)

    def ready():
        for _ in range(60):
            try:
                probe(8080, "/health/ready")
                probe(9000, "/health")
                for port in (8081, 8082):
                    check(b"<html" in probe(port, "/").lower(), "Missing client")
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
    print("Production containers ready after restart")


if __name__ == "__main__":
    try:
        start()
    except subprocess.CalledProcessError as exc:
        sys.exit("Container command failed with status " + str(exc.returncode))
