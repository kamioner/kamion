## 1. Zakres
Potwierdzono bbox i PBF. Brak pliku ADR 0372 w tej gałęzi, obowiązuje karta w zleceniu.
Następnie: Get-FileHash Data/raw/osm/*.pbf
## 2. Zdjęcia
Obejrzano 32 kadry, zapisano atrybucję i SHA256.
Następnie: Import-Csv research/refs-bialystok-dojlidy-zabludowska/manifest.csv | Measure-Object
## 3. Sieć i place
172 linie highway, 27 punktów. Porównano trzy nakładki i dwa wjazdy w WMS. Sprawdzono relacje restriction.
Następnie: & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
## 4. Weryfikacja
77 testów GIS zielonych, 32 różne pliki zgodne z SHA. Obejrzano powiększenia węzłów i potwierdzono ciągłość osi w obu kierunkach.
Następnie: Get-Content artifacts/research-bialystok-dojlidy-zabludowska-s25/graph.txt
## 5. Przekazanie
README i WYNIKI gotowe, 10 kamer i dwa warianty dostawy. Lider: kontrola obwiedni przy wschodnim szwie.
Następnie: Get-Content artifacts/research-bialystok-dojlidy-zabludowska-s25/WYNIKI.md
## Runda 2 — stan początkowy
32 zdjęcia SE, brak NW. Bbox zgodny z rejestrem, brak ADR 0372 na gałęzi.
Następnie: Get-ChildItem Data/raw/refs/refs-bialystok-dojlidy-zabludowska
## Runda 2 — zdjęcia
Obejrzano i dopisano F33–67, w tym 33 Mapillary i 2 Commons. Brak potwierdzonego NW.
Następnie: Import-Csv research/refs-bialystok-dojlidy-zabludowska/manifest.csv | Measure-Object
## Runda 2 — odbiór
67 unikalnych URL i SHA, JPEG i bbox zgodne. 77 testów GIS przeszło. Wnioski i luki w README.
Następnie: Get-Content artifacts/research2-bialystok-dojlidy-zabludowska-s25/WYNIKI.md -Encoding utf8
