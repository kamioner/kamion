# codex-regen-generatory-s25 — wstrzymać integrację
Gałąź codex-regen-generatory-s25. Scalenie cb791f5f0 z main 4408c2d07. Ostatni eksport b00879a36, obrazy a90e4507b. Porównanie z wcześniejszymi eksportami z 3cd172eb1. Zakres w zakres.md.
Ponowiono build_region i build_world pod heavy dla 12 kandydatów. 11 ukończonych, 704 High GLB, 308 zmienionych SHA, 0 błędów SHA. Łącznie 6 244 609 524 → 6 243 773 376 B. Wyniki per kafel w check-final.txt.
DK65-Grajewo-09 blokuje TypeError list - tuple na beam_bridge.py:399 w _rail_approaches. Szczegóły w dk65-grajewo-09.new.world.log. Brak eksportu, zrzutów i potwierdzenia B-153 oraz B-207. Generator bez zmian.
## Regresje kontroli drogowej
- dw669-wiadukt 73 → 74. Krawężnik na jezdni poza trasą OSM 355151588, 53.1138048 N 23.1213686 E. Ślepe pasy 53 → 54, przeszkody 8 → 7. Na trasie liczby bez zmian.
- s8-zambrow-17 5 → 6. Nowa przeszkoda poza trasą na w1195195098, 53.0454298 N 22.3678013 E. Na pozostałych 9 kaflach suma uwag bez zmian. Klasyfikacja na trasie zależy od obecności route_start, m.in. DK19-03 ma teraz 125 uwag na trasie przy 126 łącznie w obu przebiegach.
## Weryfikacja
- 2483/2483 dróg w PBF. Przekroje network bez zmian na wcześniejszych grafach. roadgraph przywraca 70/90 km/h na DK19-03 w569433548. Dowody audit.txt i speed.txt.
- Jedyny region testu KRTG to bialystok-industrial-c. Plik game/Assets/_Project/UI/Resources/CabDisplay/Nav/bialystok-industrial-c_route.bytes względem 4408c2d07 ma 56 366 → 56 382 B. Zmiana osi 10 krawędzi po aktualizacji sąsiadów, 3909 → 3911 punktów po 8 B. Na 5 krawędziach 152–156 zakaz ciężarówek → dojazd do celu, maski pasów identyczne. Bajt 11759 odtworzony w neighbor-route.log. Końcowy eksport zgodny bajtowo z gałęzią. Zob. krtg.txt i neighbor-pass.log. Brak potwierdzenia strzałek w grze.
- Szwy 17 → 20, drogi 135 → 156, obecnie 0 FAIL i 0 WARN, tak samo jak przed scaleniem na 20 szwach. Porównanie network-before.json, network-after.json i network-new.json.
- High clear/overcast w screens, 42 pary after/current ze wszystkich 11 kafli. Obejrzano zestawienia *.current.png. Największa różnica MAE 0,0425803 na knyszyn-w, dw671-seam-east-lines overcast, widać zabudowę sąsiada. Na DK19-03 liście nadal ograniczają ocenę skrajni. Brak oczywistej nowej usterki w kadrach. Pierwotne before dostępne dla 5 kafli.
- Każdy eksport 77/77 budżetów, GIS -x zatrzymany na test_catalog_covers_generated_tiles. Na gałęzi 95/95 łącznie z trasami. Pełny GIS w kopii po synchronizacji skryptów i danych 5350 zaliczonych, 41 niepowodzeń, 118 pominiętych, 1 xfailed. Lista w gis-final.log. Obejmuje m.in. dwa testy niedokończonego DK65, katalog, szczelność skrzyżowań i trzy budżety poza zakresem (dk8-wasilkow-02, dw671-jezewo-02, dw678-01). Nie przypisano całej listy regeneracji.
## Integracja przez lidera
Dane w Data/Regions i Data/SourceManifests oraz KRTG w Git. Chronione generated wyłącznie w paczkach *.patch w katalogu zadania, GLB w lokalnym products. Nie stosować całych paczek ponownie. Kontrola poniżej przeszła w worktree. Najpierw naprawić B-153, zbadać oba wzrosty i błędy GIS. Dopiero potem powtórzyć DK65 i sprawdzić paczki.
    $patches=(Get-ChildItem artifacts/codex-regen-generatory-s25/*.patch).FullName
    git apply --check --whitespace=nowarn '--include=Data/Regions/*/generated/*' '--include=art-source/*' @patches
