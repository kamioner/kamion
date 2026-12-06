# Release #12 — przygotowanie (bez Unity), wg artifacts/codex-build12-integ4-s25/WYNIKI.md
$ErrorActionPreference = 'Stop'
$repo = 'C:/Users/matma/Documents/Claude/kamion'
Set-Location $repo
$releaseSha = 'c4ba86cd503d56714b0a32bb89a932fdbe97298d'
"releaseSha=$releaseSha $(Get-Date -Format T)"
Get-PSDrive C,E | Format-Table -AutoSize | Out-String
pwsh scripts/new-agent-worktree.ps1 -Name build12-s25 -Base $releaseSha -Drive E -NoLibrary
if ($LASTEXITCODE) { throw 'Nie utworzono worktree.' }
Set-Location E:/kamion-wt/build12-s25
if ((git rev-parse HEAD) -ne $releaseSha) { throw 'HEAD worktree różny od releaseSha.' }
if ((Get-Item Data/raw/derived).LinkType -ne 'Junction') { throw 'Sprawdź połączenie z publikacją.' }
$stage = 2
$wg = "$repo/scripts/cli-jobs/wgpy.cmd"
& $wg -X utf8 -B scripts/build12-scope.py --stage $stage --mode reimport
if ($LASTEXITCODE) { throw 'Niekompletne wejścia reimportu.' }
"scope reimport OK $(Get-Date -Format T)"
pwsh scripts/cab-lod0.ps1 -Require
if ($LASTEXITCODE) { throw 'Brak wymaganej kabiny LOD0.' }
"cab-lod0 OK $(Get-Date -Format T)"
$integration = "D:/kamion-wt/codex-build12-integ3-s25"
$n = 0; $copied = 0
foreach ($asset in Import-Csv "$repo/artifacts/codex-build12-integ3-s25/shared-assets.csv") {
    $from = Join-Path $integration $asset.path
    $dest = Join-Path (Get-Location).Path $asset.path
    if ((Get-FileHash -LiteralPath $from -Algorithm SHA256).Hash -ine $asset.lane_1) { throw "Niezgodne źródło: $($asset.path)" }
    if (Test-Path -LiteralPath $dest) {
        if ((Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash -ine $asset.lane_1) { throw "Inna wersja PBR: $($asset.path)" }
    } else {
        New-Item -ItemType Directory -Force (Split-Path -Parent $dest) | Out-Null
        Copy-Item -LiteralPath $from -Destination $dest
        if ((Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash -ine $asset.lane_1) { throw "Błąd kopii PBR: $($asset.path)" }
        $copied++
    }
    $n++
}
"PBR $n plikow, skopiowano $copied $(Get-Date -Format T)"
$import = 'artifacts/regen-wave-18-s25/reimport-all.ps1'
foreach ($candidate in 1,2) {
    pwsh -NoProfile -File $import -Build12Stage $stage -Lanes $candidate -WhatIf
    "Podglad $candidate torow, exit=$LASTEXITCODE"
}
Get-PSDrive C,E | Format-Table -AutoSize | Out-String
"prep done $(Get-Date -Format T)"
