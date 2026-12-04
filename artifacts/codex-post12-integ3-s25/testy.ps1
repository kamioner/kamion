param([switch]$SzerokiGis, [switch]$Powtorka)
$ErrorActionPreference = 'Stop'
$root = Join-Path $PWD 'artifacts/codex-post12-integ3-s25'
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:PYTHONUTF8 = '1'
$cache = Join-Path ([Environment]::GetFolderPath('UserProfile')) '.nuget/packages'
$restore = @("-p:RestoreSources=$cache", '-p:NuGetAudit=false')
function Invoke-Check([string]$name, [scriptblock]$check) {
    $log = Join-Path $root "$name.log"
    Write-Output "START $name"
    $global:LASTEXITCODE = 0
    & $check *> $log
    $code = $LASTEXITCODE
    "$name $code" | Add-Content -Encoding utf8 -LiteralPath (Join-Path $root 'exit-codes.txt')
    Get-Content -LiteralPath $log -Tail 10
    Write-Output "END $name $code"
}
$selector = 'not test_build_twice_same_hashes and not (test_world_roads and not (test_marking_dimensions_from_regulation or test_lane_widths_from_regulation or test_cross_section_from_tags or test_side_profile_kerb_height))'
if ($SzerokiGis) {
    Invoke-Check 'gis' { cmd /c $wg -m pytest -q -ra --tb=short tests/gis -k "$selector" }
    exit
}
function Invoke-Audio([string]$name = 'audio') {
    $oldPath = $env:PYTHONPATH
    try {
        if (Test-Path (Join-Path $root 'audio-deps')) { $env:PYTHONPATH = Join-Path $root 'audio-deps' }
        Invoke-Check $name { cmd /c $wg -m pytest -q -ra --tb=short tools/audio/tests }
    } finally {
        $env:PYTHONPATH = $oldPath
    }
}
if ($Powtorka) {
    Invoke-Audio 'audio-koncowe'
    Invoke-Check 'controls-runner-po' { dotnet test tools/controls-runner/Tests/ControlsTests.csproj @restore }
    Invoke-Check 'nav-runner-po' { dotnet test tools/nav-runner/NavRunner.sln @restore }
    Invoke-Check 'test-agent-worktree' { pwsh -NoProfile -File tests/scripts/test-agent-worktree.ps1 -Local }
    Invoke-Check 'b177-mirrors' { pwsh -NoProfile -File (Join-Path $root 'b177-proba/odbior.ps1') -Base b96fcfbfe }
    exit
}
Invoke-Check 'dist' { cmd /c $wg -m pytest -q -ra --tb=short tests/dist }
Invoke-Check 'gis-budzet' { cmd /c $wg -m pytest -q -ra --tb=short tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py }
Invoke-Check 'gis-zmiany' { cmd /c $wg -m pytest -q -ra --tb=short tests/gis/test_bus_stop_audit.py tests/gis/test_direction_signs_0236.py tests/gis/test_wave_preflight.py tests/gis/test_effective_graph_readers.py tests/gis/test_bridge_seams_b134.py tests/gis/test_dw678_speed_profile.py tests/gis/test_dojgreen_0186.py tests/gis/test_knyszyn_sidewalks_d38.py tests/gis/test_village_street_0349.py }
Invoke-Audio
Invoke-Check 'gpu-ab-pytest' { cmd /c $wg -m pytest -q tools/perf/tests/test_gpuab.py }
Invoke-Check 'gpu-ab-dryrun' { pwsh -NoProfile -File scripts/gpu-ab-a16.ps1 -DryRun -Apk integration-gles3-blit0.apk -BlitAutoApk integration-gles3-blit2.apk -Repeats 4 -Lighting overcast }
Invoke-Check 'b092-plan' { pwsh -NoProfile -File scripts/b092-visual-qa.ps1 -Mode All -Plan -OutputDir (Join-Path $root 'b092-qa-plan') }
Invoke-Check 'test-gate3-budget' { pwsh -NoProfile -File tests/scripts/test-gate3-budget.ps1 }
Invoke-Check 'test-phone-tools' { pwsh -NoProfile -File tests/scripts/test-phone-tools.ps1 -OutDir (Join-Path $root 'phone-fixture') }
foreach ($folder in Get-ChildItem tools -Directory -Filter '*-runner') {
    $sln = Get-ChildItem -LiteralPath $folder.FullName -Filter '*.sln' -File | Select-Object -First 1
    $test = Get-ChildItem -LiteralPath $folder.FullName -Recurse -Filter '*.csproj' -File | Where-Object { $_.Directory.Name -eq 'Tests' } | Select-Object -First 1
    if ($sln) { Invoke-Check $folder.Name { dotnet test $sln.FullName @restore } }
    elseif ($test) { Invoke-Check $folder.Name { dotnet test $test.FullName @restore } }
}
Invoke-Check 'pc-settings-runner' { dotnet run --project tools/pc-settings-runner/PcSettingsRunner.csproj @restore -- verify (Join-Path $root 'pc-settings-fixture') }
Invoke-Check 'wiper-runner' { dotnet run --project tools/audio/wiper-runner/WiperRunner.csproj @restore -- --check-timing }
Invoke-Check 'recorder-runner' { dotnet test tools/audio/recorder-runner/RecorderTests.csproj @restore }
Invoke-Check 'streaming-runner' { dotnet run --project tools/streaming-runner/StreamingRunner.csproj @restore }
Invoke-Check 'wiper-runner-csv' { dotnet run --project tools/audio/wiper-runner/WiperRunner.csproj @restore -- (Join-Path $root 'wiper-events.csv') }
Invoke-Check 'lamp-check' { dotnet test tools/lamp-check/LampCheck.csproj @restore }
Invoke-Check 'rebinding' { dotnet run --project tests/rebinding/RebindingTests.csproj @restore }
Invoke-Check 'plot-view-cull' { dotnet run --project tests/plot-view-cull/PlotViewCullProbe.csproj @restore }
Invoke-Check 'blender-b141' { blender -b --factory-startup --python-exit-code 1 --python tools/blender/truck/exterior/check_wiper_sweep.py -- (Join-Path $root 'b141-blender') }

Invoke-Check 'gis-partia3' {
    cmd /c $wg -m pytest -q -ra --tb=short tests/gis/test_bdot_zip_cache.py tests/gis/test_directional_speed_b241.py tests/gis/test_limit_signs_0307.py tests/gis/test_ortho_cache.py tests/gis/test_osm_extract_cache.py tests/gis/test_p8_krtg_0243.py tests/gis/test_priority_b239.py tests/gis/test_qa_tools_0219.py tests/gis/test_wave_offline.py tests/gis/test_wave_preflight.py
}
Invoke-Check 'worldgen-offline' { cmd /c $wg -m pytest -q -ra --tb=short tools/worldgen/tests tools/worldgen/navgraph/tests/test_traffic_data_b186.py }
Invoke-Check 'pcperf' { cmd /c $wg -m pytest -q -ra --tb=short tools/pcperf/tests }
Invoke-Check 'blender-kabina' { cmd /c $wg -m pytest -q -ra --tb=short tests/blender/test_cab_export.py }
Invoke-Check 'rebind-catalogue' { dotnet test tools/controls-runner/RebindTests/RebindTests.csproj @restore }
Invoke-Check 'doctor-offline' { cmd /c $wg -m pytest -q -ra --tb=short tests/scripts/test_doctor_offline.py }
