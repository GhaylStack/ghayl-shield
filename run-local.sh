#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
for executable in dotnet node npm docker; do
  command -v "$executable" >/dev/null || { echo "Missing prerequisite: $executable" >&2; exit 1; }
done
docker info >/dev/null 2>&1 || { echo "Start a Docker engine running Linux containers." >&2; exit 1; }
for client in admin dashboard; do
  if [ ! -d "clients/$client/node_modules" ]; then
    npm ci --prefix "clients/$client"
  fi
done
exec dotnet run --project src/Host/GhaylShield.AppHost --launch-profile https
