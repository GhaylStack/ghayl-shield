#!/bin/sh
set -eu

check_alias() {
  if [ -n "$2" ] && [ -n "$3" ] && [ "$2" != "$3" ]; then
    printf 'Conflicting settings: GHAYL_%s and FSH_%s\n' "$1" "$1" >&2
    exit 1
  fi
}

check_alias ADMIN_INACTIVITY_IDLE_MS "${GHAYL_ADMIN_INACTIVITY_IDLE_MS:-}" "${FSH_ADMIN_INACTIVITY_IDLE_MS:-}"
check_alias ADMIN_PORT "${GHAYL_ADMIN_PORT:-}" "${FSH_ADMIN_PORT:-}"
check_alias ADMIN_URL "${GHAYL_ADMIN_URL:-}" "${FSH_ADMIN_URL:-}"
check_alias API_PORT "${GHAYL_API_PORT:-}" "${FSH_API_PORT:-}"
check_alias API_URL "${GHAYL_API_URL:-}" "${FSH_API_URL:-}"
check_alias DASHBOARD_INACTIVITY_IDLE_MS "${GHAYL_DASHBOARD_INACTIVITY_IDLE_MS:-}" "${FSH_DASHBOARD_INACTIVITY_IDLE_MS:-}"
check_alias DASHBOARD_PORT "${GHAYL_DASHBOARD_PORT:-}" "${FSH_DASHBOARD_PORT:-}"
check_alias DASHBOARD_URL "${GHAYL_DASHBOARD_URL:-}" "${FSH_DASHBOARD_URL:-}"
check_alias DEFAULT_LANGUAGE "${GHAYL_DEFAULT_LANGUAGE:-}" "${FSH_DEFAULT_LANGUAGE:-}"
check_alias DEFAULT_TENANT "${GHAYL_DEFAULT_TENANT:-}" "${FSH_DEFAULT_TENANT:-}"
check_alias INACTIVITY_WARNING_MS "${GHAYL_INACTIVITY_WARNING_MS:-}" "${FSH_INACTIVITY_WARNING_MS:-}"
check_alias MAILPIT_PORT "${GHAYL_MAILPIT_PORT:-}" "${FSH_MAILPIT_PORT:-}"
check_alias MAIL_FROM "${GHAYL_MAIL_FROM:-}" "${FSH_MAIL_FROM:-}"
check_alias REDIS_KEY_PREFIX "${GHAYL_REDIS_KEY_PREFIX:-}" "${FSH_REDIS_KEY_PREFIX:-}"
check_alias S3_PORT "${GHAYL_S3_PORT:-}" "${FSH_S3_PORT:-}"
check_alias S3_PUBLIC_URL "${GHAYL_S3_PUBLIC_URL:-}" "${FSH_S3_PUBLIC_URL:-}"
check_alias SMTP_HOST "${GHAYL_SMTP_HOST:-}" "${FSH_SMTP_HOST:-}"
check_alias SMTP_PASSWORD "${GHAYL_SMTP_PASSWORD:-}" "${FSH_SMTP_PASSWORD:-}"
check_alias SMTP_PORT "${GHAYL_SMTP_PORT:-}" "${FSH_SMTP_PORT:-}"
check_alias SMTP_SECURITY "${GHAYL_SMTP_SECURITY:-}" "${FSH_SMTP_SECURITY:-}"
check_alias SMTP_USERNAME "${GHAYL_SMTP_USERNAME:-}" "${FSH_SMTP_USERNAME:-}"

# Only the bundled Caddy overlay owns all four browser-facing origins.
invalid_origin() {
  printf 'Expected an HTTPS origin in %s matching %s\n' "$1" "$2" >&2
  exit 1
}

check_origin() {
  # Reject control characters before command substitution can strip newlines.
  case "$2" in
    ''|*[!a-zA-Z0-9.-]*|.*|*.|*..*|-*|*-|*.-*|*-.*)
      printf 'Expected a host name in %s\n' "$1" >&2
      exit 1 ;;
  esac
  case "$4" in *[!a-zA-Z0-9.:/-]*) invalid_origin "$3" "$1" ;; esac
  host=$(printf '%s' "$2" | tr 'A-Z' 'a-z')
  origin=$(printf '%s' "${4%/}" | tr 'A-Z' 'a-z')
  case " $hosts " in
    *" $host "*) printf 'Expected a separate host in %s\n' "$1" >&2; exit 1 ;;
  esac
  hosts="$hosts $host"
  case "$origin" in
    "https://$host") ;;
    "https://$host:"*)
      port=${origin#https://*:}
      case "$port" in
        ''|*[!0-9]*|??????*) invalid_origin "$3" "$1" ;;
      esac
      [ "$port" -ge 1 ] && [ "$port" -le 65535 ] || invalid_origin "$3" "$1" ;;
    *) invalid_origin "$3" "$1" ;;
  esac
}

if [ "${GHAYL_CHECK_HTTPS:-}" = 1 ]; then
  export LC_ALL=C
  hosts=
  check_origin GHAYL_API_DOMAIN "${GHAYL_API_DOMAIN:-}" GHAYL_API_URL "${GHAYL_API_URL:-${FSH_API_URL:-}}"
  check_origin GHAYL_ADMIN_DOMAIN "${GHAYL_ADMIN_DOMAIN:-}" GHAYL_ADMIN_URL "${GHAYL_ADMIN_URL:-${FSH_ADMIN_URL:-}}"
  check_origin GHAYL_DASHBOARD_DOMAIN "${GHAYL_DASHBOARD_DOMAIN:-}" GHAYL_DASHBOARD_URL "${GHAYL_DASHBOARD_URL:-${FSH_DASHBOARD_URL:-}}"
  check_origin GHAYL_S3_DOMAIN "${GHAYL_S3_DOMAIN:-}" GHAYL_S3_PUBLIC_URL "${GHAYL_S3_PUBLIC_URL:-${FSH_S3_PUBLIC_URL:-}}"
fi
