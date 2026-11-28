<#
.SYNOPSIS
  Renderuje zestaw odbioru wizualnego builda #11 z zaimportowanych scen High.
.EXAMPLE
  pwsh artifacts/build11-s25/vqa-accept.ps1 -Phase after
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('before', 'after')]
    [string]$Phase,
    [string]$Worktree = (Join-Path $PSScriptRoot '../..'),
    [string]$OutDir,
    [string]$SlotOwner = 'build11-s25-vqa'
)

$ErrorActionPreference = 'Stop'
$Worktree = (Resolve-Path -LiteralPath $Worktree).Path
if (-not $OutDir) { $OutDir = Join-Path $Worktree 'artifacts/build11-s25/results/vqa-accept' }
$OutDir = [IO.Path]::GetFullPath($OutDir, (Get-Location).Path)
$slotScript = Join-Path $Worktree 'scripts/unity-slot.ps1'
$vqaScript = Join-Path $Worktree 'scripts/visual-qa.ps1'
$views = [ordered]@{
    'tykocin'   = @('look-narew-portal-s', 'water-oblique-bridge', 'look-tykocin-plaza-se')
    'knyszyn-w' = @('dk65-polna', 'dk65-goniadzka')
    'dk65-07'   = @('drive-kozince')
}

Push-Location -LiteralPath $Worktree
try {
    foreach ($tile in $views.Keys) {
        $scenePath = "game/Assets/_Generated/World/$tile/World_${tile}_High.unity"
        if (-not (Test-Path -LiteralPath $scenePath -PathType Leaf)) {
            throw "Brak sceny $scenePath. Zaimportuj kafel $tile w High przed odbiorem $Phase."
        }
    }

    $gitDir = git rev-parse --path-format=absolute --git-common-dir
    if ($LASTEXITCODE -ne 0) { throw 'Nie udało się znaleźć głównego katalogu repozytorium.' }
    $phoneLock = Join-Path (Split-Path -Parent $gitDir) 'artifacts/locks/PHONE_RUN'
    $restore = @(
        'game/Assets/_Project/Rendering/Settings/Lighting/M_Sky.mat',
        'game/ProjectSettings/QualitySettings.asset',
        'game/ProjectSettings/ProjectSettings.asset'
    )

    & pwsh -NoProfile -File $slotScript -Acquire -Pool heavy -Owner $SlotOwner
    if ($LASTEXITCODE -ne 0) { throw "Nie udało się zająć slotu heavy ($LASTEXITCODE)." }
    try {
        $dirty = git status --porcelain -- @restore
        if ($LASTEXITCODE -ne 0) { throw 'Nie udało się sprawdzić plików zmienianych przez Unity.' }
        if ($dirty) { throw "Zabezpiecz istniejące zmiany przed renderem: $($dirty -join ', ')." }

        try {
            foreach ($tile in $views.Keys) {
                $scene = "World_${tile}_High"
                $cameras = $views[$tile]
                foreach ($lighting in @('clear', 'overcast')) {
                    while (Test-Path -LiteralPath $phoneLock) { Start-Sleep -Seconds 60 }
                    $destination = Join-Path $OutDir "$Phase/$tile/High-$lighting"
                    $started = [DateTime]::UtcNow
                    & pwsh -NoProfile -File $vqaScript -Scene $scene -BuildTarget Win64 -Tier High -Pc `
                        -Width 1920 -Height 1080 -Neighbours none -Lighting $lighting `
                        -Cameras ($cameras -join ',') -OutputDir $destination
                    if ($LASTEXITCODE -ne 0) { throw "Visual QA $scene / $lighting zakończone kodem $LASTEXITCODE." }

                    $missing = @(foreach ($camera in $cameras) {
                        $png = Get-Item -LiteralPath (Join-Path $destination "$camera.png") -ErrorAction SilentlyContinue
                        if (-not $png -or $png.Length -eq 0 -or $png.LastWriteTimeUtc -lt $started) { $camera }
                    })
                    if ($missing.Count) { throw "Brak świeżych PNG w ${destination}: $($missing -join ', ')." }
                }
            }
        } finally {
            $changed = @(git diff --name-only -- @restore)
            if ($LASTEXITCODE -ne 0) { throw 'Nie udało się sprawdzić skutków ubocznych Unity.' }
            if ($changed.Count) {
                git restore --worktree -- @changed
                if ($LASTEXITCODE -ne 0) { throw 'Nie udało się przywrócić plików po renderze.' }
            }
        }
    } finally {
        & pwsh -NoProfile -File $slotScript -Release -Pool heavy -Owner $SlotOwner
        if ($LASTEXITCODE -ne 0) { throw "Nie udało się zwolnić slotu heavy ($LASTEXITCODE)." }
    }
} finally {
    Pop-Location
}
