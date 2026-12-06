$ErrorActionPreference = 'Stop'
$central = 'C:/Users/matma/Documents/Claude/kamion/artifacts'
$evidence = "$central/build12-s25/integration-seamfix"
$localEvidence = 'artifacts/codex-build12-integ4-s25'
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$ids = @((Import-Csv "$central/codex-redo-runner-s25/runs/build12-redo2/progress.csv").tile)
if ($ids.Count -ne 81 -or ($ids | Sort-Object -Unique).Count -ne 81) { throw 'Scope != 81' }
New-Item -ItemType Directory -Force $evidence | Out-Null
$runtime = 'game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming'
$codes = [ordered]@{}
if (Test-Path "$evidence/gate-exits.json") {
    $codes = Get-Content "$evidence/gate-exits.json" -Raw | ConvertFrom-Json -AsHashtable
}
function Gate($Name, [string[]]$Params) {
    & $wg -X utf8 -B @Params *> "$evidence/$Name.log"
    $codes[$Name] = $LASTEXITCODE
    "$Name exit=$LASTEXITCODE"
    ConvertTo-Json -InputObject $codes | Set-Content -Encoding utf8 "$evidence/gate-exits.json"
}
if ($args[0] -eq 'runtime') {
    foreach ($tile in 'monki','dk8-s8-jeroniki','bialystok-mickiewicza') {
        Gate "route-$tile" @('scripts/export-route.py','--region',$tile)
    }
    Gate route-links @('-m','tools.worldgen.streaming.route_links','--out',"$evidence/route_links.json")
    Gate wave-corridors @('-m','tools.worldgen.wave_corridors','--links',"$evidence/route_links.json",'--stages','1','2')
    Gate tile-graph @('-m','tools.worldgen.streaming.tile_graph','--out',"$evidence/tile_graph.json")
    if ($codes['route-links'] -eq 0) { Copy-Item "$evidence/route_links.json" "$runtime/route_links.json" }
    if ($codes['tile-graph'] -eq 0) { Copy-Item "$evidence/tile_graph.json" "$runtime/tile_graph.json" }
    Gate catalog-before @('scripts/export-region-catalog.py','--check')
    if ($codes['catalog-before'] -ne 0) { Gate catalog-export @('scripts/export-region-catalog.py') }
    Gate catalog-check @('scripts/export-region-catalog.py','--check')
    Gate scope-1 @('scripts/build12-scope.py','--stage','1','--mode','scope')
    Gate scope-2 @('scripts/build12-scope.py','--stage','2','--mode','scope')
} elseif ($args[0] -eq 'seams') {
    Gate seams @('-m','tools.worldgen.qa.seams','--tiles',($ids -join ','),'--json',"$evidence/seams.json",'--md',"$evidence/seams.md")
    if (Test-Path "$evidence/seams.json") {
        $summary = (Get-Content "$evidence/seams.json" -Raw | ConvertFrom-Json -AsHashtable).main.summary
        $summary | ConvertTo-Json | Set-Content "$evidence/seams-summary.json"
    }
    Gate seam-z-registry @("$localEvidence/seam-audit.py")
} elseif ($args[0] -eq 'fallback') {
    Gate seam-z-fallback @("$localEvidence/seam-fallback.py")
} elseif ($args[0] -eq 'navigation') {
    $pbf = 'Data/raw/osm/podlaskie-261108.osm.pbf'
    $krtgRegions = @(foreach ($id in $ids) { '--region'; $id })
    Gate krtg (@('tools/worldgen/navgraph/build_route_graph.py') + $krtgRegions + @('--strict-restrictions','--pbf',$pbf,'--out-dir',"$evidence/krtg"))
    Gate navigation @("$localEvidence/nav-gates.py")
    Gate krtg-diagnostics @("$localEvidence/krtg-diagnostics.py")
    Gate nav-tests @('-m','pytest','-q','-p','no:cacheprovider','tools/worldgen/navgraph/tests','tests/gis/test_nav_map_simplification.py')
    foreach ($n in 1,2) {
        $plan = "Data/Plans/d67-etap$n"
        $tiles = @((Import-Csv "$plan/queue.csv").tile)
        $tiles = @($tiles + @((Import-Csv "$plan/szwy.csv").z) + @((Import-Csv "$plan/szwy.csv").do) | Sort-Object -Unique)
        Gate "restrictions-$n" (@('-m','tools.worldgen.wave_preflight','restrictions',$plan,'--tiles') + $tiles + @('--compare'))
    }
} elseif ($args[0] -eq 'gis') {
    Gate gis-environment @('scripts/cli-jobs/doctor-gis.py')
    Gate gis-world @("$localEvidence/gis-audit.py")
    Gate gis-budget @('-m','pytest','-q','-p','no:cacheprovider','tests/gis/test_budget_0221.py','tests/gis/test_typology_0238.py','tests/gis/test_world_v31.py','tests/gis/test_hero_bridge.py')
} else {
    throw 'Expected runtime, seams, fallback, navigation or gis'
}





