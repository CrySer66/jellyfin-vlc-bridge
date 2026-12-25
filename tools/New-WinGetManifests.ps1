param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Version,

    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[0-9A-Fa-f]{64}$')]
    [string]$InstallerSha256,

    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d{4}-\d{2}-\d{2}$')]
    [string]$ReleaseDate,

    [string]$OutputDirectory = ''
)

$ErrorActionPreference = 'Stop'
$projectDirectory = Split-Path -Parent $PSScriptRoot
$templateDirectory = Join-Path $projectDirectory 'packaging\winget\templates'

if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $projectDirectory "outputs\winget\CrySer66.JellyfinVlcBridge\$Version"
} elseif (-not [IO.Path]::IsPathRooted($OutputDirectory)) {
    $OutputDirectory = Join-Path $projectDirectory $OutputDirectory
}

$templates = Get-ChildItem -LiteralPath $templateDirectory -Filter '*.yaml.template' -File
if ($templates.Count -ne 5) {
    throw "Cinq modeles WinGet sont attendus dans $templateDirectory."
}

# Reuse the same changelog section as the Windows release. Only emit plain text.
$section = & (Join-Path $PSScriptRoot 'New-ReleaseNotes.ps1') -Version $Version -SectionOnly
$firstChange = [regex]::Match($section, '(?m)^-\s+([^\r\n]+)').Groups[1].Value
$notes = @{
    'fr-FR' = $firstChange
    'en-US' = "Release notes for Jellyfin VLC Bridge $Version are available at https://github.com/CrySer66/jellyfin-vlc-bridge/releases/tag/v$Version"
    'es-ES' = "Consulta las novedades de Jellyfin VLC Bridge $Version en https://github.com/CrySer66/jellyfin-vlc-bridge/releases/tag/v$Version"
}
foreach ($translation in @{'en-US'='English'; 'es-ES'='Espa\u00f1ol'}.GetEnumerator()) {
    $pattern = '(?m)^\*\*' + $translation.Value + '\*\*[ \t]*[-\u2013\u2014:][ \t]+([^\r\n]+)'
    if ($section -match $pattern) { $notes[$translation.Key] = $Matches[1] }
}

New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$utf8WithoutBom = New-Object Text.UTF8Encoding($false)
foreach ($template in $templates) {
    $content = Get-Content -LiteralPath $template.FullName -Raw -Encoding UTF8
    $content = $content.Replace('{{VERSION}}', $Version)
    $content = $content.Replace('{{INSTALLER_SHA256}}', $InstallerSha256.ToUpperInvariant())
    $content = $content.Replace('{{RELEASE_DATE}}', $ReleaseDate)
    if ($content -match '(?m)^PackageLocale: ([a-z]{2}-[A-Z]{2})\r?$') {
        $summary = $notes[$Matches[1]] -replace '\*\*|[\x60]', ''
        $summary = $summary -replace '\[([^\]]+)\]\([^)]+\)', '$1'
        if (!$summary.Trim() -or $summary.Length -gt 10000) { throw 'Resume WinGet invalide.' }
        $content = $content.Replace('{{RELEASE_NOTES}}', $summary.Trim())
    }
    if ($content -match '\{\{[^}]+\}\}') {
        throw "Marqueur WinGet non remplace dans $($template.Name)."
    }

    $targetName = $template.Name.Substring(0, $template.Name.Length - '.template'.Length)
    $targetPath = Join-Path $OutputDirectory $targetName
    [IO.File]::WriteAllText($targetPath, ($content.TrimEnd() + "`n"), $utf8WithoutBom)
}

Write-Output ([IO.Path]::GetFullPath($OutputDirectory))
