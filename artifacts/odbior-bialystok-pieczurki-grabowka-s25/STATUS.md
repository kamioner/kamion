ADR 0373. Brak produktów binarnych w junction derived. Brak wpisu route_links.yaml.
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
6/6 testów kafla, 3 zgodne portale. Budżety 76/77, globalna mediana 1,38 m.
Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-bialystok-pieczurki-grabowka-s25
Odtworzono prywatne wejścia w tmp, obie sumy SHA-256 zgodne. Kolejka heavy.
Następnie: pwsh scripts/unity-slot.ps1 -Status -Pool heavy
Pierwszy build zapisał 128 GLB, zabrakło PRG w kopii. Dodano Data/Admin do kopii.
Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-bialystok-pieczurki-grabowka-s25
Scalono main do gałęzi odbioru
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q artifacts/odbior-bialystok-pieczurki-grabowka-s25/test_tile.py
83 testy zielone po scaleniu
Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-bialystok-pieczurki-grabowka-s25
Odświeżono prywatny staging i sprawdzono FBX kabiny
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/odbior-bialystok-pieczurki-grabowka-s25/tmp/tools/worldgen/roads/build_world.py --region bialystok-pieczurki-grabowka
build_world w stagingu kod 0
Następnie: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/odbior-bialystok-pieczurki-grabowka-s25/tmp/scripts/export-route.py --region bialystok-pieczurki-grabowka
Eksport trasy kod 0
Następnie: pwsh artifacts/odbior-bialystok-pieczurki-grabowka-s25/tmp/scripts/import-region.ps1 -Region bialystok-pieczurki-grabowka -BuildTarget Win64 -MaterialTier High
Import Win64 kod 1
Następnie: Get-Content artifacts/odbior-bialystok-pieczurki-grabowka-s25/import2.log -Tail 12
Import Win64 Q kod 0
Następnie: Get-Content artifacts/odbior-bialystok-pieczurki-grabowka-s25/import3.log -Tail 10
High clear kod 0
Następnie: Get-ChildItem C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-pieczurki-grabowka-s25\artifacts\odbior-bialystok-pieczurki-grabowka-s25/clear/*.png
High overcast kod 0
Następnie: Get-ChildItem C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-pieczurki-grabowka-s25\artifacts\odbior-bialystok-pieczurki-grabowka-s25/overcast/*.png
Porównano kamery z trzema referencjami SHA zgodne, zwolniono sloty
Następnie: Get-Content artifacts/odbior-bialystok-pieczurki-grabowka-s25/WYNIKI.md
DO POPRAWY. Raport i pary zapisane. Kolejny krok integratora przed jazdą w Win64
Następnie: Get-Content Data/Streaming/route_links.yaml
