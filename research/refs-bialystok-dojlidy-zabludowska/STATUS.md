## 1. Zakres
Potwierdzono bbox i PBF. Brak pliku ADR 0372 w tej gałęzi, obowiązuje karta w zleceniu.
Następnie: Get-FileHash Data/raw/osm/*.pbf
## 2. Zdjęcia
Obejrzano 32 kadry, zapisano atrybucję i SHA256.
Następnie: Import-Csv research/refs-bialystok-dojlidy-zabludowska/manifest.csv | Measure-Object
## 3. Sieć i place
172 linie highway, 27 punktów. Porównano trzy nakładki i dwa wjazdy w WMS. Sprawdzono relacje restriction.
Następnie: & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
