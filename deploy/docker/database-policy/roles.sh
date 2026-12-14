#!/bin/sh
set -eu
export LC_ALL=C
for secret in "$APP_SECRET" "$MIGRATOR_SECRET"; do
    case "$secret" in *[!a-zA-Z0-9]*) echo 'Invalid role secret format' >&2; exit 1 ;; esac
    if [ "${#secret}" -lt 32 ] || [ "${#secret}" -gt 128 ] || [ "$secret" = "$PGPASSWORD" ] || [ "$APP_SECRET" = "$MIGRATOR_SECRET" ]; then
        echo 'Set distinct generated database role passwords (32-128 alphanumeric characters)' >&2
        exit 1
    fi
done

# Do not accept misspelled opt-ins or let a terminal consume the password prompts.
case "${ADOPT_LEGACY:-false}" in
    true|false) export ADOPT_LEGACY="${ADOPT_LEGACY:-false}" ;;
    *) echo 'ADOPT_LEGACY must be true or false' >&2; exit 1 ;;
esac
if [ -t 0 ]; then
    echo 'Run this one-shot service without a terminal' >&2
    exit 1
fi

# psql hashes both passwords on the client. Keep them out of argv, SQL text and history.
# This one-shot service must run without a terminal.
printf '%s\n' "$MIGRATOR_SECRET" "$MIGRATOR_SECRET" "$APP_SECRET" "$APP_SECRET" |
    psql -X -w -v ON_ERROR_STOP=1 -f /policy/roles.sql
