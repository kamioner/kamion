param([string]$Root)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../../artifacts/regen-wave-20-s25/wave-runtime.ps1"
$waveRoot = $Root
$stateDir = "$Root/run"
$evidenceDir = "$Root/evidence"
$tiles = @('existing','new-tile')
$anchors = @()
$pilotTiles = @()
$python = 'stub'
$script:anchorSource = 'original'
$events = [Collections.Generic.List[string]]::new()

function Enter-RegionalWave { 'stub lock' }
function Exit-RegionalWave($Guard) {}
function Assert-WaveDisk($Phase, $Id) {}
function Assert-WaveInputs($Ids, [switch]$SourcesOnly) {}
function Invoke-WavePreflight($Action, $Ids, $Options) {}
function Get-WaveStamp($Kind, $Ids) {
    if ($Kind -ceq 'anchor') { return $script:anchorSource }
    'stamp'
}
function Invoke-WithHeavySlot($Owner, $Log, $Step) { & $Step }
function Invoke-WaveStep($Name, $Executable, $Arguments, $Log) {
    if ($Name -in 'build_region','build_world') {
        $id = $Arguments[[array]::IndexOf($Arguments,'--region') + 1]
        $events.Add("$Name $id")
    }
}
function Invoke-WaveNavMap($Id, $Log) {}
function Invoke-WaveFidelity($Id, $Log) {}
function Import-Tile($Id) { $events.Add("import $Id") }
function Render-WaveTile($Id, $Phase) {
    $events.Add("render $Id $Phase")
    foreach ($light in 'clear','overcast') {
        $dest = "$evidenceDir/vqa/$Phase/$Id/$light"
        [IO.Directory]::CreateDirectory($dest) | Out-Null
        Set-Content "$dest/cameras.txt" 'fixture.png'
        Set-Content "$dest/fixture.png" 'fixture'
    }
}

foreach ($dir in "$stateDir/tiles","$evidenceDir/logs") { [IO.Directory]::CreateDirectory($dir) | Out-Null }
foreach ($id in $tiles) {
    $region = "$Root/Data/Regions/$id"
    [IO.Directory]::CreateDirectory($region) | Out-Null
    Set-Content "$region/terrain.json" '{"missing_samples":0}'
    Set-Content "$region/ortho.json" '{"source_mask":{"missing_pixels":0}}'
}
$scene = "$Root/game/Assets/_Generated/World/existing"
[IO.Directory]::CreateDirectory($scene) | Out-Null
Set-Content "$scene/World_existing_High.unity" 'old scene'
Set-WaveStamp "$stateDir/prepare.done" 'stamp'
Invoke-RegionalChain $tiles $false
if (($events -join ',') -cne 'render existing before,build_region existing,build_region new-tile,build_world existing,build_world new-tile,import existing,import new-tile') {
    throw "Nieprawidlowa kolejnosc: $events"
}
if ((Get-WaveBaselineState 'new-tile') -cne 'absent') { throw 'Brak jawnego statusu nowej sceny' }
foreach ($id in $tiles) {
    Render-WaveTile $id 'after-none'
    Render-WaveTile $id 'after-neighbours'
}
Assert-WaveCameraPairs $tiles
$null = Get-VisualStamp $tiles @()
$events.Clear()
Invoke-RegionalChain $tiles $false
if (($events -join ',') -cne 'build_region existing,build_region new-tile') { throw "Wznowienie zmienilo baze: $events" }

$anchors = @('anchor')
$events.Clear()
Invoke-RegionalPrepare
Invoke-RegionalPrepare
if (($events -join ',') -cne 'import anchor,render anchor before') { throw "Brak ponownego uzycia aktualnej bazy: $events" }
$script:anchorSource = 'replacement'
Invoke-RegionalPrepare
if (($events -join ',') -cne 'import anchor,render anchor before,import anchor,render anchor before') {
    throw "Ominieto nowa baze: $events"
}
$script:anchorSource = 'rebuilt-by-chain'
Set-WaveStamp "$stateDir/tiles/anchor.rebuilt-anchor" $script:anchorSource
Assert-WavePrepared
