#!/usr/bin/env bash
# Runs the whole system from the sources. Only Docker is needed.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/infrastructure"

usage() {
    cat <<'USAGE'
Usage: ./start.sh [OPTION]

  (none)        Start the database, the migrations and the services
  --telemetry   The same, and also show traces, metrics and logs in a panel
  --seed        Start, and add sample people, companies and leads. Safe to run again
  --ps          Show the containers
  -l, --logs    Follow the logs
  --stop        Stop everything, the data stays
  -c, --clean   Remove the containers together with ALL data
  -h, --help    Show this help

The settings are in infrastructure/.env, made from .env.example at the first start.
USAGE
}

compose() {
    docker compose --profile telemetry --profile seed "$@"
}

# A service that was already running still has the API from before the migrations. The image has no curl.
reload_api() {
    compose exec -T "$1" bash -c 'exec 3<>/dev/tcp/127.0.0.1/8080 &&
        printf "POST /internal/sql-contract/reload HTTP/1.0\r\nContent-Length: 0\r\n\r\n" >&3 && grep -q "200 OK" <&3' </dev/null ||
        { echo "The API of $1 was not loaded again. See: ./start.sh --logs" >&2; return 1; }
}

start() {
    compose up -d --build --wait postgres gateway crm delivery
    reload_api crm
    reload_api delivery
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
    --seed)
        start
        compose run --rm --build seed
        echo "Sign in as ewa.lis, anna.nowak, piotr.zak, kasia.wrona, marta.krol or tomek.sowa."
        echo "The password is STUDIO_SEED_PASSWORD in infrastructure/.env."
        ;;
    --ps) compose ps -a ;;
    -l|--logs) compose logs -f ;;
    --stop) compose down ;;
    -c|--clean) compose down -v --remove-orphans ;;
    -h|--help) usage ;;
    *) echo "Unknown option: $1" >&2; usage >&2; exit 1 ;;
esac
