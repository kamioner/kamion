# Wyniki research-bialystok-starosielce-zachod-s25

Pakiet [README](../../research/refs-bialystok-starosielce-zachod/README.md) gotowy do recenzji. Przed pracą pakiet nie istniał. Po pracy 28 plików w research/refs-bialystok-starosielce-zachod (README, STATUS, manifest, drogi, punkty, relacje, budynki, kamery i O01–20.jpg). Bez modyfikacji gry, generatorów i regionu.

- 0 → 52 obejrzane kadry, w tym 32 zdjęcia Mapillary z jednej sekwencji Lipowa–Kruszewska i 20 wycinków GUGiK dla siedmiu osi. 52/52 sum SHA-256 zgodne, sześć CSV o stałej liczbie pól w obrębie pliku. Surowe zdjęcia i ćwiartki WMS poza Git w Data/raw/refs/refs-bialystok-starosielce-zachod/.
- 0 → 371 linii, 165 punktów, 17 relacji ograniczeń z PBF, 1740 obiektów BDOT10k, 14 kamer. Atrybucje w README i manifeście. Źródło danych GUGiK (geoportal.gov.pl), © OpenStreetMap contributors ODbL 1.0, Mapillary © picturehoover CC BY-SA 4.0.
- Dowody lokalne obok raportu [zdjęcia](street.jpg), [drogi](o0.jpg), [przemysł](o1.jpg), [południe](o2.jpg), [przejścia](o3.jpg), [place i szwy](o4.jpg), [siatka pomiarów](grid.jpg), [testy](testy.txt). Siatka od lewej O06, O04, O17, przesunięcia pikselowe (160,160), (160,300), (0,320). Testy budżetowe przed UNVERIFIED, po 77 passed w 115,90 s.
- Polecenie z katalogu worktree
```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
- Ograniczenia. Brak zdjęć z poziomu ulicy dla pięciu pozostałych osi, potwierdzenia aktualnych znaków, gatunków i zgody na wjazdy. 0/3 zleceń dopuszczonych. Brak pliku ADR 0369 w rewizji. Zakres badawczy bez ingestu, build_world, Unity i VQA clear/overcast. Nie wykonywano push ani merge.
- Lider powinien sprawdzić w pierwszej kolejności obwiednię skrętu 793201202 → 208193919 i STOP w kierunku powrotnym. Dla 196784131 zbadać zawracanie. Dla 339398420 sprawdzić wjazd od Porosłów. Nie dodawać skrótu przez pas zieleni O08.
