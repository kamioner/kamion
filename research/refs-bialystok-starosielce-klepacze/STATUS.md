Zweryfikowano bbox 2048 × 2048 m i pin PBF. Brak pliku ADR 0381 w indeksie Git.
Następnie: Get-ChildItem Data/raw/osm
OSM i ortofoto: 23 odcinki wybranych osi, sprawdzono zachód i bramy. Miejskie drogi_osie bez przecięć.
Następnie: & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' artifacts/research-bialystok-starosielce-klepacze-s25/atlas.py
Obejrzano 30 okien z 3 arkuszy GUGiK. Brak zdjęć ulicznych w wynikach wewnątrz kafla.
Następnie: & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
Uzupełniono 3 fragmenty zachodnie, opisano minirondo, 2 kandydatury i 8 kamer. Testy 77/77.
Następnie: Import-Csv research/refs-bialystok-starosielce-klepacze/manifest.csv | Measure-Object
Zweryfikowano 30 SHA-256, przekazano WYNIKI.md i dowody.
Następnie: Get-Content artifacts/research-bialystok-starosielce-klepacze-s25/WYNIKI.md

## Runda 2 — kwerenda
30 okien orto, 0 ulicznych. Mapillary i Panoramax bez trafień w bbox. Flickr CC (4,5,9) Klepacze 0. Openverse 38 wyników dla Klepacze, Kolejowa z 2010 poza polem. Następnie sprawdzenie kadrów przy szwie i KartaView. Komenda: Get-Content research/refs-bialystok-starosielce-klepacze/manifest.csv -Tail 1
Obejrzano K01–K03, dopisano kontekst i luki. Następnie kontrola CSV: (Import-Csv research/refs-bialystok-starosielce-klepacze/manifest.csv).Count
CSV i miniatury sprawdzone, 77 testów GIS zielonych. Raport dla lidera: Get-Content -Encoding UTF8 artifacts/research2-bialystok-starosielce-klepacze-s25/WYNIKI.md
