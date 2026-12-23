$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$settings = Get-Content -Raw -LiteralPath (Join-Path $root 'global.json') | ConvertFrom-Json
$build = Get-Content -Raw -LiteralPath (Join-Path $root 'tools/Build-WindowsRelease.ps1')
$match = [regex]::Match($build, '(?m)^\$runtimeFrameworkVersion\s*=\s*''(\d+\.\d+\.\d+)''')
if (!$match.Success) { throw 'Version .NET embarquee introuvable.' }
$runtime = [version]$match.Groups[1].Value
$sdk = [version]$settings.sdk.version
$metadata = Invoke-RestMethod -Uri 'https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/10.0/releases.json' -TimeoutSec 30
$latest = $metadata.releases | Where-Object { $_.runtime.version -match '^10\.0\.\d+$' -and $_.sdk.version -match '^10\.0\.\d+$' } |
    Sort-Object { [version]$_.runtime.version } -Descending | Select-Object -First 1
if (!$latest) { throw 'Aucune version stable .NET 10 annoncee.' }
Write-Output "Runtime $runtime -> $($latest.runtime.version), SDK $sdk -> $($latest.sdk.version)"
if ($runtime -lt [version]$latest.runtime.version -or $sdk -lt [version]$latest.sdk.version) {
    throw 'Correctifs .NET disponibles. Actualiser le SDK et le runtime embarque, tester et republier le Bridge.'
}
