"""Exercise this checkout's ephemeral hosted Compose stack. No remote targets or saved dumps."""
import base64
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timedelta, timezone
import http.client
import json
import os
from pathlib import Path
import re
import secrets
import subprocess
import sys
import time
import uuid

PRODUCT = "shield"
TABLE = 'shield."Records"'
ROUTE = "/api/v1/shield/records"
OWNER = "ghayl" + PRODUCT
SOURCE = OWNER + "-db"
APP = PRODUCT + "_app"
ENV = os.environ


def require(ok, message):
    if not ok:
        raise RuntimeError(message)


def command(*args, body=None, extra=None):
    # Keep Compose diagnostics, database contents and runtime configuration out of CI logs.
    return subprocess.run(args, input=body, stdout=subprocess.PIPE, stderr=subprocess.PIPE,
                          env={**ENV, **(extra or {})}, timeout=180, check=True).stdout


def compose(*args, **kwargs):
    return command("docker", "compose", "--project-name", ENV["COMPOSE_PROJECT_NAME"],
                   "--env-file", ".env.example", *args, **kwargs)


def guard():
    require(sys.platform == "linux" and ENV.get("GITHUB_ACTIONS") == "true"
            and ENV.get("RUNNER_ENVIRONMENT") == "github-hosted" and ENV.get("RUNNER_OS") == "Linux"
            and ENV.get("GITHUB_EVENT_NAME") in ("pull_request", "workflow_dispatch"),
            "Disposable hosted Linux runner required")
    cwd = Path.cwd().resolve()
    require(cwd.parts[-3:] == ("app", "deploy", "docker")
            and cwd.parents[3] == Path(ENV["RUNNER_TEMP"]).resolve()
            and not Path(".env").exists() and Path(".env.example").is_file()
            and not any(ENV.get(k) for k in ("COMPOSE_FILE", "DOCKER_HOST", "DOCKER_CONTEXT"))
            and re.fullmatch(r"accept-[0-9a-f]{12}", ENV["COMPOSE_PROJECT_NAME"])
            and re.fullmatch(r"[0-9a-f]{32}aA1!", ENV["SEED_ADMIN_PASSWORD"])
            and re.fullmatch(r"[0-9a-f]{64}", ENV["POSTGRES_APP_PASSWORD"])
            and ENV["GHAYL_API_URL"] == "http://localhost:8080"
            and ENV["GHAYL_S3_PUBLIC_URL"] == "http://localhost:9000", "Unexpected acceptance environment")
    require(command("docker", "context", "inspect", "--format", "{{.Endpoints.docker.Host}}").strip()
            == b"unix:///var/run/docker.sock", "Local Docker required")
    for service, port in (("api", "8080"), ("rustfs", "9000")):
        require(compose("port", service, port).strip() == f"127.0.0.1:{port}".encode(),
                "Expected a dedicated loopback binding")
    require(f"DatabaseOptions__ConnectionString={connection(SOURCE)}" in container_env(
            compose("ps", "-q", "api").decode().strip()), "Expected dedicated application role")


def connection(db):
    return (f"Host=postgres;Database={db};Username={APP};Password={ENV['POSTGRES_APP_PASSWORD']};"
            "GSS Encryption Mode=Disable")


def container_env(cid):
    require(re.fullmatch("[0-9a-f]{64}", cid), "Unexpected container identifier")
    return json.loads(command("docker", "inspect", "--format", "{{json .Config.Env}}", cid))


class Api:
    def __init__(self, port):
        self.port = port
        self.headers = {"tenant": "root", "X-Ghayl-App": "admin", "Content-Type": "application/json",
                        "Accept-Language": "en-US"}

    def call(self, path, data=None, status=200, method=None):
        http_conn = http.client.HTTPConnection("127.0.0.1", self.port, timeout=30)
        try:
            http_conn.request(method or ("GET" if data is None else "POST"), path,
                              None if data is None else json.dumps(data), self.headers)
            res = http_conn.getresponse()
            require(res.status == status, f"HTTP {res.status}, expected {status} on {path.split('?')[0].split('/')[-1]}")
            if status < 300 and res.getheader("Content-Type", "").startswith("application/json"):
                return json.loads(res.read(2**20))
        finally:
            http_conn.close()

    def login(self, tenant, email, password):
        self.headers.pop("Authorization", None)
        self.headers["tenant"] = tenant
        self.call(ROUTE, status=401)
        result = self.call("/api/v1/identity/token/issue", dict(email=email, password=password))
        self.headers["Authorization"] = "Bearer " + result["accessToken"]

    def ready(self):
        for _ in range(60):
            try:
                self.call("/health/ready")
                return
            except (OSError, http.client.HTTPException, RuntimeError):
                time.sleep(2)
        raise RuntimeError("API readiness timeout")


def concurrent_reads(read, expected):
    # Four readers share the same authenticated headers. Each request opens its own connection.
    def timed(_):
        start = time.perf_counter()
        require(read() == expected, "Concurrent read mismatch")
        return (time.perf_counter() - start) * 1000

    with ThreadPoolExecutor(max_workers=4) as workers:
        samples = sorted(workers.map(timed, range(20)))
    print(f"20 authenticated reads, 4 workers, p95 {samples[18]:.1f} ms, max {samples[-1]:.1f} ms", flush=True)


def create(api, marker):
    # This product forbids records in the platform tenant. Provision a real shared-database tenant.
    api.call(ROUTE, status=403)
    tenant = "test" + secrets.token_hex(5)
    email = tenant + "-admin@example.com"
    password = secrets.token_hex(16) + "aA1!"
    api.call("/api/v1/tenants", dict(id=tenant, name="Test " + tenant, adminEmail=email,
             adminPassword=password, issuer=tenant + ".issuer"), 201)
    for _ in range(90):
        state = api.call("/api/v1/tenants/" + tenant + "/provisioning")["status"]
        if state == "Completed":
            break
        require(state != "Failed", "Synthetic tenant provisioning failed")
        time.sleep(1)
    else:
        raise RuntimeError("Tenant provisioning timeout")
    api.login(tenant, email, password)
    org = "/api/v1/organizations/"
    kind = api.call(org + "types", dict(name="Type-" + marker))
    unit = api.call(org + "units", dict(typeId=kind, name="Synthetic unit", code=uuid.uuid4().hex))
    identity = "/api/v1/identity/"
    secret = secrets.token_hex(16) + "aA1!"
    reviewer = api.call(identity + "register", dict(firstName="Test", lastName="Reviewer",
                        userName=marker, email=marker + "@example.com", password=secret,
                        confirmPassword=secret), 201)["userId"]
    role = api.call(identity + "roles", dict(id="", name=marker, description="Synthetic reviewer"))
    permissions = ["Permissions.Shield.Records." + action for action in ("View", "Manage")]
    api.call(identity + role["id"] + "/permissions", dict(roleId=role["id"], permissions=permissions), method="PUT")
    api.call(identity + "users/" + reviewer + "/roles",
             dict(userId=reviewer, userRoles=[dict(roleName=marker, enabled=True)]))
    for permission in permissions:
        api.call(org + "units/" + unit + "/grants", dict(id=unit, userId=reviewer, permission=permission,
                 validFromUtc=(datetime.now(timezone.utc) - timedelta(minutes=1)).isoformat()))
    path = ROUTE
    payload = dict(code=marker, version=0, action="create", unitId=unit, reviewer=reviewer,
                   riskCode="R1", control="Quarterly review", text="Synthetic risk", due="2031-04-03")
    api.call(path, payload)

    def read(client):
        rows = [r for r in client.call(path)["items"] if r["code"] == marker]
        require(len(rows) == 1 and rows[0]["version"] == 1, "Expected one new record")
        return rows[0]

    expected = read(api)
    concurrent_reads(lambda: read(api), expected)

    def verify(client, recovered=False):
        client.ready()
        client.login(tenant, email, password)
        client.headers["Accept-Language"] = "ar-OM"
        require(read(client) == expected, "Tenant record changed")
        if recovered:
            other = "QA" + secrets.token_hex(6).upper()
            client.call(path, dict(payload, code=other, riskCode="R2"))
            rows = [r for r in client.call(path)["items"] if r["code"] == other]
            require(len(rows) == 1 and rows[0]["version"] == 1, "Recovered write missing")
            return other
    return verify


def sql(database, query):
    return compose("exec", "-T", "postgres", "psql", "-X", "-w", "-v", "ON_ERROR_STOP=1",
                   "-U", OWNER, "-d", database, "-Atc", query).strip()


def verify_database(db, marker):
    schema = TABLE.split(".")[0]
    result = sql(db, f"""
        SELECT current_database() = '{db}' AND has_database_privilege('{APP}', '{db}', 'CONNECT')
            AND NOT has_database_privilege('{APP}', '{db}', 'CREATE')
            AND NOT has_schema_privilege('{APP}', '{schema}', 'CREATE')
            AND has_schema_privilege('{APP}', '{schema}', 'USAGE')
            AND has_table_privilege('{APP}', '{TABLE}', 'SELECT')
            AND (SELECT count(*) FROM {TABLE} t WHERE strpos(row_to_json(t)::text, '{marker}') > 0) = 1
    """)
    require(result == b"t", "Record or role boundary failed")


def recover(marker, verify):
    verify_database(SOURCE, marker)
    dump = compose("exec", "-T", "postgres", "pg_dump", "--format=custom", "-U", OWNER, "-d", SOURCE)
    require(dump.startswith(b"PGDMP"), "Expected a custom database backup")
    db = "recovery" + secrets.token_hex(8)
    compose("exec", "-T", "postgres", "createdb", "-U", OWNER, "-O", OWNER, "-T", "template0", db)
    # Same temporary cluster, separate fresh database. Retain schema owners and object grants.
    sql(db, f"REVOKE ALL ON DATABASE {db} FROM PUBLIC; GRANT CONNECT ON DATABASE {db} TO {APP}, {PRODUCT}_migrator")
    compose("exec", "-T", "postgres", "pg_restore", "-U", OWNER, "-d", db,
            "--exit-on-error", "--single-transaction", body=dump)
    verify_database(db, marker)
    print("Logical restore and application role verified", flush=True)
    settings = {"DatabaseOptions__ConnectionString": connection(db), "CachingOptions__KeyPrefix": db}
    cid = compose("run", "--no-deps", "--pull", "never", "--rm", "-d", "-p", "127.0.0.1::8080",
                  "-e", "DatabaseOptions__ConnectionString", "-e", "CachingOptions__KeyPrefix",
                  "api", extra=settings).decode().strip()
    require(re.fullmatch("[0-9a-f]{64}", cid), "Recovery API did not start")
    try:
        values = container_env(cid)
        require(all(f"{k}={v}" in values for k, v in settings.items()), "Recovery overrides missing")
        binding = command("docker", "port", cid, "8080/tcp").decode().strip()
        require(re.fullmatch(r"127\.0\.0\.1:\d+", binding), "Unexpected recovery binding")
        other = verify(Api(int(binding.split(":")[1])), recovered=True)
        verify_database(db, other)
        require(sql(SOURCE, f"SELECT count(*) FROM {TABLE} t WHERE strpos(row_to_json(t)::text, '{other}') > 0")
                == b"0", "Recovery write reached the original database")
        require(sql(db, f"SELECT EXISTS (SELECT FROM pg_stat_activity WHERE datname='{db}' AND usename='{APP}')")
                == b"t", "Missing recovery application connection")
    finally:
        command("docker", "stop", cid)
    # The entire disposable project, including this second database, expires with the hosted VM.


def storage(marker):
    body = f"Ghayl synthetic recovery {marker}\n".encode()
    key = f"{OWNER}-uploads/private/acceptance/{marker}.txt"
    def aws(src, dst, stdin=None):
        return compose("run", "--no-deps", "--pull", "never", "--rm", "-T", "--entrypoint", "aws",
                       "rustfs-init", "--endpoint-url", "http://rustfs:9000", "s3", "cp",
                       "--only-show-errors", src, dst, body=stdin)
    aws("-", "s3://" + key, body)
    require(aws("s3://" + key, "-") == body, "Private object mismatch")
    Api(9000).call("/" + key, status=403)
    return base64.b64encode(body).decode()


def main():
    guard()
    marker = "QA" + secrets.token_hex(6).upper()
    api = Api(8080)
    api.login("root", "admin@root.com", ENV["SEED_ADMIN_PASSWORD"])
    print("Anonymous product request denied and administrator authenticated", flush=True)
    verify = create(api, marker)
    print("Synthetic product record persisted", flush=True)
    compose("restart", "api")
    verify(Api(8080))
    print("Authenticated read after API restart passed", flush=True)
    recover(marker, verify)
    print("Authenticated read and new write on recovered database passed", flush=True)
    obj = storage(marker)
    with (Path(ENV["RUNNER_TEMP"]) / "ghayl-proof.json").open("x", encoding="utf-8") as out:
        json.dump(dict(marker=marker, table=TABLE, object=obj), out)
    print("Private object round trip and anonymous denial passed")


if __name__ == "__main__":
    try:
        main()
    except RuntimeError as error:
        sys.exit(str(error))
    except Exception as error:
        # Never print response bodies, process arguments, credentials or the logical backup.
        sys.exit("Runtime acceptance failed: " + type(error).__name__)
