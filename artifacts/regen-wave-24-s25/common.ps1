$wave24Dir = $PSScriptRoot
. "$wave24Dir/../regen-wave-19-s25/common.ps1"
$package = $wave24Dir
$waveName = 'regen-wave-24-s25'
$stateDir = "$package/run"
$evidenceDir = "$mainRoot/artifacts/$waveName"
$planDir = "$waveRoot/Data/Plans/d67-etap6"
$tiles = @((Import-Csv "$planDir/queue.csv").tile)
$newTiles = $tiles
$route = @((Import-Csv "$planDir/przejazd.csv").region)
$dk65 = @(1..7 | ForEach-Object { 'dk65-grajewo-{0:D2}' -f $_ })
$anchors = @('monki') + $dk65
$expected = @(1..21 | ForEach-Object { 'dw670-{0:D2}' -f $_ })
$visits = $anchors + $dk65[5] + $expected + $expected[19]
$spec = (Get-Content "$waveRoot/Data/build_regions.d67-etap6.json" -Raw | ConvertFrom-Json).regions
$seams = @(Import-Csv "$planDir/szwy.csv")
if (($tiles -join ',') -cne ($expected -join ',') -or
    ($route -join ',') -cne ($visits -join ',') -or
    ($spec -join ',') -cne ((@('d67-full') + $dk65 + $tiles) -join ',') -or
    ($seams.z -join ',') -cne ($route[0..29] -join ',') -or
    ($seams.do -join ',') -cne ($route[1..30] -join ',')) { throw 'Niespójna kolejka, przejazd, szwy lub zestaw regionów etapu 6.' }

$stage = 6
$dependencyStages = @(1,2,3)
$pilotTiles = @()
. "$package/../regen-wave-20-s25/wave-runtime.ps1"
