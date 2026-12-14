Przeczytano ADR 0384 i zasady. Brak lokalnych GLB. Następnie cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_bialystok_full.py tests/gis/test_d67_etap4.py tests/gis/test_route_links_s23.py
GIS 103 PASS, 5 FAIL. Sprawdzono 15 źródeł. Następnie pwsh artifacts/odbior-dw676-suprasl-02-s25/stage.ps1
Odtworzono 424 węzły, 455 krawędzi i 1268 budynków. Następnie pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-dw676-suprasl-02-s25
Szwy tras W 0,537 m, E 0,375 m. Brak wpisów route_links. Obejrzano refs 42/43 i 23/22. Po przydziale slotu w stagingu cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region dw676-suprasl-02 --context --refresh-restrictions
build_world 2027,1 s. 130 GLB z far field. Eksport 1378 punktów. Następnie pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-dw676-suprasl-02-s25
Po eksporcie W 0,537 m, E 0,189 m. Prywatna kopia Unity i CC0. W kolejce pwsh artifacts/odbior-dw676-suprasl-02-s25/unity.ps1
Scalono main. Dalej cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py tests/gis/test_bialystok_full.py tests/gis/test_d67_etap4.py tests/gis/test_route_links_s23.py
127 PASS, 5 FAIL. Import OK. Dalej pwsh artifacts/odbior-dw676-suprasl-02-s25/unity.ps1 -RenderOnly
TERYT 02 zgodne z rejestrem, etap 4 10 PASS / 1 FAIL (03). Dalej Get-Content artifacts/odbior-dw676-suprasl-02-s25/render.log -Tail 5
High 14 PNG, obejrzano, slot zwolniony. Dalej Get-Content artifacts/odbior-dw676-suprasl-02-s25/road_consistency_qa.json
DO POPRAWY. Dalej Get-Content artifacts/odbior-dw676-suprasl-02-s25/WYNIKI.md
