param(
    [string]$Version = '1.11.0'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$projectDirectory = Split-Path -Parent $PSScriptRoot
$extensionDirectory = Join-Path $projectDirectory 'browser-extension'
$iconsDirectory = Join-Path $extensionDirectory 'icons'
$outputsDirectory = Join-Path $projectDirectory 'outputs'
New-Item -ItemType Directory -Path $iconsDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $outputsDirectory -Force | Out-Null

# Keep the website logo at every scale. See tools/Export-Brand.cjs.
foreach ($size in @(16, 32, 48, 128)) {
    $icon = [Drawing.Image]::FromFile((Join-Path $iconsDirectory "icon$size.png"))
    try {
        if ($icon.Width -ne $size -or $icon.Height -ne $size) { throw "Invalid icon size: $size" }
    } finally { $icon.Dispose() }
}

$manifest = Get-Content (Join-Path $extensionDirectory 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if ($manifest.version -ne $Version) { throw "Version du manifeste inattendue : $($manifest.version)" }

$localDirectory = Join-Path $outputsDirectory "JellyfinVlcBridge-Extension-$Version-Local"
$localPackage = Join-Path $outputsDirectory "JellyfinVlcBridge-Extension-$Version-Local.zip"
if (Test-Path -LiteralPath $localDirectory) { Remove-Item -LiteralPath $localDirectory -Recurse -Force }
New-Item -ItemType Directory -Path $localDirectory -Force | Out-Null
Copy-Item (Join-Path $extensionDirectory '*') $localDirectory -Recurse -Force
Compress-Archive -Path (Join-Path $localDirectory '*') -DestinationPath $localPackage -CompressionLevel Optimal -Force

$temporaryRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$stagingDirectory = Join-Path $temporaryRoot ('JellyfinVlcBridgeExtension-' + [Guid]::NewGuid().ToString('N'))
$resolvedStaging = [IO.Path]::GetFullPath($stagingDirectory)
if (-not $resolvedStaging.StartsWith($temporaryRoot, [StringComparison]::OrdinalIgnoreCase) -or
    -not ([IO.Path]::GetFileName($resolvedStaging)).StartsWith('JellyfinVlcBridgeExtension-', [StringComparison]::Ordinal)) {
    throw 'Chemin temporaire inattendu.'
}

try {
    New-Item -ItemType Directory -Path $resolvedStaging -Force | Out-Null
    Copy-Item (Join-Path $extensionDirectory '*') $resolvedStaging -Recurse -Force

    # Le Chrome Web Store attribue lui-même la clé et refuse le champ "key" à l'importation.
    # La version de développement conserve ce champ pour garder son identifiant local stable.
    $storeManifestPath = Join-Path $resolvedStaging 'manifest.json'
    $storeManifest = Get-Content $storeManifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $storeManifest.PSObject.Properties.Remove('key')
    $storeJson = $storeManifest | ConvertTo-Json -Depth 20
    [IO.File]::WriteAllText($storeManifestPath, $storeJson, (New-Object Text.UTF8Encoding($false)))

    $package = Join-Path $outputsDirectory "JellyfinVlcBridge-Extension-$Version-ChromeWebStore.zip"
    Compress-Archive -Path (Join-Path $resolvedStaging '*') -DestinationPath $package -CompressionLevel Optimal -Force
    Write-Output $localDirectory
    Write-Output $localPackage
    Write-Output $package
} finally {
    if (Test-Path -LiteralPath $resolvedStaging) {
        Remove-Item -LiteralPath $resolvedStaging -Recurse -Force
    }
}
