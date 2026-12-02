[CmdletBinding(SupportsShouldProcess)]
param([switch]$PilotAccepted)
. "$PSScriptRoot/common.ps1"
$selected = if ($PilotAccepted) { $tiles } else { $pilotTiles }
if (!$PSCmdlet.ShouldProcess(($selected -join ', '), 'Zbuduj i zaimportuj wybraną fazę fali 27')) { return }
Assert-Dk19SourceMasks
if ($PilotAccepted) {
    $stamp = "$stateDir/dk19-pilot-visual.checked"
    if (!(Test-Path -LiteralPath $stamp) -or
        (Get-Content -LiteralPath $stamp -Raw).Trim() -cne (Get-Dk19PilotStamp)) {
        throw 'Wykonaj pilot-qa.ps1 i obejrzyj aktualne PNG obu jezdni oraz wiaduktu.'
    }
}
Invoke-RegionalChain $selected ([bool]$PilotAccepted) -CheckAnchorTerrain
