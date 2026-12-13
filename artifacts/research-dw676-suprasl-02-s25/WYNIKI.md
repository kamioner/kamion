# Wyniki research-dw676-suprasl-02-s25

[Pakiet i kamery](../../research/refs-dw676-suprasl-02/README.md) · [manifest](../../research/refs-dw676-suprasl-02/manifest.csv)

- Nowy pakiet od 0 do 35 różnych plików JPEG CC0 (Rakoon, Wikimedia Commons), wszystkie w bbox, 0 braków w CSV. [Stykówka](sheet.png). Azymuty zdjęć UNVERIFIED.
- Od 0 do 10 proponowanych kamer i 2 kandydatów dostaw. Bez potwierdzonych bram dla zestawu. Obie trasy kierunkowe po 14 way OSM, trzy ronda, dwie relacje zakazu na łącznicach. © OpenStreetMap contributors, ODbL 1.0.
- [OSM na ortofoto GUGiK](map.png), [wycinki](tiles.png), [bramy i ronda](detail.png). Starszy zachodni arkusz nie oddaje obecnego ronda. Przy warsztacie brakuje osi dojazdowych.
- Zmienione pliki — research/refs-dw676-suprasl-02/ (README, STATUS, manifest, JPG, osm.json, osm.py, photos.py) oraz ten katalog (raport, check.py, crop.py, detail.py, PNG, tests.txt). Cache kwerend w Data/raw/refs/refs-dw676-suprasl-02/ poza Git.
- [Budżety](tests.txt) — 77 passed, 84,35 s. wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/research-dw676-suprasl-02-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
- Wyłącznie research. Bez zmian generatora i regionu, buildu, symulacji przejazdu, Unity i VQA High clear/overcast. ADR 0384 niedostępny w tej rewizji.
- Lider — uzgodnić powiat podstawowy, sprawdzić aktualne oznakowanie i obwiednię zestawu przy Niemeńskiej, następnie --check-route i odbiór obu szwów w buildzie.
- Gotowe do scalenia po recenzji lidera jako referencje — TAK.
