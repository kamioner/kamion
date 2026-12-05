<#
.SYNOPSIS
  Preflight scen buildu #12. Opcja -Build jest przeznaczona dla lidera.
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateSet(1, 2)][int]$Stage = 1,
    [switch]$Build
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/..").Path
Push-Location -LiteralPath $root
try {
    $scope = & uv run --no-project python -B scripts/build12-scope.py --stage $Stage --mode scenes
    if ($LASTEXITCODE) { throw 'Preflight scen #12 nie przeszedł.' }
    $plan = $scope | ConvertFrom-Json
    Write-Host "Etap $Stage. $($plan.expectedCount) regionów z kompletem scen Low, Low Tile, High i High Tile."
    if (-not $Build -or -not $PSCmdlet.ShouldProcess($root, "Zbuduj Windows #12 z etapem $Stage")) { return }

    $commonGit = git rev-parse --path-format=absolute --git-common-dir
    if ($LASTEXITCODE) { throw 'Nie udało się odczytać wspólnego katalogu Git.' }
    $mainRoot = (Resolve-Path -LiteralPath (Split-Path $commonGit)).Path
    if ($root -eq $mainRoot -or (git branch --show-current) -cne 'build12-s25') {
        throw 'Uruchom build w osobnym worktree na gałęzi build12-s25.'
    }
    if (git status --porcelain) { throw 'Build wymaga czystego snapshotu Git.' }
    $revision = git rev-parse HEAD
    if ($LASTEXITCODE) { throw 'Nie udało się odczytać rewizji.' }
    $importStamp = "artifacts/build12-s25/run/etap$Stage/reimport/$revision/reimport.complete"
    if (-not (Test-Path -LiteralPath $importStamp -PathType Leaf)) {
        throw "Brak pliku potwierdzenia reimportu: $importStamp"
    }
    try {
        $stampJson = Get-Content -LiteralPath $importStamp -Raw -Encoding utf8
        $stamp = [System.Text.Json.JsonDocument]::Parse($stampJson)
    }
    catch {
        throw "Nie można odczytać znacznika reimportu jako JSON: $importStamp"
    }
    try {
        $stampRevision = [System.Text.Json.JsonElement]::new()
        if ($stamp.RootElement.ValueKind -ne 'Object' -or
            -not $stamp.RootElement.TryGetProperty('revision', [ref]$stampRevision) -or
            $stampRevision.ValueKind -ne 'String') {
            throw "Znacznik reimportu musi zawierać tekstowe pole 'revision': $importStamp"
        }
        if (-not [string]::Equals($stampRevision.GetString(), $revision, [StringComparison]::Ordinal)) {
            throw "Pole 'revision' znacznika reimportu jest niezgodne z pełnym HEAD ($revision): $importStamp"
        }
    }
    finally {
        $stamp.Dispose()
    }

    & pwsh -NoProfile -File scripts/cab-lod0.ps1 -Require
    if ($LASTEXITCODE) { throw 'Brak pliku kabiny LOD0.' }

    $slot = 'scripts/unity-slot.ps1'
    $owner = 'build12-s25-player'
    & pwsh -NoProfile -File $slot -Acquire -Pool heavy -Owner $owner
    if ($LASTEXITCODE) { throw 'Nie uzyskano slotu heavy.' }
    $oldArtifacts = $env:KAMION_ARTIFACTS_DIR
    try {
        $env:KAMION_ARTIFACTS_DIR = Join-Path $root "artifacts/build12-s25/etap$Stage"
        $buildArgs = @('-Slot', '-SlotOwner', $owner, '-RegionsFile', $plan.regionsFile)
        if ($plan.regionsArgument) { $buildArgs += @('-Regions', $plan.regionsArgument) }
        & pwsh -NoProfile -File scripts/build-windows.ps1 @buildArgs
        if ($LASTEXITCODE) { throw "Build #12 zakończony kodem $LASTEXITCODE." }
    }
    finally {
        $env:KAMION_ARTIFACTS_DIR = $oldArtifacts
        & pwsh -NoProfile -File $slot -Release -Pool heavy -Owner $owner
    }
}
finally {
    Pop-Location
}
