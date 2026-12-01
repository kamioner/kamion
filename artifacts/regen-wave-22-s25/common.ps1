$wave22Dir = $PSScriptRoot
. "$wave22Dir/../regen-wave-19-s25/common.ps1"
# Import i shim pozostają wspólne z falą 19.
$package = $wave22Dir
$waveName = 'regen-wave-22-s25'
$stateDir = "$package/run"
$evidenceDir = "$mainRoot/artifacts/$waveName"
$planDir = "$waveRoot/Data/Plans/d67-etap4"
$newTiles = @((Import-Csv "$planDir/queue.csv").tile)
$tiles = $newTiles
$anchors = @('bialystok-wygoda','dk8-wasilkow-01')
$route = @($anchors[0]) + $tiles
$expected = @(1..8 | ForEach-Object { 'dw676-suprasl-{0:D2}' -f $_ })
$spec = (Get-Content "$waveRoot/Data/build_regions.d67-etap4.json" -Raw | ConvertFrom-Json).regions
$seams = @(Import-Csv "$planDir/szwy.csv")
if (($tiles -join ',') -cne ($expected -join ',') -or
    ($spec -join ',') -cne ((@('d67-full') + $tiles) -join ',') -or
    ($seams.z -join ',') -cne ($route[0..7] -join ',') -or
    ($seams.do -join ',') -cne ($route[1..8] -join ',')) { throw 'Niespójna kolejka, szwy lub zestaw scen DW676.' }

function Assert-Prepared {
    if (!(Test-Path "$stateDir/prepare.done")) { throw 'Najpierw wykonaj prepare po odbiorze fali 21 i danych etapu 4.' }
}
