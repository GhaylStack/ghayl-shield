"""Move one synthetic product record and one private file between fresh test VMs.

Only the record belonging to this run and the synthetic text object may cross
the job boundary. A full dump and account tables stay on the source machine.
"""
import base64
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import time
import zlib

TABLES = {
    "projects": 'projects."Workspaces"', "geo": 'geo."Workspaces"',
    "assets": 'assets."Records"', "insight": 'insight."Records"', "shield": 'shield."Records"',
    "flow": 'workflows."Requests"', "docs": 'workflows."Requests"', "studio": 'workflows."Requests"',
}


def require(condition, message):
    if not condition:
        raise RuntimeError(message)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def call(*args, body=None):
    result = subprocess.run(["docker", "compose", "--env-file", ".env.example",
                             "--project-name", os.environ["COMPOSE_PROJECT_NAME"], *args],
                            input=body, capture_output=True, timeout=150)
    require(result.returncode == 0, "Recovery tool failed: " + args[0])
    return result.stdout


def sql(query):
    return call("exec", "-T", "postgres", "psql", "-X", "-w", "-qAt", "-v", "ON_ERROR_STOP=1",
                "-U", owner, "-d", owner + "-db", body=query.encode()).strip()


def check_fixture(proof):
    require(proof["table"] == TABLES[slug], "Wrong product record")
    marker = proof["marker"]
    require(re.fullmatch(r"QA[0-9A-F]{12}", marker), "Invalid marker")
    obj = base64.b64decode(proof["object"], validate=True)
    require(obj == f"Ghayl synthetic recovery {marker}\n".encode(), "Unexpected object")
    return marker, obj


def source():
    proof = json.loads((Path(os.environ["RUNNER_TEMP"]) / "ghayl-proof.json").read_text(encoding="utf8"))
    require(set(proof) == {"table", "marker", "object"}, "Unexpected fixture fields")
    marker, obj = check_fixture(proof)
    row = sql(f"""SELECT row_to_json(t)::text FROM {TABLES[slug]} t
                  WHERE strpos(row_to_json(t)::text, '{marker}') > 0;""")
    require(marker.encode() in row and isinstance(json.loads(row), dict), "Expected one synthetic row")
    require(not re.search(rb'password|signingkey|connectionstring|refresh_token|bearer |access_token|private key',
                          row, re.I), "Do not transfer sensitive fields")
    require(not any(os.environ[k].encode() in row for k in ("JWT_SIGNING_KEY", "SEED_ADMIN_PASSWORD",
            "POSTGRES_APP_PASSWORD", "POSTGRES_PASSWORD", "POSTGRES_MIGRATOR_PASSWORD",
            "RUSTFS_SECRET_KEY", "REDIS_PASSWORD")), "Unexpected private value")
    proof.update(row=base64.b64encode(row).decode(), run=os.environ["GITHUB_RUN_ID"],
                 source=digest(Path("/proc/sys/kernel/random/boot_id").read_bytes()),
                 recordDigest=digest(row), objectDigest=digest(obj))
    payload = base64.b64encode(zlib.compress(json.dumps(proof).encode())).decode()
    require(len(payload) < 60000, "Unexpected fixture size")
    with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf8") as output:
        output.write("fixture=" + payload + "\n")
        output.write("digest=" + digest(payload.encode()) + "\n")
    print("Synthetic product row and file prepared for independent recovery")


def destination():
    payload = os.environ["RECOVERY_INPUT"]
    require(len(payload) < 60000 and digest(payload.encode()) == os.environ["RECOVERY_DIGEST"],
            "Recovery payload mismatch")
    proof = json.loads(zlib.decompress(base64.b64decode(payload, validate=True)))
    require(proof["run"] == os.environ["GITHUB_RUN_ID"], "Wrong workflow run")
    require(proof["source"] != digest(Path("/proc/sys/kernel/random/boot_id").read_bytes()),
            "Recovery must use a separate booted VM")
    marker, obj = check_fixture(proof)
    row = base64.b64decode(proof["row"], validate=True)
    require(marker.encode() in row and digest(row) == proof["recordDigest"]
            and digest(obj) == proof["objectDigest"], "Damaged recovery data")
    require(isinstance(json.loads(row), dict), "Invalid product record")
    # Load into an isolated recovery table. Never evaluate SQL supplied by another job.
    packed = base64.b64encode(row).decode()
    sql(f"""BEGIN;
        CREATE SCHEMA restore_drill;
        CREATE TABLE restore_drill.records (id text PRIMARY KEY, original bytea NOT NULL,
                                             CHECK (jsonb_typeof(convert_from(original,'UTF8')::jsonb)='object'));
        INSERT INTO restore_drill.records VALUES ('{marker}',decode('{packed}','base64'));
        COMMIT;""")
    key = "s3://" + owner + "-uploads/private/acceptance/" + marker + ".txt"

    def aws(src, dst, data=None):
        return call("run", "--no-deps", "--pull", "never", "--rm", "-T", "--entrypoint", "aws",
                    "rustfs-init", "--endpoint-url", "http://rustfs:9000", "s3", "cp",
                    "--only-show-errors", src, dst, body=data)

    def check_pair():
        require(sql(f"""SELECT encode(sha256(original),'hex') FROM restore_drill.records
                    WHERE id='{marker}' AND strpos(convert_from(original,'UTF8'),'{marker}')>0;""")
                == proof["recordDigest"].encode(), "Recovered record did not match")
        require(digest(aws(key, "-")) == proof["objectDigest"], "Recovered file did not match")

    aws("-", key, obj)
    check_pair()
    call("restart", "postgres", "rustfs")
    for _ in range(60):
        try:
            check_pair()
            break
        except RuntimeError:
            time.sleep(2)
    else:
        raise RuntimeError("Restored pair missing after restart")
    sql("""INSERT INTO restore_drill.records VALUES ('after-restart',convert_to('{}','UTF8'));""")
    require(sql("SELECT count(*) FROM restore_drill.records;") == b"2", "Recovery write failed")
    print("Separate VM recovered one product record and one object, matched hashes after restart and wrote a new row")


if __name__ == "__main__":
    try:
        require(os.environ.get("RUNNER_ENVIRONMENT") == "github-hosted"
                and os.environ.get("RUNNER_OS") == "Linux"
                and re.fullmatch(r"accept-[0-9a-f]{12}", os.environ["COMPOSE_PROJECT_NAME"])
                and Path.cwd().parts[-3:] == ("app", "deploy", "docker")
                and Path.cwd().parents[3] == Path(os.environ["RUNNER_TEMP"]).resolve()
                and not Path(".env").exists(), "Disposable test project required")
        slug = json.loads(Path("../../product.json").read_text(encoding="utf8"))["slug"].removeprefix("ghayl-")
        owner = "ghayl" + slug
        {"source": source, "destination": destination}[sys.argv[1]]()
    except RuntimeError as error:
        sys.exit(str(error))
    except Exception as error:
        sys.exit("Paired recovery check failed: " + type(error).__name__)
