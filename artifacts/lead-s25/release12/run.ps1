# Release #12 — TruckBuild, reimport (1 tor), preflight scen. Bez VQA i bez builda.
$ErrorActionPreference = 'Stop'
$repo = 'C:/Users/matma/Documents/Claude/kamion'
$releaseSha = 'c4ba86cd503d56714b0a32bb89a932fdbe97298d'
$stage = 2; $lanes = 1
Set-Location E:/kamion-wt/build12-s25
if ((git rev-parse HEAD) -ne $releaseSha) { throw 'HEAD worktree różny od releaseSha.' }
$phoneLock = "$repo/artifacts/locks/PHONE_RUN"
if (Test-Path -LiteralPath $phoneLock) { throw 'PHONE_RUN zajęty.' }
"TruckBuild start $(Get-Date -Format T)"
$owner = 'build12-s25-truck'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy dla TruckBuild.' }
try {
    pwsh artifacts/build11-s25/measure.ps1 -Steps TruckBuild -SlotOwner $owner
    if ($LASTEXITCODE) { throw 'TruckBuild nie przeszedł.' }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
"TruckBuild OK $(Get-Date -Format T)"
if (git diff --name-only -- game/ProjectSettings/QualitySettings.asset) { git checkout -- game/ProjectSettings/QualitySettings.asset }
$st = git status --porcelain
if ($st) { $st; throw 'Zmiany po TruckBuild — przegląd lidera.' }
if (Test-Path -LiteralPath $phoneLock) { throw 'PHONE_RUN zajęty.' }
"reimport start $(Get-Date -Format T)"
pwsh -NoProfile -File artifacts/regen-wave-18-s25/reimport-all.ps1 -Build12Stage $stage -Lanes $lanes
if ($LASTEXITCODE) { throw 'Reimport nie przeszedł.' }
if (-not (Test-Path "artifacts/build12-s25/run/etap$stage/reimport/$releaseSha/reimport.complete")) { throw 'Brak stempla reimportu dla HEAD.' }
"reimport OK $(Get-Date -Format T)"
pwsh scripts/build-12.ps1 -Stage $stage
if ($LASTEXITCODE) { throw 'Preflight scen nie przeszedł.' }
"preflight OK $(Get-Date -Format T)"
Get-PSDrive C,E | Format-Table -AutoSize | Out-String
