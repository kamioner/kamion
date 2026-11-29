[CmdletBinding(SupportsShouldProcess, DefaultParameterSetName='Chain')]
param(
    [Parameter(ParameterSetName='Chain')][ValidateSet('A','B','C','D','E')][string]$Chain = 'A',
    [Parameter(ParameterSetName='Chain')][ValidateSet('All','Priority','Remaining')][string]$Phase = 'All',
    [Parameter(Mandatory, ParameterSetName='Tile')][string]$Tile
)

. "$PSScriptRoot/common.ps1"
$plan = @(if ($PSCmdlet.ParameterSetName -eq 'Tile') {
    $queue | Where-Object tile -CEQ $Tile
} else {
    $queue | Where-Object {
        $_.chain -ceq $Chain -and (
            $Phase -eq 'All' -or
            ($Phase -eq 'Priority' -and $_.tile -cin $priorityQueue.tile) -or
            ($Phase -eq 'Remaining' -and $_.tile -cnotin $priorityQueue.tile))
    }
})
if (-not $plan.Count) {
    if ($Tile) { throw "Kafel poza kolejką: $Tile" }
    throw "Brak kafli w łańcuchu $Chain."
}
foreach ($entry in $plan) {
    Write-Host "$($entry.chain) $($entry.tile): odsłonięte=$($entry.odsloniete_przy_plocie) build_s=$($entry.build_s) total_s=$($entry.total_s) pomiar_fala=$($entry.source_wave)"
}
Write-Host 'Plan: heavy: build_world --context, far_field, export-route, KNAV v2, fidelity -> serializowany import Win64 Low+High -> commit.'
Write-Host "Zakres fali: $($queue.Count) kafli. Druga tura po zakończeniu $($priorityQueue.Count) priorytetowych. Python: $python"
if (-not $PSCmdlet.ShouldProcess(($plan.tile -join ', '), 'Uruchom regenerację i import')) { return }

Initialize-WaveRuntime
if (-not (Test-Path -LiteralPath "$stateDir/prepare.done")) { throw 'Najpierw uruchom prepare.ps1.' }
foreach ($entry in $plan) {
    if (Test-Path -LiteralPath "$waveDir/STOP") { throw 'STOP: zatrzymano przed następnym kaflem.' }
    if ($Phase -eq 'All' -and -not $Tile -and $entry.tile -cnotin $priorityQueue.tile -and (Get-PendingPriorityTiles)) {
        Write-Host "Priorytety łańcucha $Chain gotowe. Po ukończeniu pierwszej tury w A–E uruchom chain.ps1 -Chain $Chain -Phase Remaining."
        return
    }
    Invoke-WaveTile $entry.tile
    & "$waveDir/commit.ps1" -Tile $entry.tile
}
