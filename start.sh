#!/usr/bin/env bash
# Runs the whole system from the sources. Only Docker is needed.
# On Windows: start.ps1. A change in one of them belongs in both.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/infrastructure"

usage() {
    cat <<'USAGE'
Usage: ./start.sh [OPTION]

  (none)        Start the database, the migrations and the services
  --telemetry   The same, and also show traces, metrics and logs in a panel
  --seed        Start, and add sample people, companies, leads, offers, projects and requests. Safe to run again
  --ps          Show the containers
  -l, --logs    Follow the logs
  --stop        Stop everything, the data stays
  -c, --clean   Remove the containers together with ALL data
  -h, --help    Show this help

It needs no settings. To change some, see infrastructure/.env.example.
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
    compose up -d --build --wait postgres gateway crm delivery billing jobs mcp pdf mailpit
    reload_api crm
    reload_api delivery
    reload_api billing
    reload_api jobs
    # After the others, because its tools come from their descriptions.
    reload_api mcp
    # The gateway has the API of marketing and of the history, and no address to load it again, because anybody can reach the gateway.
    # Sessions are in the database, so nobody is signed out.
    compose restart gateway
    compose up -d --wait --no-deps gateway
    echo "Ready: http://localhost:$(compose port gateway 8080 | sed 's/.*://')/health/ready"
}

if [ $# -gt 1 ]; then
    usage >&2
    exit 1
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
        echo "Choose a person: http://localhost:$(compose port gateway 8080 | sed 's/.*://')/quicklogin"
        ;;
    --ps) compose ps -a ;;
    -l|--logs) compose logs -f ;;
    --stop) compose down ;;
    -c|--clean) compose down -v --remove-orphans ;;
    -h|--help) usage ;;
    *) echo "Unknown option: $1" >&2; usage >&2; exit 1 ;;
esac
