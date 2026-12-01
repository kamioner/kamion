$ErrorActionPreference = 'Stop'
. ./artifacts/regen-wave-20-s25/wave-runtime.ps1

$tiles = @('new-tile')
$anchors = @()
$waveRoot = Join-Path $PSScriptRoot ('repro-' + [guid]::NewGuid())
$stateDir = "$waveRoot/run"
$evidenceDir = "$waveRoot/evidence"
$python = 'stub'
$script:events = [Collections.Generic.List[string]]::new()

function Enter-RegionalWave { 'stub lock' }
function Exit-RegionalWave($Guard) {}
function Assert-WaveDisk($Phase, $Id) {}
function Assert-WavePrepared {}
function Assert-WaveInputs($Ids, [switch]$SourcesOnly) {}
function Invoke-WavePreflight($Action, $Ids, $Options) {}
function Test-WaveStamp($File, $Kind, $Ids) { $false }
function Get-WaveStamp($Kind, $Ids) { 'stamp' }
function Set-WaveStamp($File, $Value) {}
function Test-WaveBaseline($Id) { $false }
function Invoke-WithHeavySlot($Owner, $Log, $Step) { & $Step }
function Invoke-WaveStep($Name, $Executable, $Arguments, $Log) {}
function Invoke-WaveBuild($Id, $Owner, $Log) { $script:events.Add("build $Id") }
function Invoke-WaveNavMap($Id, $Log) {}
function Invoke-WaveFidelity($Id, $Log) {}
function Import-Tile($Id) { $script:events.Add("import $Id") }
function Render-WaveTile($Id, $Phase) { $script:events.Add("render $Id $Phase") }

$region = "$waveRoot/Data/Regions/new-tile"
[IO.Directory]::CreateDirectory($region) | Out-Null
[IO.Directory]::CreateDirectory("$evidenceDir/logs") | Out-Null
$terrain = "$region/terrain.json"
$ortho = "$region/ortho.json"
try {
    Set-Content -LiteralPath $terrain '{"missing_samples":0}'
    Set-Content -LiteralPath $ortho '{"source_mask":{"missing_pixels":0}}'
    Invoke-RegionalChain $tiles $false
    $events
    if (($events -join ',') -cne 'build new-tile,import new-tile,render new-tile before') {
        throw 'Unexpected order'
    }
} finally {
    foreach ($file in @($terrain, $ortho, "$evidenceDir/logs/terrain-new-tile.json", "$evidenceDir/logs/ortho-new-tile.json")) {
        if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file }
    }
    foreach ($dir in @($region, "$waveRoot/Data/Regions", "$waveRoot/Data", "$evidenceDir/logs", $evidenceDir, $waveRoot)) {
        Remove-Item -LiteralPath $dir
    }
}
