$wave20Dir = $PSScriptRoot
. "$wave20Dir/../regen-wave-19-s25/common.ps1"
# Import i shim pozostają wspólne z falą 19.
$package = $wave20Dir
$waveName = 'regen-wave-20-s25'
$stateDir = "$package/run"
$evidenceDir = "$mainRoot/artifacts/$waveName"
$planDir = "$waveRoot/Data/Plans/d67-etap2"
$newTiles = @((Import-Csv "$planDir/queue.csv").tile)
$tiles = $newTiles
$anchors = @('bialystok-krywlany','dw669-wiadukt')
$route = $anchors + $tiles
$expected = @(1..13 | ForEach-Object { 'dw678-{0:D2}' -f $_ })
$spec = (Get-Content "$waveRoot/Data/build_regions.d67-etap2.json" -Raw | ConvertFrom-Json).regions
$seams = @(Import-Csv "$planDir/szwy.csv")
if (($tiles -join ',') -cne ($expected -join ',') -or
    ($spec -join ',') -cne ((@('d67-full','dw669-wiadukt') + $tiles) -join ',') -or
    ($seams.z -join ',') -cne ($route[0..13] -join ',') -or
    ($seams.do -join ',') -cne ($route[1..14] -join ',')) { throw 'Niespójna kolejka, szwy lub zestaw scen DW678.' }

function Assert-Prepared {
    if (!(Test-Path "$stateDir/prepare.done")) { throw 'Najpierw wykonaj prepare po odbiorze fali 19 i danych etapu 2.' }
}
