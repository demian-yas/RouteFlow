$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../src/RouteFlow.API'
$lines = dotnet user-secrets list --json --project $project
if ($LASTEXITCODE -ne 0) { throw 'Cannot read User Secrets.' }
$existing = ($lines | Where-Object { $_ -notmatch '^//' }) -join "`n" | ConvertFrom-Json
$missing = @{}
function Add-Missing([string]$key, [scriptblock]$getValue) {
    if (!$existing -or !$existing.PSObject.Properties[$key]) { $missing[$key] = & $getValue }
}
function Read-PrivateValue([string]$prompt) {
    $value = Read-Host $prompt -AsSecureString
    return [Net.NetworkCredential]::new('', $value).Password
}
Add-Missing 'Jwt:Key' {
    $bytes = New-Object byte[] 48
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    [Convert]::ToBase64String($bytes)
}
Add-Missing 'ConnectionStrings:RouteFlow' { Read-PrivateValue 'Development PostgreSQL connection string' }
Add-Missing 'BootstrapAdmin:Email' { Read-Host 'Bootstrap administrator email' }
Add-Missing 'BootstrapAdmin:Password' { Read-PrivateValue 'Bootstrap password (12+ characters, upper/lower case, digit, symbol)' }
Add-Missing 'BootstrapAdmin:FirstName' { 'Local' }
Add-Missing 'BootstrapAdmin:LastName' { 'Administrator' }
if ($missing.Count) {
    $OutputEncoding = [Text.UTF8Encoding]::new($false)
    $missing | ConvertTo-Json -Compress | dotnet user-secrets set --project $project
    if ($LASTEXITCODE -ne 0) { throw 'Cannot write User Secrets.' }
}
