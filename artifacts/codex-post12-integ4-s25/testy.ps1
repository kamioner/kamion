param([switch]$PelnyGis, [switch]$TylkoAudio)

$ErrorActionPreference = 'Stop'
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$sourceArtifacts = 'C:/Users/matma/Documents/Claude/kamion/artifacts'
$env:PYTHONUTF8 = '1'
$env:PYTHONUNBUFFERED = '1'
$cache = Join-Path ([Environment]::GetFolderPath('UserProfile')) '.nuget/packages'
$restore = @("-p:RestoreSources=$cache", '-p:NuGetAudit=false')

function Invoke-Check([string]$name, [scriptblock]$check) {
    $log = Join-Path $PSScriptRoot "$name.log"
    Write-Output "START $name"
    $global:LASTEXITCODE = 0
    & $check *> $log
    $code = $LASTEXITCODE
    "$name $code" | Add-Content -Encoding utf8 -LiteralPath (Join-Path $PSScriptRoot 'exit-codes.txt')
    Get-Content -LiteralPath $log -Tail 6
    Write-Output "END $name $code"
}

function Invoke-Audio {
    $deps = Join-Path $PSScriptRoot 'audio-deps'
    $previousPath = $env:PYTHONPATH
    try {
        if (Test-Path -LiteralPath $deps) {
            $env:PYTHONPATH = (@($deps, $previousPath) | Where-Object { $_ }) -join ';'
        }
        Invoke-Check 'audio-po' { & $wg -B -m pytest -q -ra --tb=short tools/audio/tests }
    } finally {
        $env:PYTHONPATH = $previousPath
    }
}

if ($TylkoAudio) {
    Invoke-Audio
    return
}

if ($PelnyGis) {
    $selector = 'not test_build_twice_same_hashes and not (test_world_roads and not (test_marking_dimensions_from_regulation or test_lane_widths_from_regulation or test_cross_section_from_tags or test_side_profile_kerb_height))'
    Invoke-Check 'gis' { & $wg -B -m pytest -q -ra --tb=short tests/gis -k "$selector" }
    return
}

Invoke-Check 'audyt-wejsc' { & $wg -B (Join-Path $PSScriptRoot 'audyt-wejsc.py') }
Invoke-Check 'blender-trakcja' {
    blender -b --factory-startup --python-exit-code 1 --python (Join-Path $PSScriptRoot 'blender-trakcja.py') -- "$sourceArtifacts/codex-b268-s25"
}
Invoke-Check 'blender-walidatory' {
    & $wg -B -m pytest -q -ra --tb=short tests/blender/test_cab_export.py tests/blender/test_exterior_uv_overlap.py
}
Invoke-Check 'worldgen-offline' {
    & $wg -B -m pytest -q -ra --tb=short tools/worldgen/tests tools/worldgen/navgraph/tests/test_traffic_data_b186.py tests/scripts/test_doctor_offline.py
}
Invoke-Check 'gpu-ab-pytest' { & $wg -B -m pytest -q tools/perf/tests/test_gpuab.py }
Invoke-Audio
foreach ($folder in Get-ChildItem tools -Directory -Filter '*-runner') {
    $sln = Get-ChildItem -LiteralPath $folder.FullName -Filter '*.sln' -File | Select-Object -First 1
    $test = Get-ChildItem -LiteralPath $folder.FullName -Recurse -Filter '*.csproj' -File |
        Where-Object { $_.Directory.Name -eq 'Tests' } | Select-Object -First 1
    if ($sln) { Invoke-Check $folder.Name { dotnet test $sln.FullName @restore } }
    elseif ($test) { Invoke-Check $folder.Name { dotnet test $test.FullName @restore } }
}
Invoke-Check 'pc-settings-runner' { dotnet run --project tools/pc-settings-runner/PcSettingsRunner.csproj @restore -- verify (Join-Path $PSScriptRoot 'pc-settings-fixture') }
Invoke-Check 'wiper-runner' { dotnet run --project tools/audio/wiper-runner/WiperRunner.csproj @restore -- --check-timing }
Invoke-Check 'recorder-runner' { dotnet test tools/audio/recorder-runner/RecorderTests.csproj @restore }
Invoke-Check 'streaming-runner' { dotnet run --project tools/streaming-runner/StreamingRunner.csproj @restore }
Invoke-Check 'lamp-check' { dotnet test tools/lamp-check/LampCheck.csproj @restore }
Invoke-Check 'rebinding' { dotnet run --project tests/rebinding/RebindingTests.csproj @restore }
Invoke-Check 'rebind-catalogue' { dotnet test tools/controls-runner/RebindTests/RebindTests.csproj @restore }
Invoke-Check 'plot-view-cull' { dotnet run --project tests/plot-view-cull/PlotViewCullProbe.csproj @restore }
