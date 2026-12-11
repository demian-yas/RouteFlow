$ErrorActionPreference = 'Stop'
$file = Join-Path $PSScriptRoot '../.env'
if (Test-Path -LiteralPath $file) { Write-Host 'Using existing .env'; return }
$email = Read-Host 'Local administrator email'
$password = [Net.NetworkCredential]::new('', (Read-Host 'Local administrator password' -AsSecureString)).Password
if ($email -notmatch '^[\w.+-]+@[\w.-]+\.[\w-]+$') { throw 'Enter a valid email address.' }
if ($password.Length -lt 12 -or $password -cnotmatch '[a-z]' -or $password -cnotmatch '[A-Z]' -or
    $password -notmatch '\d' -or $password -notmatch '[^a-zA-Z0-9]' -or $password -match "['\\\r\n]") {
    throw 'Use 12+ characters including uppercase, lowercase, a digit and punctuation. Omit quotes and backslashes.'
}
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
function Random-Base64 {
    $bytes = New-Object byte[] 48
    $rng.GetBytes($bytes)
    [Convert]::ToBase64String($bytes)
}
try {
    $lines = @("DB_PASSWORD=$(Random-Base64)", "JWT_KEY=$(Random-Base64)", "ADMIN_EMAIL=$email", "ADMIN_PASSWORD='$password'")
    $stream = [IO.File]::Open($file, [IO.FileMode]::CreateNew)
    try {
        $writer = [IO.StreamWriter]::new($stream, [Text.UTF8Encoding]::new($false))
        try { foreach ($line in $lines) { $writer.WriteLine($line) } } finally { $writer.Dispose() }
    } finally { $stream.Dispose() }
} finally { $rng.Dispose() }
