param(
    [string]$SetupPath = '',
    [string]$Version = ''
)

$ErrorActionPreference = 'Stop'
$projectDirectory = Split-Path -Parent $PSScriptRoot
# .NET uses the Windows known folder, even when LOCALAPPDATA is overridden.
$localData = [Environment]::GetFolderPath('LocalApplicationData')
if (!$localData -or !$env:LOCALAPPDATA -or
    [IO.Path]::GetFullPath($env:LOCALAPPDATA).TrimEnd('\') -ne $localData.TrimEnd('\')) {
    throw 'Profil Windows redirige. Utilisez une session de test vierge.'
}
$bridgeRoot = Join-Path $localData 'JellyfinVlcBridge'
$applicationDirectory = Join-Path $bridgeRoot 'App'
$uninstallRegistry = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\JellyfinVlcBridge'
$runRegistry = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$protocolRegistry = 'HKCU:\Software\Classes\jellyfin-vlc'
$chromeHostRegistry = 'HKCU:\Software\Google\Chrome\NativeMessagingHosts\local.jellyfin_vlc_bridge'
$edgeHostRegistry = 'HKCU:\Software\Microsoft\Edge\NativeMessagingHosts\local.jellyfin_vlc_bridge'
$startMenuDirectory = Join-Path ([Environment]::GetFolderPath('Programs')) 'Jellyfin VLC Bridge'

function Assert-True([bool]$condition, [string]$message) {
    if (-not $condition) { throw $message }
}

function Test-RegistryValue([string]$path, [string]$name) {
    if (-not (Test-Path -LiteralPath $path)) { return $false }
    $values = Get-ItemProperty -LiteralPath $path -ErrorAction Stop
    return $null -ne $values.PSObject.Properties[$name]
}

function Invoke-WaitingProcess([string]$filePath, [string[]]$arguments, [int]$timeoutSeconds = 150) {
    $process = Start-Process -FilePath $filePath -ArgumentList $arguments -PassThru
    try {
        if (-not $process.WaitForExit($timeoutSeconds * 1000)) {
            try { $process.Kill() } catch { }
            [void]$process.WaitForExit(5000)
            throw "$filePath a depasse le delai de $timeoutSeconds secondes."
        }
        if ($process.ExitCode -ne 0) {
            throw "$filePath a echoue avec le code $($process.ExitCode)."
        }
    } finally {
        $process.Dispose()
    }
}

# Native messages record a heartbeat in the active Windows profile.
# Exercise them only after the clean-profile check and the test installation.
function Test-NativePing([string]$executable, [string]$extensionVersion, [bool]$health) {
    $request = @{ type = 'ping'; extensionVersion = $extensionVersion }
    if ($health) { $request.includeHealth = $true }
    $payload = [Text.Encoding]::UTF8.GetBytes(($request | ConvertTo-Json -Compress))
    $info = New-Object Diagnostics.ProcessStartInfo
    $info.FileName = $executable
    $info.Arguments = 'chrome-extension://hkjbodgdbjhignhlbecchiigcfigpidp/'
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $process = [Diagnostics.Process]::Start($info)
    $response = New-Object IO.MemoryStream
    try {
        $copy = $process.StandardOutput.BaseStream.CopyToAsync($response)
        $stream = $process.StandardInput.BaseStream
        $stream.Write([BitConverter]::GetBytes([int]$payload.Length), 0, 4)
        $stream.Write($payload, 0, $payload.Length)
        $process.StandardInput.Close()
        if (!$process.WaitForExit(20000)) {
            $process.Kill()
            throw 'Delai de reponse du canal natif depasse.'
        }
        Assert-True ($process.ExitCode -eq 0 -and $copy.Wait(5000)) 'Echec du canal natif.'
        $bytes = $response.ToArray()
        Assert-True ($bytes.Length -gt 4 -and $bytes.Length -le 1048580 -and
            [BitConverter]::ToInt32($bytes, 0) -eq ($bytes.Length - 4)) 'Trame native invalide.'
        $pong = [Text.Encoding]::UTF8.GetString($bytes, 4, $bytes.Length - 4) | ConvertFrom-Json
        Assert-True ($pong.accepted -eq $true -and $pong.type -eq 'pong' -and
            $pong.bridgeVersion -eq $Version) 'Reponse native invalide.'
        $fields = @('accepted', 'type', 'bridgeVersion')
        if ($health) {
            foreach ($flag in @('configured', 'jellyfinConnected', 'vlcReady', 'reconnect', 'quickPlay', 'supportsPlaybackTest')) {
                Assert-True ($pong.$flag -is [bool]) "Indicateur absent ou invalide : $flag"
                $fields += $flag
            }
            Assert-True (!$pong.configured -and !$pong.jellyfinConnected) 'Profil deja connecte.'
            Assert-True (!$pong.quickPlay) 'La lecture en un clic doit etre desactivee sur un profil vierge.'
            Assert-True ($pong.supportsPlaybackTest) 'Le test de lecture doit etre disponible dans le panneau Chrome.'
        }
        foreach ($name in $pong.PSObject.Properties.Name) {
            Assert-True ($fields -contains $name) "Champ natif inattendu : $name"
        }
    } finally {
        $process.Dispose()
        $response.Dispose()
    }
}

function Show-LifecycleLogs {
    foreach ($logPath in @(
        (Join-Path $bridgeRoot 'Logs\installer.log'),
        (Join-Path $env:TEMP 'JellyfinVlcBridge-setup.log'),
        (Join-Path $env:TEMP 'JellyfinVlcBridge-uninstall.log')
    )) {
        if (Test-Path -LiteralPath $logPath -PathType Leaf) {
            Write-Host "`n--- $logPath ---"
            Get-Content -LiteralPath $logPath -ErrorAction SilentlyContinue
        }
    }
}

if ([string]::IsNullOrWhiteSpace($Version)) {
    [xml]$buildProperties = Get-Content -LiteralPath (Join-Path $projectDirectory 'Directory.Build.props') -Raw
    $Version = [string]$buildProperties.Project.PropertyGroup.Version
}
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version invalide : $Version" }

if ([string]::IsNullOrWhiteSpace($SetupPath)) {
    $SetupPath = Join-Path $projectDirectory "outputs\JellyfinVlcBridge-$Version-Setup.exe"
} elseif (-not [IO.Path]::IsPathRooted($SetupPath)) {
    $SetupPath = Join-Path $projectDirectory $SetupPath
}
$SetupPath = [IO.Path]::GetFullPath($SetupPath)
Assert-True (Test-Path -LiteralPath $SetupPath -PathType Leaf) "Setup introuvable : $SetupPath"

$existingMarkers = @(
    $bridgeRoot,
    $uninstallRegistry,
    $protocolRegistry,
    $chromeHostRegistry,
    $edgeHostRegistry
) | Where-Object { Test-Path -LiteralPath $_ }
if ($existingMarkers.Count -gt 0 -or (Test-RegistryValue $runRegistry 'JellyfinVlcBridge')) {
    throw 'Le test de cycle complet exige une session Windows sans Jellyfin VLC Bridge deja installe.'
}

$installedByTest = $false
try {
    Write-Host "Installation reelle et silencieuse de Jellyfin VLC Bridge $Version..."
    Invoke-WaitingProcess $SetupPath @('/quiet')
    $installedByTest = $true

    $bridgeExecutable = Join-Path $applicationDirectory 'jellyfin-vlc-bridge.exe'
    $controlCenter = Join-Path $applicationDirectory 'jellyfin-vlc-bridge-control.exe'
    $uninstaller = Join-Path $applicationDirectory 'Desinstaller-GUI.ps1'
    foreach ($requiredFile in @(
        $bridgeExecutable,
        $controlCenter,
        $uninstaller,
        (Join-Path $applicationDirectory 'Centre-Controle.ps1'),
        (Join-Path $applicationDirectory 'Localization.ps1'),
        (Join-Path $applicationDirectory 'jellyfin-vlc-bridge-control.exe.config'),
        (Join-Path $applicationDirectory 'WpfTheme.ps1'),
        (Join-Path $applicationDirectory 'DesktopTheme.xaml'),
        (Join-Path $applicationDirectory 'Horizon.jpg'),
        (Join-Path $applicationDirectory 'InstallWindow.xaml'),
        (Join-Path $applicationDirectory 'UninstallWindow.xaml')
    )) {
        Assert-True (Test-Path -LiteralPath $requiredFile -PathType Leaf) "Fichier installe absent : $requiredFile"
    }

    $versionOutput = (& $bridgeExecutable version 2>&1 | Out-String).Trim()
    Assert-True ($LASTEXITCODE -eq 0) 'La commande version de l application installee a echoue.'
    Assert-True ($versionOutput -eq "Jellyfin VLC Bridge $Version") "Version installee inattendue : '$versionOutput'."
    Invoke-WaitingProcess $controlCenter @('--validate-only') 60
    Invoke-WaitingProcess 'powershell.exe' @(
        '-NoProfile', '-STA', '-NonInteractive', '-ExecutionPolicy', 'Bypass',
        '-WindowStyle', 'Hidden', '-File', ('"' + $uninstaller + '"'), '-ValidateOnly'
    ) 30

    $uninstallEntry = Get-ItemProperty -LiteralPath $uninstallRegistry -ErrorAction Stop
    Assert-True ($uninstallEntry.DisplayName -eq 'Jellyfin VLC Bridge') 'Nom absent des applications installees.'
    Assert-True ($uninstallEntry.DisplayVersion -eq $Version) 'Version incorrecte dans les applications installees.'
    Assert-True ($uninstallEntry.Publisher -eq 'Jellyfin VLC Bridge Project') 'Editeur incorrect dans les applications installees.'
    Assert-True ([IO.Path]::GetFullPath([string]$uninstallEntry.InstallLocation) -eq [IO.Path]::GetFullPath($applicationDirectory)) 'Emplacement d installation incorrect.'
    Assert-True (-not [string]::IsNullOrWhiteSpace([string]$uninstallEntry.QuietUninstallString)) 'Commande de desinstallation silencieuse absente.'

    foreach ($registryPath in @($protocolRegistry, $chromeHostRegistry, $edgeHostRegistry)) {
        Assert-True (Test-Path -LiteralPath $registryPath) "Enregistrement Windows absent : $registryPath"
    }
    $runValue = Get-ItemPropertyValue -LiteralPath $runRegistry -Name JellyfinVlcBridge -ErrorAction Stop
    Assert-True ([string]$runValue -like "*$controlCenter*--tray*") 'Demarrage automatique incorrect.'

    $nativeManifest = Join-Path $bridgeRoot 'native-messaging-host.json'
    Assert-True (Test-Path -LiteralPath $nativeManifest -PathType Leaf) 'Manifeste de messagerie native absent.'
    $nativeConfiguration = Get-Content -LiteralPath $nativeManifest -Raw -Encoding UTF8 | ConvertFrom-Json
    Assert-True ([IO.Path]::GetFullPath([string]$nativeConfiguration.path) -eq [IO.Path]::GetFullPath($bridgeExecutable)) 'Chemin du Bridge incorrect dans le manifeste natif.'
    Assert-True ($nativeConfiguration.allowed_origins -contains 'chrome-extension://hkjbodgdbjhignhlbecchiigcfigpidp/') 'Extension Chrome officielle absente du manifeste natif.'
    Assert-True (Test-Path -LiteralPath (Join-Path $startMenuDirectory 'Jellyfin VLC Bridge.lnk') -PathType Leaf) 'Raccourci principal absent du menu Demarrer.'
    $uninstallLink = & {
        . (Join-Path $projectDirectory 'installer\Localization.ps1')
        (T 'UninstallTitle') + '.lnk'
    }
    Assert-True (Test-Path -LiteralPath (Join-Path $startMenuDirectory $uninstallLink) -PathType Leaf) 'Raccourci de desinstallation absent du menu Demarrer.'

    $extensionManifest = Join-Path $projectDirectory 'browser-extension\manifest.json'
    $extensionVersion = (Get-Content -LiteralPath $extensionManifest -Raw | ConvertFrom-Json).version
    Test-NativePing $bridgeExecutable $extensionVersion $false
    Test-NativePing $bridgeExecutable $extensionVersion $true
    $status = & $bridgeExecutable status --json | ConvertFrom-Json
    Assert-True ($LASTEXITCODE -eq 0 -and $status.version -eq $Version -and
        $status.extensionVersion -eq $extensionVersion -and $status.extensionActive) 'Diagnostic du canal natif invalide.'
    Write-Host 'OK  Signal Chrome, diagnostic du panneau et version du manifeste'

    Write-Host 'Reinstallation silencieuse pour valider le chemin de mise a niveau/reparation...'
    Invoke-WaitingProcess $SetupPath @('/quiet')
    $secondVersionOutput = (& $bridgeExecutable version 2>&1 | Out-String).Trim()
    Assert-True ($LASTEXITCODE -eq 0 -and $secondVersionOutput -eq "Jellyfin VLC Bridge $Version") 'La reinstallation n a pas conserve la bonne version.'

    Write-Host 'Desinstallation reelle avec la commande silencieuse enregistree...'
    & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -File $uninstaller -Silent
    Assert-True ($LASTEXITCODE -eq 0) "La desinstallation silencieuse a echoue avec le code $LASTEXITCODE."
    $installedByTest = $false

    Assert-True (-not (Test-Path -LiteralPath $applicationDirectory)) 'Le dossier de l application existe encore apres desinstallation.'
    foreach ($registryPath in @($uninstallRegistry, $protocolRegistry, $chromeHostRegistry, $edgeHostRegistry)) {
        Assert-True (-not (Test-Path -LiteralPath $registryPath)) "Enregistrement encore present apres desinstallation : $registryPath"
    }
    Assert-True (-not (Test-RegistryValue $runRegistry 'JellyfinVlcBridge')) 'Le demarrage automatique existe encore apres desinstallation.'
    Assert-True (-not (Test-Path -LiteralPath $startMenuDirectory)) 'Le dossier du menu Demarrer existe encore apres desinstallation.'

    Write-Host 'OK  Cycle reel Setup, enregistrements Windows, reinstallation et desinstallation'
} catch {
    Show-LifecycleLogs
    throw
} finally {
    if ($installedByTest -and (Test-Path -LiteralPath (Join-Path $applicationDirectory 'Desinstaller-GUI.ps1'))) {
        try {
            & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden `
                -File (Join-Path $applicationDirectory 'Desinstaller-GUI.ps1') -Silent -Purge
        } catch { }
    }
    foreach ($registryPath in @($uninstallRegistry, $protocolRegistry, $chromeHostRegistry, $edgeHostRegistry)) {
        Remove-Item -LiteralPath $registryPath -Recurse -Force -ErrorAction SilentlyContinue
    }
    Remove-ItemProperty -LiteralPath $runRegistry -Name JellyfinVlcBridge -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $startMenuDirectory -Recurse -Force -ErrorAction SilentlyContinue
    if (Test-Path -LiteralPath $bridgeRoot) {
        Remove-Item -LiteralPath $bridgeRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
}
