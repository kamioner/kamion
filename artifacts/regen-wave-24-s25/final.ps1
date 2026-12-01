[CmdletBinding(SupportsShouldProcess)]
param([switch]$VisualAccepted)
. "$PSScriptRoot/common.ps1"
$action = if ($VisualAccepted) { 'Zweryfikuj odciski dowodów i opublikuj katalog, linki oraz graf' }
          else { 'Sprawdź korytarze, szwy i budżety, wykonaj pary High clear/overcast' }
if (!$PSCmdlet.ShouldProcess(($route -join ', '), $action)) { return }
Invoke-RegionalFinal ([bool]$VisualAccepted)
