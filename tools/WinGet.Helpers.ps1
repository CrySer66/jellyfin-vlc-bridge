# Helpers shared by the submission script and the offline tests.
function Get-BridgeSetupInfo($Release) {
    if ($Release.draft -ne $false -or $Release.prerelease -ne $false -or
        $Release.tag_name -cnotmatch '^v(\d+\.\d+\.\d+)$' -or !$Release.published_at) {
        throw 'Une Release stable publiee avec un tag vX.Y.Z est requise.'
    }
    $version = $Matches[1]
    $date = ([DateTimeOffset]$Release.published_at).UtcDateTime.ToString('yyyy-MM-dd')
    $prefix = "https://github.com/CrySer66/jellyfin-vlc-bridge/releases/download/v$version"
    $name = "JellyfinVlcBridge-$version-Setup.exe"
    $assets = @{}
    foreach ($file in @($name, 'SHA256SUMS.txt')) {
        $items = @($Release.assets | Where-Object { $_.name -ceq $file })
        if ($items.Count -ne 1 -or $items[0].state -ne 'uploaded' -or
            $items[0].browser_download_url -cne "$prefix/$file" -or
            $items[0].digest -notmatch '^sha256:[0-9a-f]{64}$' -or $items[0].size -le 0) {
            throw "Fichier absent, ambigu ou non verifiable pour v$version ($file)."
        }
        $assets[$file] = $items[0]
    }
    [pscustomobject]@{Version=$version; Date=$date; Name=$name; Assets=$assets}
}

function Assert-BridgeAssets($Info, [string]$Directory) {
    foreach ($asset in $Info.Assets.Values) {
        $path = Join-Path $Directory $asset.name
        $digest = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        if ((Get-Item -LiteralPath $path).Length -ne $asset.size -or "sha256:$digest" -ne $asset.digest) {
            throw "Taille ou empreinte GitHub incorrecte pour $($asset.name)."
        }
    }
    $lines = @(Get-Content -LiteralPath (Join-Path $Directory 'SHA256SUMS.txt') |
        Where-Object { $_ -match ('^[a-f0-9]{64}\s+\*?' + [regex]::Escape($Info.Name) + '$') })
    if ($lines.Count -ne 1 -or "sha256:$($lines[0].Substring(0,64))" -ne $Info.Assets[$Info.Name].digest) {
        throw 'Le fichier SHA256SUMS.txt doit confirmer exactement une fois le Setup publie.'
    }
}

function Get-WinGetDecision([string]$Version, $Catalog, $Search) {
    $known = @($Catalog | Where-Object { $_.type -eq 'dir' })
    if (!$known.Count -or @($known | Where-Object { $_.name -notmatch '^\d+\.\d+\.\d+$' }).Count) {
        throw 'Catalogue WinGet incomplet ou inattendu.'
    }
    if ($known | Where-Object { [version]$_.name -ge [version]$Version }) { return 'Published' }
    if ($Search.incomplete_results -ne $false -or $null -eq $Search.total_count -or
        $Search.total_count -ne @($Search.items).Count) { throw 'Recherche GitHub incomplete.' }
    $pattern = '(?<![\d.])' + [regex]::Escape($Version) + '(?![\d.])'
    foreach ($pr in $Search.items) {
        if ($pr.state -eq 'open') { return "Pending $($pr.html_url)" }
        if ($pr.title -match $pattern) { return "Review $($pr.html_url)" }
    }
    return 'Ready'
}

function Assert-WinGetValidation([int]$ExitCode, [string]$Report) {
    if ($ExitCode -eq 0) { return }
    # The EXE supports /quiet only. Never accept additional warnings.
    $warnings = @($Report -split '\r?\n' | Where-Object { $_.Trim() })
    if ($ExitCode -ne -1978335192 -or $warnings.Count -ne 2 -or
        $warnings[0] -ne 'Manifest validation succeeded with warnings.' -or
        $warnings[1] -ne 'Manifest Warning: Silent and SilentWithProgress switches are not specified for InstallerType exe. Please make sure the installer can run unattended.') {
        throw "Echec de la validation WinGet ($ExitCode) $Report"
    }
    Write-Warning $warnings[1]
}
