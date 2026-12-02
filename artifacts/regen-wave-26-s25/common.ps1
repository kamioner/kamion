$wave26Dir = $PSScriptRoot
. "$wave26Dir/../regen-wave-19-s25/common.ps1"
$package = $wave26Dir
$waveName = 'regen-wave-26-s25'
$stateDir = "$package/run"
$evidenceDir = "$mainRoot/artifacts/$waveName"
$planDir = "$waveRoot/Data/Plans/d67-etap8"
$queue = @(Import-Csv "$planDir/queue.csv")
$tiles = @($queue.tile)
$newTiles = $tiles
$anchors = @('s8-12')
$route = $anchors + $tiles
$expected = @(1..23 | ForEach-Object { 's8-zambrow-{0:D2}' -f $_ })
$visits = @(Import-Csv "$planDir/przejazd.csv")
$reverse = $route.Clone()
[array]::Reverse($reverse)
$spec = (Get-Content "$waveRoot/Data/build_regions.d67-etap8.json" -Raw | ConvertFrom-Json).regions
$baseSpec = (Get-Content "$waveRoot/Data/build_regions.d67-etap1.json" -Raw | ConvertFrom-Json).regions
$seams = @(Import-Csv "$planDir/szwy.csv")
if (($tiles -join ',') -cne ($expected -join ',') -or
    ($queue.depends_on -join ',') -cne ($route[0..22] -join ',') -or
    (($visits | Where-Object kierunek -CEQ 'tam').region -join ',') -cne ($route -join ',') -or
    (($visits | Where-Object kierunek -CEQ 'powrot').region -join ',') -cne ($reverse -join ',') -or
    ($anchors[0] -cnotin $baseSpec) -or
    ($spec -join ',') -cne ((@($baseSpec) + $tiles) -join ',') -or
    ($seams.z -join ',') -cne ($route[0..22] -join ',') -or
    ($seams.do -join ',') -cne ($tiles -join ',') -or
    @($seams | Where-Object { ($_.'przecięcia_EPSG2180' -split ' / ').Count -ne 2 }).Count) {
    throw 'Niespójna kolejka, kierunki, szwy lub zestaw regionów etapu 8.'
}
$stage = 8
$dependencyStages = @(1,7)
$pilotTiles = @()
. "$package/../regen-wave-20-s25/wave-runtime.ps1"
