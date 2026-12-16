[CmdletBinding()]
param([switch]$Private, [switch]$RecoverAdmin)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    if (!(Get-Command docker -ErrorAction SilentlyContinue)) { throw 'Install Docker Desktop with Linux containers.' }
    docker compose version | Out-Null
    if ($LASTEXITCODE) { throw 'Docker Compose v2 or newer is required.' }
    $engine = docker info --format '{{.OSType}}'
    if ($LASTEXITCODE -or $engine -ne 'linux') { throw 'Start Docker Desktop, select Linux containers and retry.' }
    if ($RecoverAdmin) {
        if (!(Test-Path -LiteralPath '.env')) { throw 'Existing .env required for recovery.' }
        Write-Host 'Enter a NEW administrator email. Existing accounts are preserved.'
        $credential = & "$PSScriptRoot/Initialize-Compose.ps1" -CredentialsOnly
        $OutputEncoding = [Text.UTF8Encoding]::new($false)
        @($credential.UserName, $credential.GetNetworkCredential().Password) | docker compose run --rm --no-deps -T api --create-recovery-admin
        if ($LASTEXITCODE) { throw 'Recovery failed. Verify the database is running and the email is unused.' }
        return
    }
    & "$PSScriptRoot/Initialize-Compose.ps1" -Private:$Private
    docker compose config --quiet
    if ($LASTEXITCODE) { throw 'Check required values in .env.' }
    docker compose up --build --wait
    if ($LASTEXITCODE) { throw 'Startup failed. Inspect docker compose ps and service logs.' }
    function Get-ServiceUrl($service, $containerPort) {
        $binding = docker compose port $service $containerPort
        if ($LASTEXITCODE -or $binding -notmatch ':(\d+)$') { throw "Cannot resolve port for $service." }
        'http://localhost:' + $Matches[1]
    }
    $api = Get-ServiceUrl api 8080
    $web = Get-ServiceUrl frontend 80
    Invoke-WebRequest -UseBasicParsing -TimeoutSec 10 "$api/health" | Out-Null
    $page = Invoke-WebRequest -UseBasicParsing -TimeoutSec 10 "$web/"
    if ($page.Content -notmatch 'id="root"') { throw 'Frontend returned an unexpected page.' }
    Write-Host "RouteFlow is ready: $web"
} finally {
    Pop-Location
}
