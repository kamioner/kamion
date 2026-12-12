# codex-bialystok-plan2-s25
8fd142d30 • 213 plików region.yaml, w planie 1 pięć ID bez YAML. Sprawdzić sumę pól i ulice PRG.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-bialystok-plan2-s25/plan.py
36 pól w PRG, luka 12,182566 km². Pięć rezerwacji domyka miasto. Odfiltrować parafie OSM.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-bialystok-plan2-s25/plan.py
16 osiedli z lukami, 5 kart kontynuacji. Zgodność sąsiadów z CSV potwierdzona asercją.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-bialystok-plan2-s25/plan.py
Mapa na sieci OSM obejrzana w 960 × 800. 245 nazw dróg w luce.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
Raport i log GIS gotowe. 76 passed, 1 failed (mediana BASE_M w bazie).
Następnie: git diff --stat 8fd142d30..codex-bialystok-plan2-s25
