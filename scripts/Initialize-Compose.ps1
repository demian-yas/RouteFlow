[CmdletBinding()]
param([switch]$Private, [switch]$CredentialsOnly)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$file = Join-Path $root '.env'
if (!$CredentialsOnly -and (Test-Path -LiteralPath $file)) {
    Write-Host 'Using existing .env'
    return
}
$email = (Read-Host 'Administrator email').Trim()
if ($email -notmatch '^[A-Za-z0-9._+-]+@[A-Za-z0-9.-]+\.[A-Za-z0-9-]+$' -or $email.Length -gt 256) {
    throw 'Enter a valid administrator email.'
}
$secure = Read-Host 'Administrator password (12+ characters, upper/lowercase, digit, symbol)' -AsSecureString
$password = [Net.NetworkCredential]::new('', $secure).Password
if ($password.Length -lt 12 -or $password -cnotmatch '[a-z]' -or $password -cnotmatch '[A-Z]' -or
    $password -notmatch '[0-9]' -or $password -notmatch '[^a-zA-Z0-9]' -or $password -match '[\x00-\x1f]') {
    throw 'Password requires 12+ characters, uppercase, lowercase, a digit and punctuation.'
}
if ($CredentialsOnly) { return [PSCredential]::new($email, $secure) }

$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
function Random-Base64 {
    $bytes = New-Object byte[] 48
    $rng.GetBytes($bytes)
    [Convert]::ToBase64String($bytes)
}
$temp = Join-Path $root ('.env.' + [guid]::NewGuid().ToString('N'))
try {
    $settings = @{
        DB_PASSWORD = Random-Base64
        JWT_KEY = Random-Base64
        ADMIN_EMAIL = $email
        ADMIN_PASSWORD = '"' + $password.Replace('\','\\').Replace('"','\"').Replace('$','$$') + '"'
    }
    if ($Private) {
        $settings['GEOCODING_ENABLED']='false'
        $settings['PUBLIC_DEMO_DATA_ONLY']='false'
        $settings['GEOCODING_URL']=''
        $settings['OSRM_URL']=''
    } else {
        Write-Warning 'Public OSRM and Nominatim: small demos with synthetic addresses and coordinates only. Never send personal or confidential data.'
    }
    $lines = foreach ($line in [IO.File]::ReadAllLines((Join-Path $root '.env.example'))) {
        if ($line -match '^([A-Z_]+)=' -and $settings.ContainsKey($Matches[1])) {
            $Matches[1] + '=' + $settings[$Matches[1]]
        } else { $line }
    }
    [IO.File]::Create($temp).Dispose()
    if ($env:OS -eq 'Windows_NT') {
        $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User
        $acl = Get-Acl -LiteralPath $temp
        $acl.SetAccessRuleProtection($true, $false)
        $acl.SetAccessRule([Security.AccessControl.FileSystemAccessRule]::new($sid,'FullControl','Allow'))
        Set-Acl -LiteralPath $temp -AclObject $acl
    }
    [IO.File]::WriteAllLines($temp,[string[]]$lines,[Text.UTF8Encoding]::new($false))
    [IO.File]::Move($temp,$file)
} finally {
    $rng.Dispose()
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
}
