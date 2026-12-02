[CmdletBinding(SupportsShouldProcess)]
param()
. "$PSScriptRoot/common.ps1"
if (!$PSCmdlet.ShouldProcess(($anchors -join ', '), 'Zweryfikuj źródła i zapisz bazę High clear/overcast')) { return }
Assert-Dk19SourceMasks
Invoke-RegionalPrepare -CheckAnchorTerrain
