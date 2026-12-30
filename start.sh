#!/usr/bin/env bash
# Runs the whole system from the sources. Only Docker is needed.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/infrastructure"

usage() {
    cat <<'USAGE'
Usage: ./start.sh [OPTION]

  (none)        Start the database, the migrations and the services
  --telemetry   The same, and also show traces, metrics and logs in a panel
  --ps          Show the containers
  -l, --logs    Follow the logs
  --stop        Stop everything, the data stays
  -c, --clean   Remove the containers together with ALL data
  -h, --help    Show this help

The settings are in infrastructure/.env, made from .env.example at the first start.
USAGE
}

compose() {
    docker compose --profile telemetry "$@"
}

start() {
    compose up -d --build --wait postgres gateway crm delivery
    echo "Ready: http://localhost:$(compose port gateway 8080 | sed 's/.*://')/health/ready"
}

if [ $# -gt 1 ]; then
    usage >&2
    exit 1
fi
if [ ! -f .env ]; then
    cp .env.example .env
    echo "Created infrastructure/.env from .env.example."
fi

case "${1:-}" in
    "")
        compose rm --stop --force telemetry
        start
        ;;
    --telemetry)
        export TELEMETRY_URL=http://telemetry:18889
        compose up -d telemetry
        start
        echo "Traces, metrics and logs: http://localhost:$(compose port telemetry 18888 | sed 's/.*://')"
        ;;
    --ps) compose ps -a ;;
    -l|--logs) compose logs -f ;;
    --stop) compose down ;;
    -c|--clean) compose down -v --remove-orphans ;;
    -h|--help) usage ;;
    *) echo "Unknown option: $1" >&2; usage >&2; exit 1 ;;
esac
