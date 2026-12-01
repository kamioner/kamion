$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../regen-wave-20-s25/wave-runtime.ps1"

# Use the production prepare/chain entry points with an isolated anchor and no Unity.
$waveRoot = Join-Path $PSScriptRoot "test-anchor-$([guid]::NewGuid())"
$anchors = @('test-anchor')
$region = "$waveRoot/Data/Regions/test-anchor"
New-Item -ItemType Directory -Path $region -Force | Out-Null
$file = "$region/terrain.json"
function Enter-RegionalWave { 'test-lock' }
function Exit-RegionalWave($Guard) {
    if ($Guard -cne 'test-lock') { throw 'Nieprawidłowa blokada.' }
    $script:released = $true
}
function Assert-WaveDisk { throw 'Przeszło kontrolę NMT' }

$cases = @(
    @{ json = '{"missing_samples":0}'; expected = 'Przeszło kontrolę NMT' }
    @{ json = '{"missing_samples":0,"nmt_gap_fill":{"areas":[{"in_road":false}]}}'; expected = 'Przeszło kontrolę NMT' }
    @{ json = '{"missing_samples":979}'; expected = 'NoData: test-anchor (missing_samples=979).*' }
    @{ json = '{"missing_samples":0,"nmt_gap_fill":{"areas":[{"in_road":false},{"in_road":true}]}}'; expected = 'Naprawa IDW w jezdni: test-anchor.*' }
    @{ json = '{}'; expected = 'NoData: test-anchor (missing_samples=).*' }
)

try {
    foreach ($case in $cases) {
        Set-Content -LiteralPath $file -Value $case.json
        foreach ($entry in @(
            { Invoke-RegionalPrepare -CheckAnchorTerrain },
            { Invoke-RegionalChain @('dk65-grajewo-01') $false -CheckAnchorTerrain },
            { Invoke-RegionalChain @('dk65-grajewo-01') $true -CheckAnchorTerrain }
        )) {
            $released = $false
            $actual = try { & $entry } catch { $_.Exception.Message }
            if ($actual -cnotlike $case.expected -or !$released) {
                throw "Wejście $entry, dane $($case.json), wynik '$actual', zwolniono blokadę: $released."
            }
        }
    }
    'PASS: 5 przypadków NMT × prepare, chain pilot i chain pełny; blokada zwolniona.'
} finally {
    Remove-Item -LiteralPath $file
    foreach ($folder in $region, "$waveRoot/Data/Regions", "$waveRoot/Data", $waveRoot) {
        [IO.Directory]::Delete($folder)
    }
}
