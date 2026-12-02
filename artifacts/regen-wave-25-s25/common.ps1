$wave25Dir = $PSScriptRoot
. "$wave25Dir/../regen-wave-19-s25/common.ps1"
$package = $wave25Dir
$waveName = 'regen-wave-25-s25'
$stateDir = "$package/run"
$evidenceDir = "$mainRoot/artifacts/$waveName"
$planDir = "$waveRoot/Data/Plans/d67-etap7"
$tiles = @((Import-Csv "$planDir/queue.csv").tile)
$newTiles = $tiles
$updatedAnchors = @((Import-Csv "$planDir/odswiezane.csv").tile)
$visits = @(Import-Csv "$planDir/przejazd.csv")
$seams = @(Import-Csv "$planDir/szwy.csv")
$route = @($visits | Where-Object kierunek -CEQ 'tam' | ForEach-Object { $_.region })
$anchors = @($route | Where-Object { $_ -notin $tiles } | Select-Object -Unique)
$spec = (Get-Content "$waveRoot/Data/build_regions.d67-etap7.json" -Raw | ConvertFrom-Json).regions
if (($tiles -join ',') -cne 's19-krynice-01,s19-krynice-02' -or
    ($updatedAnchors -join ',') -cne 'dk65-05,dk65-06' -or $anchors.Count -ne 7 -or
    ($spec -join ',') -cne ((@('d67-full') + $tiles) -join ',')) { throw 'Niespójny zakres fali 25.' }

foreach ($direction in 'tam','powrot') {
    $leg = @($visits | Where-Object kierunek -CEQ $direction)
    $joins = @($seams | Where-Object kierunek -CEQ $direction)
    $count = if ($direction -ceq 'tam') { 10 } else { 8 }
    if ($leg.Count -ne $count -or $joins.Count -ne ($count - 1) -or
        ($joins.z -join ',') -cne ($leg.region[0..($count - 2)] -join ',') -or
        ($joins.do -join ',') -cne ($leg.region[1..($count - 1)] -join ',')) {
        throw "Niespójny przejazd lub szwy: $direction"
    }
}

$stage = 7
$dependencyStages = @()
$pilotTiles = @()
. "$package/../regen-wave-20-s25/wave-runtime.ps1"
