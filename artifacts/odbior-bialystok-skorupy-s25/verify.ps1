$a="artifacts/odbior-bialystok-skorupy-s25"
$o='odbior-bialystok-skorupy-s25'; pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $o; if($LASTEXITCODE){throw 'slot'};
try {
foreach($l in 'clear','overcast'){
pwsh scripts/visual-qa.ps1 -Scene World_bialystok-skorupy_High -Tier High -BuildTarget Win64 -Lighting $l -Width 1920 -Height 1080 -Cameras 'roundabout-03-above,roundabout-04-above,skorupy-north,route-s0164,route-s0491,route-s0818,route-s1146,route-s1473,route-s1801,route-s2128,route-s2455,edge-north,edge-west' -OutputDir "$a/$l" *> "$a/$l.log"
Get-Content "$a/$l.log" -Tail 4
}
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -X utf8 tools/worldgen/qa/route_obstacles.py --tiles bialystok-skorupy --out "$a/obstacles.json"
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -X utf8 -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_seam_z.py tests/gis/test_seams_0224.py tests/gis/test_seam_service_road_s25.py tests/gis/test_route_links_s23.py *> "$a/final-tests.txt"
Get-Content "$a/final-tests.txt" -Tail 5
} finally {pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $o}
