param(
    [Parameter(Mandatory)][string]$Plan,
    [Parameter(Mandatory)][ValidateSet('A','B','C','D','E')][string]$Lane
)

. "$PSScriptRoot/common.ps1"
. "$PSScriptRoot/reimport-files.ps1"
$run = Split-Path -Parent $Plan
$bases = Get-Content -LiteralPath "$run/library/plant-bases.json" -Raw | ConvertFrom-Json -AsHashtable
$job = Get-Content -LiteralPath $Plan -Raw | ConvertFrom-Json | Where-Object Key -CEQ $Lane
if (-not $job -or ($job.Tiles | Where-Object { $_ -cnotin $fullQueue.tile })) { throw "Nieprawidłowa kolejka $Lane." }
# Każdy proces korzysta ze swojego katalogu Unity i shima z tego samego checkoutu.
$waveDir = "$($job.Worker)/artifacts/$waveName"
Set-Location -LiteralPath $job.Worker
$env:PYTHONPATH = $job.Worker
$env:PYTHONIOENCODING = 'utf-8'
$env:KAMION_ARTIFACTS_DIR = "$evidenceDir/reimport/$Lane"
$stateDir = "$run/$Lane"
New-Item -ItemType Directory -Force $stateDir | Out-Null
$laneLock = Enter-WaveLock "worker-$Lane"
try {
    foreach ($tile in $job.Tiles) {
        if (Test-Path -LiteralPath "$PSScriptRoot/STOP") { throw 'STOP przed kolejnym importem.' }
        $target = "game/Assets/_Generated/World/$tile"
        $marker = "$run/done/$tile"
        if (Test-Path -LiteralPath $marker) {
            Assert-TileScenes $tile $target
            Write-Host "$tile gotowy"
            continue
        }
        $log = "$evidenceDir/logs/reimport-$tile.log"
        $before = [DateTime]::UtcNow
        Invoke-WaveUnity "$waveName-$Lane-$tile" $log { Invoke-WaveImport $tile $log }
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
        Set-Content -LiteralPath $marker -Value $batchLog.FullName
    }
}
finally { $laneLock.Dispose() }
