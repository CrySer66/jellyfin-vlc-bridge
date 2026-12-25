#requires -Version 7.2
[CmdletBinding(DefaultParameterSetName='Prepare')]
param(
    [Parameter(ParameterSetName='Check')][switch]$CheckOnly,
    [Parameter(ParameterSetName='Push')][switch]$PushBranch,
    [Parameter(ParameterSetName='Prepare')][string]$OutputDirectory = ''
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
. (Join-Path $PSScriptRoot 'WinGet.Helpers.ps1')

function Read-PublicGitHub([string]$Endpoint) {
    $headers = @{ Accept = 'application/vnd.github+json' }
    if ($env:GITHUB_ACTIONS -eq 'true' -and $env:GH_TOKEN) {
        $headers.Authorization = "Bearer $env:GH_TOKEN"
    }
    Invoke-RestMethod -Uri "https://api.github.com/$Endpoint" -Headers $headers -TimeoutSec 45
}

function Get-SubmissionState {
    $catalog = Read-PublicGitHub "repos/microsoft/winget-pkgs/contents/$packagePath"
    $query = [uri]::EscapeDataString('repo:microsoft/winget-pkgs is:pr "CrySer66.JellyfinVlcBridge" in:title')
    $search = Read-PublicGitHub "search/issues?q=$query&per_page=100&sort=created&order=desc"
    Get-WinGetDecision $version $catalog $search
}

function Invoke-BranchGit {
    & git @args
    if ($LASTEXITCODE -ne 0) { throw "Git a echoue ($($args[0]))." }
}

$packagePath = 'manifests/c/CrySer66/JellyfinVlcBridge'
$info = Get-BridgeSetupInfo (Read-PublicGitHub 'repos/CrySer66/jellyfin-vlc-bridge/releases/latest')
$version = $info.Version
if ($CheckOnly -or $PushBranch) {
    $state = Get-SubmissionState
    Write-Output "$version $state"
    if ($CheckOnly -or $state -ne 'Ready') { return }
}
if (!$OutputDirectory) {
    $OutputDirectory = Join-Path $PSScriptRoot "../outputs/winget/CrySer66.JellyfinVlcBridge/$version"
}
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory, $PWD.Path)
$scratch = Join-Path ([IO.Path]::GetTempPath()) "jvb-winget-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    foreach ($asset in $info.Assets.Values) {
        Invoke-WebRequest -Uri $asset.browser_download_url -OutFile (Join-Path $scratch $asset.name) -TimeoutSec 180
    }
    Assert-BridgeAssets $info $scratch
    $sha = $info.Assets[$info.Name].digest.Substring(7)
    $staging = Join-Path $scratch 'generated'
    & (Join-Path $PSScriptRoot 'New-WinGetManifests.ps1') -Version $version -ReleaseDate $info.Date -InstallerSha256 $sha -OutputDirectory $staging | Out-Null
    if ($IsWindows) {
        $report = & winget validate --manifest $staging --output-locale en-US --disable-interactivity 2>&1
        Assert-WinGetValidation $LASTEXITCODE ($report -join [Environment]::NewLine)
    } elseif ($PushBranch) {
        throw 'La soumission requiert Windows et winget validate.'
    }
    $files = @(Get-ChildItem -LiteralPath $staging -Filter '*.yaml' -File)
    if (!$PushBranch) {
        if (Test-Path -LiteralPath $OutputDirectory) {
            $extra = Get-ChildItem -LiteralPath $OutputDirectory -Force | Where-Object { $_.Name -notin $files.Name -or $_.Attributes -band [IO.FileAttributes]::ReparsePoint }
            if ($extra) { throw 'Le dossier contient des fichiers inattendus.' }
        }
        New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
        $files | Copy-Item -Destination $OutputDirectory
        Write-Output $OutputDirectory
        return
    }

    $branch = "update/cryser66-jellyfinvlcbridge-$version"
    $fork = 'https://github.com/CrySer66/winget-pkgs.git'
    $compare = "https://github.com/microsoft/winget-pkgs/compare/master...CrySer66:winget-pkgs:$branch" + '?expand=1'
    if (Invoke-BranchGit ls-remote --heads $fork "refs/heads/$branch") {
        throw "Branche existante. Verifier son contenu sans la remplacer. $compare"
    }
    $repo = Join-Path $scratch 'catalog'
    Invoke-BranchGit clone --quiet --single-branch --depth 1 --sparse --filter=blob:none --branch master https://github.com/microsoft/winget-pkgs.git $repo
    Invoke-BranchGit -C $repo sparse-checkout set $packagePath
    Invoke-BranchGit -C $repo switch -c $branch
    $target = Join-Path $repo "$packagePath/$version"
    New-Item -ItemType Directory -Path $target | Out-Null
    $files | Copy-Item -Destination $target
    Invoke-BranchGit -C $repo add -- "$packagePath/$version"
    $changes = @(Invoke-BranchGit -C $repo diff --cached --name-only)
    $expected = @($files | ForEach-Object { "$packagePath/$version/$($_.Name)" })
    if (Compare-Object $expected $changes) { throw 'Diff WinGet inattendu.' }
    Invoke-BranchGit -C $repo diff --cached --check
    $title = "Update: CrySer66.JellyfinVlcBridge to $version"
    Invoke-BranchGit -C $repo -c user.name=CrySer66 -c user.email=194427812+CrySer66@users.noreply.github.com commit -m $title
    $state = Get-SubmissionState
    if ($state -ne 'Ready') { Write-Output "$version $state"; return }
    Invoke-BranchGit -C $repo push $fork "HEAD:refs/heads/$branch"
    Write-Output $compare
} finally {
    Remove-Item -LiteralPath $scratch -Recurse -Force
}
