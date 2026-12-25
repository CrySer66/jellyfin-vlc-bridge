#requires -Version 7.2
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'WinGet.Helpers.ps1')

function Assert-Equal($Actual, $Expected) {
    if ($Actual -cne $Expected) { throw "Attendu $Expected, obtenu $Actual" }
}
function Assert-Rejected([scriptblock]$Run) {
    try { & $Run | Out-Null } catch { return }
    throw "Le controle aurait du refuser $Run"
}

$catalog = @(@{type='dir'; name='1.9.9'}, @{type='dir'; name='1.20.0'})
$search = @{incomplete_results=$false; total_count=0; items=@()}
Assert-Equal (Get-WinGetDecision '1.20.1' $catalog $search) 'Ready'
Assert-Equal (Get-WinGetDecision '1.20.0' $catalog $search) 'Published'
Assert-Equal (Get-WinGetDecision '1.10.0' $catalog $search) 'Published'
Assert-Rejected { Get-WinGetDecision '1.20.1' @() $search }
$search.total_count = 1
Assert-Rejected { Get-WinGetDecision '1.20.1' $catalog $search }
$pr = @{state='open'; html_url='example'; title='Update: CrySer66.JellyfinVlcBridge to 1.20.10'}
$search.items = @($pr)
Assert-Equal (Get-WinGetDecision '1.20.1' $catalog $search) 'Pending example'
$pr.state = 'closed'
Assert-Equal (Get-WinGetDecision '1.20.1' $catalog $search) 'Ready'
Assert-Equal (Get-WinGetDecision '1.20.10' $catalog $search) 'Review example'
$search.incomplete_results = $true
Assert-Rejected { Get-WinGetDecision '1.20.1' $catalog $search }
Assert-WinGetValidation 0 'ok'
Assert-Rejected { Assert-WinGetValidation -1978335192 'Other warning' }
Assert-Rejected { Assert-WinGetValidation 1 'error' }

$temp = Join-Path ([IO.Path]::GetTempPath()) "jvb-test-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $temp | Out-Null
try {
    $file = 'JellyfinVlcBridge-1.20.1-Setup.exe'
    $setup = Join-Path $temp $file
    $sums = Join-Path $temp 'SHA256SUMS.txt'
    Set-Content -LiteralPath $setup -Value 'offline fixture'
    $hash = (Get-FileHash $setup).Hash
    Set-Content -LiteralPath $sums -Value "$hash  $file"
    $release = @{
        draft=$false; prerelease=$false; tag_name='v1.20.1'; published_at='2026-03-02T00:30:00+02:00'
        assets=@(foreach ($item in (Get-ChildItem $temp)) {
            @{
                state='uploaded'; name=$item.Name; size=$item.Length
                browser_download_url="https://github.com/CrySer66/jellyfin-vlc-bridge/releases/download/v1.20.1/$($item.Name)"
                digest="sha256:$((Get-FileHash $item.FullName).Hash)"
            }
        })
    }
    $info = Get-BridgeSetupInfo $release
    Assert-Equal $info.Date '2026-03-01'
    Assert-BridgeAssets $info $temp
    Add-Content -LiteralPath $setup -Value 'modified'
    Assert-Rejected { Assert-BridgeAssets $info $temp }
    Set-Content -LiteralPath $setup -Value 'offline fixture'
    Set-Content -LiteralPath $sums -Value "$('0' * 64)  $file"
    $info.Assets['SHA256SUMS.txt'].digest = "sha256:$((Get-FileHash $sums).Hash)"
    Assert-Rejected { Assert-BridgeAssets $info $temp }
    $release.draft = $true
    Assert-Rejected { Get-BridgeSetupInfo $release }
    $release.draft = $false
    $release.prerelease = $true
    Assert-Rejected { Get-BridgeSetupInfo $release }
    $release.prerelease = $false
    $release.assets[0].browser_download_url = 'https://example.org/setup.exe'
    Assert-Rejected { Get-BridgeSetupInfo $release }
} finally {
    Remove-Item -LiteralPath $temp -Recurse -Force
}
Write-Host 'Controles WinGet hors reseau valides.'
