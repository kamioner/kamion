# Pieczurki–Grabówka (ADR 0373)

**Stan: region offline wygenerowany, odbiór świata w toku.** Gałąź `tile-bialystok-pieczurki-grabowka-s25`, baza `a552ee717`.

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

Oględziny 7 plansz ortofoto–graf zakończone. Na wschodzie 7 przecięć dróg residential. Zachodni `bialystok-pieczurki` i północny `bialystok-bagnowka-sowlany` czekają na pomiar dwustronny. Odczyt nie obejmuje kolizji ani wysokości powierzchni z sąsiedniego GLB. [32 punkty krawędzi](seam-own-side.json), [plansze](przed/)

Następny krok po zwolnieniu slotu to generacja świata, eksport trasy, pomiary GIS i testy budżetowe. Polecenia są w [build-offline.ps1](build-offline.ps1). Opcjonalny import Win64, VQA High clear/overcast i przejazd należą do odbioru lidera. Dla nowego pola nie ma sceny bazowej.

Do integracji po odbiorze lider dopina region_menu, region_catalog, build_regions, route_links i tile_graph. Powinien włączyć zachodni oraz północny portal po sprawdzeniu obu kierunków, ciągłości przekroju i wysokości, KRTG oraz zachowania zapór na brzegach. E i S są poza zakresem sąsiadów tej fali.
