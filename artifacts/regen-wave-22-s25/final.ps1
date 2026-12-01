[CmdletBinding(SupportsShouldProcess)]
param([switch]$VisualAccepted)
. "$PSScriptRoot/common.ps1"
$action = if ($VisualAccepted) { 'Zweryfikuj odciski dowodĂłw i opublikuj katalog, linki oraz graf' }
          else { 'SprawdĹş korytarze, szwy i budĹĽety, wykonaj pary High clear/overcast' }
if (!$PSCmdlet.ShouldProcess(($route -join ', '), $action)) { return }
Invoke-RegionalFinal ([bool]$VisualAccepted)
