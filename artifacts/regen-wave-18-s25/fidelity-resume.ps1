# Wznów od fidelity po sprawdzeniu logu najnowszej budowy kafla.
param([Parameter(Mandatory)][string]$Tile, [Parameter(Mandatory)][ValidatePattern('^[A-E]$')][string]$Chain)
. "$PSScriptRoot/common.ps1"
Initialize-WaveRuntime
if (-not (Test-Path -LiteralPath "$stateDir/prepare.done")) { throw 'Najpierw uruchom prepare.ps1.' }
if (Test-Path -LiteralPath "$waveDir/STOP") { throw 'STOP: zatrzymano przed wznowieniem kafla.' }
$entry = $queue | Where-Object tile -CEQ $Tile
if (-not $entry -or $entry.chain -ne $Chain) { throw "Kafel $Tile nie należy do łańcucha $Chain." }
$log = "$evidenceDir/logs/tile-$Tile.log"
$worldReady = "$stateDir/tiles/$Tile.world"
$lock = Enter-WaveLock "tiles/$Tile"
try {
    if (-not (Test-Path -LiteralPath $worldReady)) {
        $lines = @(Get-Content -LiteralPath $log)
        $start = -1
        for ($i = $lines.Count - 1; $i -ge 0; $i--) { if ($lines[$i] -match 'BEGIN build_world') { $start = $i; break } }
        if ($start -lt 0) { throw "Brak BEGIN build_world w $log." }
        $tail = $lines[$start..($lines.Count - 1)]
        foreach ($step in 'build_world', 'far_field', 'export-route') {
            if (-not ($tail -match "END $step exit=0 ")) { throw "Etap $step nie zakończył się exit=0 w bieżącym przebiegu ($log)." }
        }
        Invoke-WithHeavySlot "$waveName-$Tile" $log {
            Invoke-WaveNavMap $Tile $log
            Invoke-WaveFidelity $Tile $log
        }
        Set-Content -LiteralPath $worldReady -Value (Get-Date -Format o)
    }
}
finally { $lock.Dispose() }
& "$PSScriptRoot/chain.ps1" -Chain $Chain
