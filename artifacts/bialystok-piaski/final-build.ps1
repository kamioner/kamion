$ErrorActionPreference = 'Stop'
$rid = 'bialystok-piaski'
$owner = 'tile-bialystok-piaski-s25'
$ev = $PSScriptRoot
$offline = Join-Path $ev 'offline'
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE = '1'
$env:PYTHONUTF8 = '1'
$env:PYTHONUNBUFFERED = '1'
$results = [ordered]@{}
function Run-Measurement([string]$name, [string[]]$command) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    & $wg -B @command *>&1 | Tee-Object "$ev/$name.log" | Out-Host
    $code = $LASTEXITCODE
    $results[$name] = [ordered]@{ exit = $code; seconds = $sw.Elapsed.TotalSeconds; argv = $command }
    $results | ConvertTo-Json -Depth 6 | Set-Content -Encoding utf8 "$ev/world-commands.json"
    return $code
}
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'Brak slotu heavy' }
try {
    $world = "$offline/tools/worldgen"
    $build = Run-Measurement 'build-world' @("$world/roads/build_world.py", '--region', $rid,
        '--context', '--refresh-restrictions')
    $route = Run-Measurement 'export-route' @("$offline/scripts/export-route.py", '--region', $rid)
    if ($build -eq 0) {
        $null = Run-Measurement 'qa-report' @("$world/qa_report.py", '--region', $rid)
        $null = Run-Measurement 'junction-topview' @("$world/qa/junction_topview.py", '--region', $rid,
            '--out', "$ev/junctions", '--px', '472')
        $null = Run-Measurement 'edge-closures' @("$world/qa/edge_closures_check.py", $rid)
        if ($route -eq 0) {
            $null = Run-Measurement 'route-obstacles' @("$world/qa/route_obstacles.py", '--tiles', $rid,
                '--out', "$ev/route_obstacles.json")
        }
        foreach ($n in 'bialystok-mickiewicza','bialystok-krywlany'){
            $null = Run-Measurement "seam-$n" @("$world/qa/seams.py", '--tiles', "$rid,$n",
                '--json', "$ev/seam-$n.json", '--md', "$ev/seam-$n.md")
        }
    }
    $null = Run-Measurement 'pytest-budzety' @('-m', 'pytest', '-q', '-p', 'no:cacheprovider',
        'tests/gis/test_budget_0221.py', 'tests/gis/test_typology_0238.py',
        'tests/gis/test_world_v31.py', 'tests/gis/test_hero_bridge.py')
    if ($build -eq 0) {
        Copy-Item "$offline/Data/Regions/$rid/generated/*" "$ev/gis-copy/Data/Regions/$rid/generated" -Force
    }
    Push-Location "$ev/gis-copy"
    try {
        $tests = @('-m','pytest','-q','-p','no:cacheprovider') + @(Get-Content "$ev/failed.txt")
        $null = Run-Measurement 'gis-retest' $tests
        $tile = (Resolve-Path "Data/Regions/$rid").Path
        if ($tile -ne "$ev\gis-copy\Data\Regions\$rid") {throw $tile}
        Move-Item -LiteralPath $tile -Destination "$ev/held-piaski"
        try { $null = Run-Measurement 'gis-without' $tests }
        finally { Move-Item -LiteralPath "$ev/held-piaski" -Destination $tile }
    } finally { Pop-Location }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}

