$package = $PSScriptRoot
$previous = "$package/../regen-wave-18-s25"
. "$previous/common.ps1"
. "$previous/reimport-files.ps1"
. "$previous/reimport-worktrees.ps1"
$waveName = 'regen-wave-19-s25'
$waveDir = $package
$stateDir = "$package/run"
$evidenceDir = "$mainRoot/artifacts/$waveName"
$planDir = "$waveRoot/Data/Plans/d67-etap1"
$newTiles = @((Import-Csv "$planDir/queue.csv").tile)
$rebuild = @('bialystok-porosly','bialystok-knyszynska','bialystok-industrial-c')
$tiles = $rebuild + $newTiles
$spec = (Get-Content "$waveRoot/Data/build_regions.d67-etap1.json" -Raw | ConvertFrom-Json).regions
if ($newTiles.Count -ne 14 -or ($spec -join ',') -cne ((@('d67-full') + $newTiles) -join ',') -or
    @($tiles | Sort-Object -Unique).Count -ne 17) { throw 'Niespójna kolejka i zestaw regionów.' }

function Initialize-RegionalInputs {
    & $python "$waveRoot/tools/worldgen/wave_inputs.py" $planDir --write
    if ($LASTEXITCODE) { throw "Nie udało się przygotować indeksów: $planDir" }
}
function Assert-Inputs {
    & $python "$waveRoot/tools/worldgen/wave_inputs.py" $planDir
    if ($LASTEXITCODE) { throw "Brak zaakceptowanych indeksów lub niezgodne SHA: $planDir" }
    foreach ($table in 'arkusze','paczki-powiatowe') {
        $rows = @(Import-Csv "$planDir/$table.csv")
        foreach ($id in $newTiles) {
            $entries = @($rows | Where-Object region -CEQ $id)
            if (!$entries.Count -or ($entries | Where-Object status -CNE 'LOKALNIE')) {
                throw "Oczekiwanie na dane GUGiK: $table.csv / $id."
            }
            if ($table -eq 'arkusze' -and ('NMT' -notin $entries.produkt -or 'ORTO' -notin $entries.produkt)) {
                throw "Niepełna lista produktów: $id."
            }
        }
    }
}
function Import-Tile($id) {
    $log = "$evidenceDir/logs/import-$id.log"
    Invoke-WaveUnity $waveName $log {
        Assert-UnityClosed "$waveRoot/game"
        $size = (Get-ReimportTileBytes $waveRoot @($id))[$id]
        Assert-ReimportSpace (Get-ReimportFreeBytes $waveRoot) $size "import $id"
        Invoke-WaveImport $id $log
        Assert-TileScenes $id "$waveRoot/game/Assets/_Generated/World/$id"
    }
}
function Render-Tile($id,$phase) {
    $scene = if ($id -eq 'bialystok-industrial-c') { 'WorldC_High' } else { "World_${id}_High" }
    $log = "$evidenceDir/logs/vqa-$id.log"
    Invoke-WaveUnity $waveName $log {
        foreach ($light in 'clear','overcast') {
            $dest = "$evidenceDir/vqa/$phase/$id/$light"
            $start = [datetime]::UtcNow
            Invoke-WaveStep "VQA $phase $id $light" pwsh @('-File','scripts/visual-qa.ps1','-Scene',$scene,'-Pc','-BuildTarget','Win64','-Tier','High','-Lighting',$light,'-OutputDir',$dest) $log
            if (!(Get-ChildItem $dest -Filter '*.png' | Where-Object LastWriteTimeUtc -ge $start)) { throw "Brak świeżego PNG: $dest" }
        }
    }
}

function Assert-TurnRestrictions([string]$Tile) {
    $file = "$waveRoot/Data/Regions/$Tile/turn_restrictions.json"
    $doc = Get-Content -LiteralPath $file -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop
    if ($doc.schema -cne 'truck-sim-pl/turn-restrictions/1' -or $doc.restrictions -isnot [array]) {
        throw "Nieprawidłowy schemat zakazów skrętu: $file"
    }
}
