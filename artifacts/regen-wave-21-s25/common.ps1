$wave21Dir = $PSScriptRoot
. "$wave21Dir/../regen-wave-19-s25/common.ps1"
# Import i shim pozostają wspólne z falą 19.
$package = $wave21Dir
$waveName = 'regen-wave-21-s25'
$stateDir = "$package/run"
$evidenceDir = "$mainRoot/artifacts/$waveName"
$planDir = "$waveRoot/Data/Plans/d67-etap3"
$newTiles = @((Import-Csv "$planDir/queue.csv").tile)
$tiles = $newTiles
$anchors = @('monki')
$route = $anchors + $tiles
$expected = @(1..23 | ForEach-Object { 'dk65-grajewo-{0:D2}' -f $_ })
$spec = (Get-Content "$waveRoot/Data/build_regions.d67-etap3.json" -Raw | ConvertFrom-Json).regions
$seams = @(Import-Csv "$planDir/szwy.csv")
if (($tiles -join ',') -cne ($expected -join ',') -or
    ($spec -join ',') -cne ((@('d67-full') + $tiles) -join ',') -or
    ($seams.z -join ',') -cne ($route[0..22] -join ',') -or
    ($seams.do -join ',') -cne ($route[1..23] -join ',')) { throw 'Niespójna kolejka, szwy lub zestaw scen DK65 N.' }

$stage = 3
$dependencyStages = @(1,2)
$pilotTiles = @((Import-Csv "$planDir/queue.csv" | Where-Object fala -CEQ 'pilot').tile)
. "$package/../regen-wave-20-s25/wave-runtime.ps1"
