#!/bin/sh
# Offline fixtures only. Never source the operator's .env.
set -eu
dir=$(dirname "$0")
check=$dir/check-environment.sh

# Compare the metadata in the final scratch stage with the pinned base and Compose.
version=$(sed -n 's|^FROM valkey/valkey:\([0-9.]*\)-alpine@sha256:.*|\1|p' "$dir/Dockerfile")
metadata=$(sed -n 's|^[[:space:]]*VALKEY_VERSION="\([^"]*\)".*|\1|p' "$dir/Dockerfile")
tag=$(sed -n 's|^  image: .*valkey-alpine:\([0-9.]*\)-local.*|\1|p' "$dir/../docker-compose.yml")
if [ -z "$version" ] || [ "$version" != "$metadata" ] || [ "$version" != "$tag" ]; then
  echo 'Valkey version mismatch between base, final stage and Compose' >&2
  exit 1
fi

run() {
  env -i PATH="$PATH" GHAYL_CHECK_HTTPS=1 \
    GHAYL_API_DOMAIN=api.test GHAYL_API_URL=https://api.test \
    GHAYL_ADMIN_DOMAIN=admin.test GHAYL_ADMIN_URL=https://admin.test \
    GHAYL_DASHBOARD_DOMAIN=app.test GHAYL_DASHBOARD_URL=https://app.test \
    GHAYL_S3_DOMAIN=files.test GHAYL_S3_PUBLIC_URL=https://files.test \
    "$@" sh "$check"
}
reject() {
  expected=$1
  shift
  if output=$(run "$@" 2>&1); then
    echo "Expected rejection for $expected" >&2
    exit 1
  fi
  case "$output" in
    *".test"*|*"sentinel"*|*"https://"*) echo 'Diagnostic exposed a value' >&2; exit 1 ;;
    *"$expected"*) ;;
    *) echo "Missing diagnostic for $expected" >&2; exit 1 ;;
  esac
}

run
run GHAYL_API_URL=HTTPS://API.TEST:8443/ GHAYL_ADMIN_URL=https://admin.test:443
run GHAYL_DASHBOARD_URL= FSH_DASHBOARD_URL=https://app.test GHAYL_S3_PORT=9450
run GHAYL_CHECK_HTTPS=0 GHAYL_API_URL=http://localhost:8080 GHAYL_S3_PUBLIC_URL=https://external.test/prefix
reject GHAYL_API_URL GHAYL_API_URL=https://other.test
reject GHAYL_ADMIN_URL GHAYL_ADMIN_URL=http://admin.test
reject GHAYL_DASHBOARD_URL GHAYL_DASHBOARD_URL= FSH_DASHBOARD_URL=https://app.test.extra.test
reject GHAYL_S3_PUBLIC_URL GHAYL_S3_PUBLIC_URL=https://files.test/sentinel
reject GHAYL_ADMIN_DOMAIN GHAYL_ADMIN_DOMAIN=API.test GHAYL_ADMIN_URL=https://api.test
reject GHAYL_API_DOMAIN GHAYL_API_DOMAIN=https://api.test
reject GHAYL_API_URL GHAYL_API_URL=https://api.test:0
reject GHAYL_API_URL GHAYL_API_URL=https://api.test:65536
reject GHAYL_API_URL GHAYL_API_URL=https://api.test:443/path
reject GHAYL_API_URL GHAYL_API_URL=https://api.test:abc
reject GHAYL_API_URL GHAYL_API_URL=https://api.test@other.test
reject GHAYL_S3_PUBLIC_URL GHAYL_S3_PUBLIC_URL=
reject GHAYL_SMTP_PASSWORD GHAYL_CHECK_HTTPS=0 GHAYL_SMTP_PASSWORD=sentinel FSH_SMTP_PASSWORD=different
echo "Valkey metadata, HTTPS origin and legacy alias checks passed"
