[CmdletBinding(SupportsShouldProcess)]
param([switch]$VisualAccepted)
. "$PSScriptRoot/common.ps1"
$action = if ($VisualAccepted) { 'Zweryfikuj dowody i opublikuj graf, linki oraz katalog' }
          else { 'Sprawdź przejazdy, szwy i budżety, wykonaj High clear/overcast' }
if (!$PSCmdlet.ShouldProcess(($route -join ', '), $action)) { return }
Assert-Dk19SourceMasks
Invoke-RegionalFinal ([bool]$VisualAccepted)
