# Pieczurki–Grabówka (ADR 0373)

**Stan: świat i trasa wygenerowane, odbiór warunkowy.** Gałąź `tile-bialystok-pieczurki-grabowka-s25`, wznowienie po scaleniu main w `af5c34dcc`.

| Metryka | Przed | Po build_region |
| --- | ---: | ---: |
| Węzły / krawędzie dróg | 0 / 0 | 394 / 453 |
| Obrysy budynków | 0 | 1874 |
| NMT 1 m | brak | 2049 × 2049, 0 braków, 8 396 802 B |
| ORTO RGB 0,25 m | brak | 8192 × 8192, 0 braków źródłowych, 16 604 170 B |
| Kotwica | z karty (E/N) | 784139 / 594175 / 172,71 m PL-EVRF2007-NH |
| Wejścia stagingu | brak prywatnych kopii | 15/15 SHA zgodnych, 598 999 160 B |
| Czas build_region | — | 175,34 s |

BBox pełnego pola EPSG:2180 [783115, 593151, 785163, 595199]. Pliki regionu i ich manifesty mają sprawdzone SHA. [Audyt regionu](audit-region.json), [SHA wejść](stage-sha256.csv), [log generatora](build_region.log)

Trasa kontrolna po samych drogach tertiary od Ciołkowskiego 614216220 do Przemysłowej 81710303 ma 2754,63 m na grafie źródłowym. Wariant do Białostockiej przez Wiśniową ma wpis OSM 8 t i nie został wybrany. Kwalifikacja drogowa zestawu i rzeczywiste oznakowanie pozostają UNVERIFIED. [Graf](graph-probe.txt), [źródła i place](zrodla-ruchu.md)

| Krawędź | Way | E/N EPSG:2180 | Z NMT [m] | Pasy / szer. w grafie [m] |
| --- | ---: | --- | ---: | --- |
| N | 81710303 | 783711,110 / 595199,000 | 162,07 | 2 / 6,0 |
| W | 614216220 | 783115,000 / 593655,288 | 163,94 | 2 / 6,0 |
| W | 1453402568 | 783115,000 / 594542,332 | 155,88 | 2 / 6,5 |
| S | 430998458 | 784741,349 / 593151,000 | 161,07 | 2 / 7,0 |

Oględziny 7 plansz ortofoto–graf zakończone. Na wschodzie 7 przecięć dróg residential. Oba szwy zmierzono na grafach sąsiadów. Odczyt nie obejmuje kolizji ani wysokości powierzchni z sąsiedniego GLB. [32 punkty krawędzi](seam-own-side.json), [plansze](przed/)

Polecenia są w [build-offline.ps1](build-offline.ps1). Opcjonalny import Win64, VQA High clear/overcast i przejazd należą do odbioru lidera. Dla nowego pola nie ma sceny bazowej.

Do integracji po odbiorze lider dopina region_menu, region_catalog, build_regions, route_links i tile_graph. Powinien włączyć zachodni oraz północny portal po sprawdzeniu obu kierunków, ciągłości przekroju i wysokości, KRTG oraz zachowania zapór na brzegach. E i S są poza zakresem sąsiadów tej fali.

## Odbiór offline po drugiej generacji

Nowy region bez poprzedniego świata. Po dodaniu reguły dachów do overrides.yaml i powtórzeniu build_world (2920,07 s) audyt potwierdził SHA chunków oraz instancji. W katalogu Data/raw/derived/bialystok-pieczurki-grabowka tego worktree pozostaje 1 123 599 513 B poza Git. [Audyt](audit-world.json), [komendy, czasy i kody wyjścia](world-commands.csv).

| Pomiar | Pierwsza generacja | Końcowa |
|---|---:|---:|
| High, 64 GLB [B] | 696 709 028 | 697 949 744 |
| Low, 64 GLB [B] | 312 051 768 | 312 296 676 |
| Maks. trójkąty High / Low | 3 220 499 / 937 206 | 3 220 499 / 937 206 |
| Trasa [m] | 2752,61 | 2752,61 |
| Kolizje / wizualne / brak powierzchni | 0 / 0 / 0 | 0 / 0 / 0 |

Profil city_dense, progi 3 600 000 / 1 550 000, oba maksima przy roundabout_01_above poniżej limitów. [Budżety](pytest-budzety.log) 75 zaliczonych, 2 pominięte. [Kontrola](route-check.log) 25 węzłów, [eksport](export-route.log) 1377 punktów, [skan](route_obstacles.json). Zmienione pliki obejmują Data/Regions tego ID wraz z generated, manifest far-field, KRTG i meta, ADR 0373, STATUS oraz dowody.

W prywatnej kopii git checkout-index z grafami pobranymi przez git archive uruchomiono wgpy.cmd -B tools/worldgen/qa/seams.py --tiles bialystok-pieczurki-grabowka,<sąsiad> --json ../seam-<sąsiad>.json --md ../seam-<sąsiad>.md przed zmianą dachów. [W 7bd492a2a](seam-bialystok-pieczurki.md) 5 dróg, 2 przejścia profilu. [N b442fffa4](seam-bialystok-bagnowka-sowlany.md) 5 dróg. Oba 0 FAIL i 0 UWAGA. Północna kopia bez overrides.yaml. Po integracji ponowić na wersjach docelowych.

[Plansza](qa.png) obejmuje 7 porównań ortofoto–GLB i 4 PNG GIS. Widoczny ciąg osi do krawędzi pola, na Przemysłowej dwa boczne wloty. Uproszczone place w geometrii drogowej nie potwierdzają możliwości manewrowania zestawem. Bez aktywnego zlecenia.

## Otwarte punkty

- [Zapory](edge-closures.log) zwracają kod 1 przed ResolveClosures. Na S krzyżują się pary 163054260/163054275 i 169564253/237814883. Narzędzie przewiduje przycięcie obu. Sprawdzić wynik w Win64. road_consistency_qa.json zgłasza 25 lane_blind_end do przeglądu, w tym 20 dalej niż metr od brzegu. Skan trasy nie rozstrzyga tych przypadków.
- Pełny GIS pod heavy w prywatnej kopii z sąsiadami, wgpy.cmd -B -m pytest -q -p no:cacheprovider tests/gis. [Lista 27 błędów](gis-summary.txt), [log](gis-tests.log). 5005 zaliczeń, 168 pominięć, 1 xfail. Kopiowanie części długich ścieżek artefaktów i research ograniczył Windows. Dwa testy QA północy bez overrides. Własny błąd dachów poprawiony, [3 testy fasad zielone](facades.log). Pełnego GIS po korekcie nie powtarzano.
- Lider uzupełnia katalog i graf, w tym etykietę „Białystok – Pieczurki–Grabówka”. Pozostałe wyjątki obejmują m.in. budżety dk8-wasilkow-02, dw671-jezewo-02 i dw678-01, dane innych regionów, raport fidelity, materiały i oznakowanie. Bez oddzielnego przebiegu bazowego ich pochodzenie pozostaje UNVERIFIED. Po integracji powtórzyć GIS oraz odbiór Win64 opisany wyżej.
