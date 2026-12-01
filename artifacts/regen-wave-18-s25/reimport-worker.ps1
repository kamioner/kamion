param(
    [Parameter(Mandatory)][string]$Plan,
    [Parameter(Mandatory)][ValidateSet('A','B','C','D','E')][string]$Lane,
    [ValidateSet(1, 2)][int]$Build12Stage
)

. "$PSScriptRoot/common.ps1"
. "$PSScriptRoot/reimport-files.ps1"
. "$PSScriptRoot/reimport-worktrees.ps1"
$run = Split-Path -Parent $Plan
$job = Get-Content -LiteralPath $Plan -Raw | ConvertFrom-Json | Where-Object Key -CEQ $Lane
$knownTiles = $fullQueue.tile
if ($Build12Stage) {
    $scope = & uv run --no-project python -B "$waveRoot/scripts/build12-scope.py" --stage $Build12Stage
    if ($LASTEXITCODE) { throw 'Nieprawidłowy zakres #12.' }
    $knownTiles = ($scope | ConvertFrom-Json).regionIds
    $waveName = 'build12-s25'
    $evidenceDir = Join-Path $mainRoot "artifacts/$waveName/etap$Build12Stage"
}
if (-not $job -or ($job.Tiles | Where-Object { $_ -cnotin $knownTiles })) { throw "Nieprawidłowa kolejka $Lane." }
$bases = Get-Content -LiteralPath "$($job.Stage)/plant-bases.json" -Raw | ConvertFrom-Json -AsHashtable
# Każdy proces korzysta ze swojego katalogu Unity i shima z tego samego checkoutu.
$waveDir = "$($job.Worker)/artifacts/$(Split-Path -Leaf $PSScriptRoot)"
Set-Location -LiteralPath $job.Worker
$env:PYTHONPATH = $job.Worker
$env:PYTHONIOENCODING = 'utf-8'
$env:KAMION_ARTIFACTS_DIR = "$evidenceDir/reimport/$Lane"
$stateDir = "$run/$Lane"
New-Item -ItemType Directory -Force $stateDir | Out-Null
$laneLock = Enter-WaveLock "worker-$Lane"
try {
    if ($job.Library -cne (Get-WorkerLibraryFingerprint $job.Worker)) {
        throw "Biblioteka kolejki $Lane różni się od planu."
    }
    $seed = "$($job.Seed)/$($job.Library)"
    foreach ($tile in $job.Tiles) {
        if (Test-Path -LiteralPath "$PSScriptRoot/STOP") { throw 'STOP przed kolejnym importem.' }
        $target = "game/Assets/_Generated/World/$tile"
        $marker = "$run/done/$tile"
        $inputHash = Get-TileImportInput $job.Worker $tile $seed
        $stamp = Read-WaveStamp $marker
        if ($stamp -and (Test-Path -LiteralPath $target -PathType Container) -and
            (Test-TileImport $stamp $inputHash $target @(Get-TileOutputFiles $target))) {
            Assert-TileScenes $tile $target
            Write-Host "$tile gotowy (wejście i sceny zgodne)"
            continue
        }
        $log = "$evidenceDir/logs/reimport-$tile.log"
        $before = [DateTime]::UtcNow
        Invoke-WaveUnity "$waveName-$Lane-$tile" $log {
            Assert-ReimportSpace (Get-ReimportFreeBytes $job.Worker) 0 "przed importem $tile"
            Invoke-WaveImport $tile $log
        }
        Assert-TileScenes $tile $target
        $batchLog = Get-ChildItem -LiteralPath "$env:KAMION_ARTIFACTS_DIR/logs" -Filter "import-region-$tile-*.log" -File |
            Where-Object LastWriteTimeUtc -ge $before | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
        $success = "IMPORT_RESULT: OK region=$tile .* tiers=Low\+High"
        if (-not $batchLog -or -not (Select-String -LiteralPath $batchLog.FullName -Quiet -Pattern $success)) {
            throw "Brak świeżego potwierdzenia importu Low+High dla $tile."
        }
        if (Select-String -LiteralPath $batchLog.FullName -Quiet -Pattern 'instances skipped|no href_m in trees_meta|no multi-view bake') {
            throw "Importer pominął prototyp lub atlas impostora: $($batchLog.FullName)."
        }
        if ($tile -ceq 'bialystok-industrial-c' -and
            -not (Select-String -LiteralPath "$target/WorldC_High_Tile.unity" -SimpleMatch 'm_Name: col_yard_asphalt' -Quiet)) {
            throw 'W scenie kontrolnej C brakuje col_yard_asphalt.'
        }
        $baseDepth = '^\s+groundBaseDepth: (?:[1-9]\d*(?:\.\d+)?|0\.\d*[1-9]\d*)\s*$'
        if ($bases[$tile] -gt 0 -and -not (Select-String -LiteralPath "$target/Instances.asset" -Quiet -Pattern $baseDepth)) {
            throw "Brak wypieczonego wariantu podstaw roślin w $tile."
        }
        if ($inputHash -cne (Get-TileImportInput $job.Worker $tile $seed)) {
            throw "Wejście $tile zmieniło się podczas importu. Ponów reimport."
        }
        Write-WaveStamp $marker @{
            input = $inputHash; output = Get-TileOutput $target @(Get-TileOutputFiles $target)
            log = $batchLog.FullName
        }
    }
}
finally { $laneLock.Dispose() }
