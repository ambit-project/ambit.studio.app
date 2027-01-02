# Runs the whole system from the sources. Only Docker is needed.
# The same as start.sh, for Windows PowerShell 5.1 and PowerShell 7. A change in one of them belongs in both.
# Without [CmdletBinding()] and [Parameter()]: with them PowerShell refuses a wrong option by itself, and nobody sees the usage.
param(
    [switch]$Telemetry,
    [switch]$Seed,
    [switch]$Ps,
    [Alias('l')][switch]$Logs,
    [switch]$Stop,
    [Alias('c')][switch]$Clean,
    [Alias('h')][switch]$Help
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Show-Usage {
    @'
Usage: ./start.ps1 [OPTION]

  (none)        Start the database, the migrations and the services
  -Telemetry    The same, and also show traces, metrics and logs in a panel
  -Seed         Start, and add sample people, companies, leads, offers, projects and requests. Safe to run again
  -Ps           Show the containers
  -l, -Logs     Follow the logs
  -Stop         Stop everything, the data stays
  -c, -Clean    Remove the containers together with ALL data
  -h, -Help     Show this help

It needs no settings. To change some, see infrastructure/.env.example.
'@
}

# The arguments are one array, because PowerShell would take -d or -v for parameters of its own.
function Invoke-Compose([string[]]$Arguments) {
    docker compose --profile telemetry --profile seed @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "docker compose $($Arguments[0]) failed with the code $LASTEXITCODE."
    }
}

function Get-Port([string]$Service, [string]$Port) {
    (Invoke-Compose @('port', $Service, $Port)) -replace '.*:'
}

# A service that was already running still has the API from before the migrations. The image has no curl.
function Update-Api([string]$Service) {
    # No double quotes inside: Windows PowerShell loses them on the way to docker.
    $request = 'exec 3<>/dev/tcp/127.0.0.1/8080 && ' +
        'printf ''POST /internal/sql-contract/reload HTTP/1.0\r\nContent-Length: 0\r\n\r\n'' >&3 && grep -q ''200 OK'' <&3'
    # The empty input keeps docker from reading what the caller has there.
    $null | docker compose exec -T $Service bash -c $request
    if ($LASTEXITCODE -ne 0) {
        throw "The API of $Service was not loaded again. See: ./start.ps1 -Logs"
    }
}

function Start-Studio {
    Invoke-Compose @('up', '-d', '--build', '--wait',
        'postgres', 'gateway', 'crm', 'delivery', 'billing', 'jobs', 'mcp', 'pdf', 'mailpit')
    # mcp after the others, because its tools come from their descriptions.
    foreach ($service in 'crm', 'delivery', 'billing', 'jobs', 'mcp') {
        Update-Api $service
    }
    # The gateway has the API of marketing and of the history, and no address to load it again, because anybody can reach the gateway.
    # Sessions are in the database, so nobody is signed out.
    Invoke-Compose @('restart', 'gateway')
    Invoke-Compose @('up', '-d', '--wait', '--no-deps', 'gateway')
    "Ready: http://localhost:$(Get-Port gateway 8080)/health/ready"
}

# What is not one of the parameters is in $args.
$options = @($PSBoundParameters.Keys)
if ($args.Count -gt 0 -or $options.Count -gt 1) {
    if ($args.Count -gt 0) {
        [Console]::Error.WriteLine("Unknown option: $($args[0])")
    }
    else {
        [Console]::Error.WriteLine("Only one option at a time, not: -$($options -join ', -')")
    }
    [Console]::Error.WriteLine((Show-Usage))
    exit 1
}
$option = if ($options.Count -eq 1) { $options[0] } else { 'Start' }

# Unlike in bash, the folder and the variable would stay changed in the window of the caller.
$telemetryUrl = $env:TELEMETRY_URL
Push-Location (Join-Path $PSScriptRoot 'infrastructure')
try {
    switch ($option) {
        'Start' {
            Invoke-Compose @('rm', '--stop', '--force', 'telemetry')
            Start-Studio
        }
        'Telemetry' {
            $env:TELEMETRY_URL = 'http://telemetry:18889'
            Invoke-Compose @('up', '-d', 'telemetry')
            Start-Studio
            "Traces, metrics and logs: http://localhost:$(Get-Port telemetry 18888)"
        }
        'Seed' {
            Start-Studio
            Invoke-Compose @('run', '--rm', '--build', 'seed')
            "Choose a person: http://localhost:$(Get-Port gateway 8080)/quicklogin"
        }
        'Ps' { Invoke-Compose @('ps', '-a') }
        'Logs' { Invoke-Compose @('logs', '-f') }
        'Stop' { Invoke-Compose @('down') }
        'Clean' { Invoke-Compose @('down', '-v', '--remove-orphans') }
        'Help' { Show-Usage }
    }
}
finally {
    $env:TELEMETRY_URL = $telemetryUrl
    Pop-Location
}
