GIS 113 PASS, 4 FAIL, budżety zielone
Następnie: pwsh artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region bialystok-dojlidy-gorne -Root .

Staging 15 plików 596839333 B
Następnie: & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/build_region.py --region bialystok-dojlidy-gorne --offline-index

Odtworzono region zgodnie z ADR 0370
Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-bialystok-dojlidy-gorne-s25

Szwy offline 30 dróg, 0 FAIL, 3 przejścia, brak route_links
Następnie: & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/roads/build_world.py --region bialystok-dojlidy-gorne --check-route

Oceniono 32 pary ortofoto i osi OSM, zmierzono odległości kamer
Następnie: pwsh scripts/unity-slot.ps1 -Status -Pool heavy

Trasa OK, po ENOSPC prywatny staging na D po kontroli SHA256
Następnie: & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/roads/build_world.py --region bialystok-dojlidy-gorne --context --refresh-restrictions

Build 2206,5 s i eksport 739 punktów, 15 uwag poza trasą
Następnie: pwsh scripts/import-region.ps1 -Region bialystok-dojlidy-gorne -BuildTarget Win64 -MaterialTier High

ENOSPC przy teksturach, przeniesiono 55 katalogów cache na D
Następnie: pwsh scripts/import-region.ps1 -Region bialystok-dojlidy-gorne -BuildTarget Win64 -MaterialTier High

Win64 OK 64 chunki, 19 korytarz, High 322,4 MB
Następnie: pwsh D:/odbior-bialystok-dojlidy-gorne-s25/stage/scripts/visual-qa.ps1 -Scene World_bialystok-dojlidy-gorne_High -BuildTarget Win64 -Tier High -Lighting clear

VQA przed 2 x 56, kamery za ogrodzeniem i przy budynku
Następnie: Get-Content Data/Regions/bialystok-dojlidy-gorne/control_cameras_place.authored.json

Dwie kamery na osiach OSM 208415200 i 349660706
Następnie: & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/roads/build_world.py --region bialystok-dojlidy-gorne --context --refresh-restrictions

Po zmianie kamer build 2275,8 s i eksport 739 punktów
Następnie: pwsh D:/odbior-bialystok-dojlidy-gorne-s25/stage/scripts/import-region.ps1 -Region bialystok-dojlidy-gorne -BuildTarget Win64 -MaterialTier High

Ponowny import Win64 po korekcie kamer
Następnie: pwsh D:/odbior-bialystok-dojlidy-gorne-s25/stage/scripts/visual-qa.ps1 -Scene World_bialystok-dojlidy-gorne_High -BuildTarget Win64 -Tier High -Lighting clear

DO POPRAWY, 224 PNG, 4 sesje VQA OK, brak linków, slot zwolniony
Następnie: git grep bialystok-dojlidy-gorne -- game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/route_links.json

