# Karta 443 — tile-podlaskie-069-118-s25
WIP na bazie a7e8a8be90. Kontrola wejść 35beb944e1, audyt 596b125e78, testy b387ff6f1a. Brak odbioru.

## Wejścia i blokada
coverage.csv potwierdza ADR 0829, NMT 4 464 769 próbek i orto 67 108 864 pikseli bez luk według indeksu. Brak katalogu cache prep5. W lokalnych ścieżkach manifestów zgodne SHA dla 4/15 plików (PBF 77 939 164 B i trzy paczki 2004). Brak 4 ASC, 4 TIFF i BDOT10k/LoD1/LoD2 dla 2006. Razem oczekiwane 479 078 652 B. Szczegóły i SHA w files.csv.
Alias odrzucony przez kontrolę rejestracji (stage.log). Po przejściu do fizycznego katalogu tego samego worktree CheckOnly i DetachDerived zwróciły 1 przed zmianami (CheckOnly.log i DetachDerived.log). Data/raw lokalny, derived nadal junction do main, generated brak. Produkty regionu przed/po bez zmian. Pin 2025 zgodny z S i E, W i N bez sources.authored.json. Orto 2024. Wysokości i styki rastrów UNVERIFIED.

## OSM © OpenStreetMap contributors, ODbL, Geofabrik 261108
Zakres authored mieści się w bbox nagłówka PBF. audit.py przez wgpy sprawdza SHA i przecina geometrie z bbox EPSG:2180 [713483 632063 715531 634111]. audit.json i osm.log zawierają geometrie, tagi, wspólne węzły i przecięcia. Filtr wstępny po pierwszym węźle może pominąć długie obiekty. To analiza źródła przed generacją.
63 ways highway 15 850,13 m, w tym 6 track 2512,54 m. Bez track 13 337,59 m wobec 13 337,6 m planu. 130 ways building przecina pole wobec 129 budynków WORKING_VALUE, różnica do sprawdzenia po obrysach i relacjach.
S61 1728,17 m wobec 1728,2 m. Po dwa pasy jednokierunkowe, beton, maxspeed:hgv 80, toll:hgv=yes, maxaxleload 11,5, maxheight=default bez oznaczonej wartości, start_date 2021-07-20. Brak tagu budowy i jawnego zakazu HGV na osiach. Brak relacji restriction w wyniku filtra. Znaki, KRTG i bieżące roboty UNVERIFIED.
- 958839232 S (714920,35 632063) → E (715531 632655,87).
- 958839233 E (715531 632675,70) → S (714903,76 632063).
- W 068-118 przez 309375833 (713483 633096,33) łączy się z 223050933 od S 069-117 (713580,76 632063), dalej przez sieć 1191574893 do 1075344162 na N 069-119 (714212,52 634111) i 177806267 na E 070-118 (715531 633845,50). Topologia OSM, pary szwów UNVERIFIED. Najpierw odbiór karty 442.
- Cztery styki z S61 tylko awaryjne (ADR 0829). Odcinki 1299342044/49/50 mają access=destination. 1394931953 dochodzi do E bez połączenia wewnątrz. Pięć węzłów gate bez szerokości, dwa bus_stop 2408542990/91. Bez orto i BDOT nie wybrano typologii.

## Testy i wznowienie
tests.log — wgpy -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py, 77 passed, exit 0, 201,54 s (210,86 s z uruchomieniem).
Lider powinien wskazać dostępny cache prep5. Z C:/kamion-wt/tile-podlaskie-069-118-s25 wykonać pwsh scripts/stage-podlasie.ps1 -Region podlaskie-069-118 -CacheRoot $cache -CheckOnly i po sukcesie -DetachDerived. Dopiero po izolacji ingest, build_region --offline-index, punkty QA, route_endpoints, --check-route i build_world z eksportem. Nie wykonano tych etapów ani kontroli kolizji, rastrów, chunków, importu, PNG High clear/overcast i pomiarów playera. Czas budowy i budżety playera UNVERIFIED.
