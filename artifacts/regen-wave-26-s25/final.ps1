[CmdletBinding(SupportsShouldProcess)]
param([switch]$VisualAccepted)
. "$PSScriptRoot/common.ps1"
$action = if ($VisualAccepted) { 'Zweryfikuj dowody i opublikuj katalog, linki oraz graf' }
          else { 'Sprawdź oba kierunki, szwy i budżety, wykonaj pary High clear/overcast' }
if (!$PSCmdlet.ShouldProcess(($route -join ', '), $action)) { return }
Invoke-RegionalFinal ([bool]$VisualAccepted) 'tests/gis/test_d67_etap8.py'
