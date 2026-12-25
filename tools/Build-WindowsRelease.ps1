param(
    [string]$Version = '1.24.1'
)

$ErrorActionPreference = 'Stop'
$projectDirectory = Split-Path -Parent $PSScriptRoot
$outputsDirectory = Join-Path $projectDirectory 'outputs'
$releaseDirectory = Join-Path $outputsDirectory "JellyfinVlcBridge-$Version-win-x64"
$releaseZip = Join-Path $outputsDirectory "JellyfinVlcBridge-$Version-win-x64.zip"
$setupExe = Join-Path $outputsDirectory "JellyfinVlcBridge-$Version-Setup.exe"
$workRoot = Join-Path $projectDirectory 'work'
$buildDirectory = Join-Path $workRoot "release-$Version"
$appIcon = Join-Path $projectDirectory 'assets\JellyfinVlcBridge.ico'
$runtimeFrameworkVersion = '10.0.16'
$globalPackagesDirectory = if ([string]::IsNullOrWhiteSpace($env:NUGET_PACKAGES)) {
    Join-Path $env:USERPROFILE '.nuget\packages'
} else { $env:NUGET_PACKAGES }
$originalAppData = $env:APPDATA

function Remove-GeneratedDirectory([string]$path, [string]$expectedParent) {
    $resolved = [IO.Path]::GetFullPath($path)
    $parent = [IO.Path]::GetFullPath($expectedParent).TrimEnd('\') + '\'
    if (-not $resolved.StartsWith($parent, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Chemin de génération inattendu : $resolved"
    }
    if (Test-Path -LiteralPath $resolved) { Remove-Item -LiteralPath $resolved -Recurse -Force }
}

New-Item -ItemType Directory -Path $outputsDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $workRoot -Force | Out-Null
Remove-GeneratedDirectory $releaseDirectory $outputsDirectory
Remove-GeneratedDirectory $buildDirectory $workRoot
New-Item -ItemType Directory -Path $releaseDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $buildDirectory -Force | Out-Null

try {
    & (Join-Path $projectDirectory 'tools\Build-AppIcon.ps1') -OutputPath $appIcon
    if (-not (Test-Path -LiteralPath $appIcon)) { throw "La création de l’icône a échoué." }

    $appData = Join-Path $buildDirectory 'appdata'
    New-Item -ItemType Directory -Path $appData -Force | Out-Null
    $env:APPDATA = $appData

    & dotnet restore (Join-Path $projectDirectory 'src\JellyfinVlcBridge.Cli\JellyfinVlcBridge.Cli.csproj') `
        --runtime win-x64 `
        --packages $globalPackagesDirectory `
        --ignore-failed-sources `
        -p:RuntimeFrameworkVersion=$runtimeFrameworkVersion `
        --configfile (Join-Path $projectDirectory 'NuGet.Config')
    if ($LASTEXITCODE -ne 0) { throw 'La restauration .NET a échoué.' }
    & dotnet publish (Join-Path $projectDirectory 'src\JellyfinVlcBridge.Cli\JellyfinVlcBridge.Cli.csproj') `
        --configuration Release `
        --runtime win-x64 `
        --self-contained true `
        --no-restore `
        --output $releaseDirectory `
        -p:RuntimeFrameworkVersion=$runtimeFrameworkVersion `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:Deterministic=true `
        -p:ContinuousIntegrationBuild=true `
        -p:DebugSymbols=false `
        ("-p:PathMap={0}=/_/" -f $projectDirectory) `
        -p:DebugType=None
    if ($LASTEXITCODE -ne 0) { throw 'La publication Windows a échoué.' }

    Get-ChildItem -LiteralPath $releaseDirectory -Filter '*.pdb' -File | Remove-Item -Force

    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $framework 'csc.exe'
    if (-not (Test-Path $compiler)) { throw 'Compilateur Windows .NET Framework introuvable.' }
    & (Join-Path $PSScriptRoot 'Build-ControlCenter.ps1') -OutputDirectory $releaseDirectory

    foreach ($file in @(
        'installer\Installer-GUI.ps1',
        'installer\Centre-Controle.ps1',
        'installer\Localization.ps1',
        'installer\UiTheme.ps1',
        'installer\DesktopTheme.xaml',
        'installer\Horizon.jpg',
        'installer\WpfTheme.ps1',
        'installer\InstallWindow.xaml',
        'installer\UninstallWindow.xaml',
        'installer\INSTALLER-WINDOWS.cmd',
        'installer\Desinstaller-GUI.ps1',
        'installer\DESINSTALLER-WINDOWS.cmd',
        'README.md',
        'README.en.md',
        'LICENSE',
        'PRIVACY.md'
    )) { Copy-Item (Join-Path $projectDirectory $file) $releaseDirectory -Force }

    # Windows PowerShell 5.1 interprète un fichier UTF-8 sans signature comme du
    # texte ANSI. La signature UTF-8 évite les textes du type "sÃ©curisÃ©e" dans
    # l'installateur, le centre de contrôle et le désinstallateur.
    $utf8WithBom = New-Object System.Text.UTF8Encoding($true)
    $utf8Strict = New-Object System.Text.UTF8Encoding($false, $true)
    Get-ChildItem -LiteralPath $releaseDirectory -Filter '*.ps1' -File | ForEach-Object {
        $scriptContent = [IO.File]::ReadAllText($_.FullName, $utf8Strict)
        [IO.File]::WriteAllText($_.FullName, $scriptContent, $utf8WithBom)
    }

    Compress-Archive -Path (Join-Path $releaseDirectory '*') -DestinationPath $releaseZip -CompressionLevel Optimal -Force

    $payload = Join-Path $buildDirectory 'payload.zip'
    Compress-Archive -Path (Join-Path $releaseDirectory '*') -DestinationPath $payload -CompressionLevel Optimal -Force
    $stagedSetup = Join-Path $buildDirectory 'Setup.exe'
    & $compiler /nologo /target:winexe /codepage:65001 "/out:$stagedSetup" `
        "/win32icon:$appIcon" `
        "/win32manifest:$(Join-Path $projectDirectory 'installer\ControlCenter.manifest')" `
        /reference:System.dll /reference:System.Core.dll /reference:System.Xaml.dll /reference:System.Web.Extensions.dll `
        "/reference:$(Join-Path $framework 'WPF\WindowsBase.dll')" `
        "/reference:$(Join-Path $framework 'WPF\PresentationCore.dll')" `
        "/reference:$(Join-Path $framework 'WPF\PresentationFramework.dll')" `
        /reference:System.IO.Compression.dll `
        /reference:System.IO.Compression.FileSystem.dll `
        "/resource:$payload,payload.zip" `
        "/resource:$(Join-Path $projectDirectory 'installer\DesktopTheme.xaml'),DesktopTheme.xaml" `
        (Join-Path $projectDirectory 'installer\WindowsLanguage.cs') `
        (Join-Path $projectDirectory 'installer\SetupBootstrap.cs')
    if ($LASTEXITCODE -ne 0) { throw "La création de l’installateur EXE a échoué." }

    if ([Diagnostics.FileVersionInfo]::GetVersionInfo($stagedSetup).FileVersion -ne "$Version.0") {
        throw 'Version du Setup absent ou incorrecte.'
    }
    Move-Item -LiteralPath $stagedSetup -Destination $setupExe -Force
    Write-Output $setupExe
    Write-Output $releaseZip
} finally {
    if ($null -eq $originalAppData) {
        Remove-Item Env:APPDATA -ErrorAction SilentlyContinue
    } else {
        $env:APPDATA = $originalAppData
    }
    Remove-GeneratedDirectory $buildDirectory $workRoot
}
