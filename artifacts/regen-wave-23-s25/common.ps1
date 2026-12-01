$wave23Dir = $PSScriptRoot
. "$wave23Dir/../regen-wave-19-s25/common.ps1"
# Import i shim pozostają wspólne z falą 19.
$package = $wave23Dir
$waveName = 'regen-wave-23-s25'
$stateDir = "$package/run"
$evidenceDir = "$mainRoot/artifacts/$waveName"
$planDir = "$waveRoot/Data/Plans/d67-etap5"
$newTiles = @((Import-Csv "$planDir/queue.csv").tile)
$tiles = $newTiles
$anchors = @('dk8-korycin-01')
$route = $anchors + $tiles
$expected = @(2..18 | ForEach-Object { 'dk8-korycin-{0:D2}' -f $_ })
$spec = (Get-Content "$waveRoot/Data/build_regions.d67-etap5.json" -Raw | ConvertFrom-Json).regions
$seams = @(Import-Csv "$planDir/szwy.csv")
if (((Import-Csv "$planDir/queue.csv").depends_on -join ',') -cne (($anchors + $tiles[0..15]) -join ',') -or
    ($tiles -join ',') -cne ($expected -join ',') -or
    ($spec -join ',') -cne ((@('d67-full') + $tiles) -join ',') -or
    ($seams.z -join ',') -cne ($route[0..16] -join ',') -or
    ($seams.do -join ',') -cne ($route[1..17] -join ',')) { throw 'Niespójna kolejka, szwy lub zestaw scen DK8 N.' }

function Assert-Prepared {
    if (!(Test-Path "$stateDir/prepare.done")) { throw 'Najpierw wykonaj prepare po odbiorze fali 22 i danych etapu 5.' }
}
