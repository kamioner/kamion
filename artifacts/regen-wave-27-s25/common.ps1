$wave27Dir = $PSScriptRoot
. "$wave27Dir/../regen-wave-19-s25/common.ps1"
$package = $wave27Dir
$waveName = 'regen-wave-27-s25'
$stateDir = "$package/run"
$evidenceDir = "$mainRoot/artifacts/$waveName"
$planDir = "$waveRoot/Data/Plans/d67-etap9"
$queue = @(Import-Csv "$planDir/queue.csv")
$tiles = @($queue.tile)
$newTiles = $tiles
$anchors = @('dk8-wasilkow-03')
$route = $anchors + $tiles
$visits = @(Import-Csv "$planDir/przejazd.csv")
$back = @($route)
[array]::Reverse($back)
$expected = @(1..21 | ForEach-Object { 'dk19-sokolka-{0:D2}' -f $_ })
$spec = (Get-Content "$waveRoot/Data/build_regions.d67-etap9.json" -Raw | ConvertFrom-Json).regions
$seams = @(Import-Csv "$planDir/szwy.csv")
if (($tiles -join ',') -cne ($expected -join ',') -or
    ($spec -join ',') -cne ((@('d67-full') + $tiles) -join ',') -or
    ($seams.z -join ',') -cne ($route[0..20] -join ',') -or
    ($seams.do -join ',') -cne ($route[1..21] -join ',') -or
    (($visits | Where-Object kierunek -CEQ 'tam').region -join ',') -cne ($route -join ',') -or
    (($visits | Where-Object kierunek -CEQ 'powrot').region -join ',') -cne ($back -join ',')) {
    throw 'Niespójna kolejka, szwy, przejazd lub zestaw regionów etapu 9.'
}
$stage = 9
$dependencyStages = @()
$pilotTiles = @(($queue | Where-Object fala -CEQ 'pilot').tile)
. "$package/../regen-wave-20-s25/wave-runtime.ps1"

function Assert-Dk19SourceMasks {
    $coverage = @(Import-Csv "$planDir/pokrycie.csv")
    if (($coverage.region -join ',') -cne ($tiles -join ',') -or
        ($coverage | Where-Object { $_.NMT_NoData_rdzen -cne '0' -or $_.ORTO_NoData_rdzen -cne '0' })) {
        throw 'Preflight fali 27 wymaga pełnych masek NMT i ORTO w rdzeniu.'
    }
}

function Get-Dk19PilotStamp {
    $lines = foreach ($id in ($anchors + $pilotTiles)) {
        Assert-RegionalTile $id
        Get-Content -LiteralPath "$stateDir/tiles/$id.done"
        foreach ($light in 'clear','overcast') {
            foreach ($name in (Get-WaveCameraSet $id 'pilot-neighbours' $light)) {
                (Get-FileHash -LiteralPath "$evidenceDir/vqa/pilot-neighbours/$id/$light/$name").Hash
            }
        }
    }
    $lines -join ','
}
