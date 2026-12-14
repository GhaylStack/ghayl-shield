#!/usr/bin/env bash
# Only exercise seeded accounts inside this job's disposable GitHub-hosted VM.
set -euo pipefail
[[ "${RUNNER_ENVIRONMENT:-}" == github-hosted && "${RUNNER_OS:-}" == Linux ]]
[[ "${GITHUB_EVENT_NAME:-}" == pull_request && -n "${RUNNER_TEMP:-}" ]]
root="$(mktemp -d "$RUNNER_TEMP/acceptance.XXXXXXXX")"
git archive --format=zip --output="$root/source.zip" HEAD
unzip -q "$root/source.zip" -d "$root/app"
cd "$root/app"
test ! -e .git
test -s LICENSE
test -s NOTICE
test -s THIRD-PARTY-NOTICES.md
test -s run-local.sh
for port in 7030 5173 5174; do
  if ss -H -ltn "sport = :$port" | grep -q .; then
    echo "Expected an unused local port $port" >&2
    exit 1
  fi
done
for client in admin dashboard; do
  test ! -e "clients/$client/node_modules"
  npm ci --prefix "clients/$client" --no-audit --no-fund
done
(cd clients/admin && npx --no-install playwright install --with-deps chromium)

# Trust only this process's development certificate in addition to the system roots.
dotnet dev-certs https
dotnet dev-certs https --export-path "$root/localhost.crt" --format PEM
cat /etc/ssl/certs/ca-certificates.crt "$root/localhost.crt" > "$root/trust.pem"
export SSL_CERT_FILE="$root/trust.pem" NODE_EXTRA_CA_CERTS="$root/localhost.crt"
export LocalResources__Prefix="qa-$GITHUB_RUN_ID-$GITHUB_RUN_ATTEMPT"
export LocalResources__Lifetime=Session ASPIRE_DASHBOARD_BROWSER_DISABLED=true
export GHAYL_WEB_HTTPS=false
bash run-local.sh > "$root/host.log" 2>&1 &
host=$!
trap 'kill "$host" 2>/dev/null || true' EXIT
for attempt in {1..160}; do
  if ! kill -0 "$host" 2>/dev/null; then break; fi
  if curl --cacert "$root/localhost.crt" --max-time 5 -fs https://localhost:7030/health/ready >/dev/null &&
     curl --max-time 5 -fs http://localhost:5173/ >/dev/null &&
     curl --max-time 5 -fs http://localhost:5174/ >/dev/null; then
    node .github/scripts/check-live-login.cjs
    exit 0
  fi
  if (( attempt % 12 == 0 )); then
    docker ps -a --format '{{.Names}} {{.Status}}'
    df -h "$root"
  fi
  sleep 5
done
# Never upload AppHost output, dashboard links, storage keys, cookies or token responses.
grep -Eo '([A-Z]{2,}[0-9]{4,}|[A-Za-z]+Exception|No space left on device)' "$root/host.log" | sort -u || true
echo 'The archive did not reach readiness.' >&2
exit 1
