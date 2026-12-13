# Białystok Bacieczki Północ · kafel 14 · ADR 0374

Wygenerowano pełny kafel z trasą. Odbiór warunkowy. Otwarta integracja, diagnostyka zapór, GIS i Win64.

## Zakres i odtworzenie

Gałąź tile-bialystok-bacieczki-polnoc-s25, scalenie main 3f6afa934. W Git są Data/Regions/bialystok-bacieczki-polnoc (graf, teren, budynki, ortho, manifest, pin, punkty QA, overrides.yaml, trasa, restrictions i generated), trzy manifesty per kafel w Data/SourceManifests, ADR 0374, STATUS.md i dowody. Prywatne dane wynikowe poza Git w offline/Data/raw/derived/bialystok-bacieczki-polnoc pod katalogiem dowodów. Zweryfikowano rozmiary i SHA 273 plików kopii (sha256-produktow.csv). Nie zapisywano do wspólnego derived.

EPSG:2180 [772875,597247,774923,599295], kotwica 773899/598271/113,97 m EVRF2007. NMT 2025, 2049², ortofoto 2024 8192², 103 węzły, 106 krawędzi, 336 budynków. Źródła i decyzje w ADR. Prywatny staging i build_region opisują stage-private.ps1 i build-region-private.ps1. Z katalogu worktree po przygotowaniu wejść uruchomić pwsh artifacts/bialystok-bacieczki-polnoc/build-world-private.ps1. Komendy, czasy i kody wyjścia w etapy.csv. Ostatni build_world 400,38 s, eksport 7,65 s. Pierwsze zbieranie GIS wymagało uzupełnienia danych przez retest.ps1.

## Lodowa i dojazd do Osowicz

Porównanie lodowa-przed.jpg z junctions/lodowa-szew-e.jpg oraz przegląd 8 par orto–GLB i 2 nakładek w przeglad.png. Wspólna geometria dwóch skrzyżowań przerywała jezdnię. Lokalny curb_radius 4 m WORKING_VALUE pozwolił zachować łącznik. Trasa 1034,06 m, 518 punktów, 0 przeszkód kolizyjnych i wizualnych. Liczba próbek bez powierzchni spadła z 11 do 3, wewnątrz kafla z 8 do 0. Indeksy 0, 1 i 517 leżą poza E o 1,591 / 0,563 / 1,044 m (surface.log). Sprawdzić po dołączeniu Zawad Zachód. Automatycznie naprawiane skrzyżowania 1 → 0, ślepe zakończenia pasów 5 → 3 poza trasą. Spadek ponad próg na w207642282 pozostaje do kontroli. Odświeżono ograniczenia skrętów, 0 wpisów. Brak potwierdzenia tonażu. Teren 207645613 pozostaje poza zleceniami ze względu na ogrodzenie i prywatną drogę. Wjazd i promień manewru UNVERIFIED.

64 High i 64 Low. High 466268448 → 465415148 B, Low 182305196 → 181444892 B. Derived 723380836 B. W 13 kadrach szczyt 1072362 / 333504 trójkątów, 0 przekroczeń city_outer 2400000 / 1050000 według tests/gis/test_city_budget_s25.py.

## Bramki i przekazanie

- Budżety 77/77. GIS szwów 475/476, wspólny test fallback NMT oczekuje słownika bez margin_samples. Pełny GIS przed i po korekcie 5011 OK, 29 błędów, 156 pominiętych, 1 xfail. Lista w wyjatki.txt i szczegóły w pytest-gis.log. Katalog, graf i aktualność raportów wymagają integracji. Są też błędy poza kaflem, w tym budżety dk8-wasilkow-02, dw671-jezewo-02 i dw678-01. Brak niezależnego przebiegu czystego main, więc nie przypisuję wszystkich błędów bazie.
- Kleeberga S 10 dróg, 0 FAIL, 0 UWAGA, przejście profilu 0,25 m. NMT maks. 0,0004 m. W GLB przy ±0,02 m maks. różnica 0,03315 m dla 9 par. Na 707108023 brak trafienia po stronie Kleeberga, przy ±0,5 m różnica 0,00416 m. edge-closures zwraca 1 dla pary 552414357/707108023 przed ResolveClosures. Sprawdzić przycięcie w playerze. Brak sąsiednich produktów E/N/W w prywatnej bazie, wyjścia 4/5/1.
- Lider dodaje kafel do region_menu, region_catalog, build_regions, route_links i tile_graph, sprawdza licencje i nawigację. Powtórzyć GIS po integracji. Po sprawdzeniu PHONE_RUN i zajęciu heavy wykonać import Win64, High clear/overcast i przejazdy na szwach, zwłaszcza obu portalach E i przy zaporach S. Nowy kafel bez sceny bazowej. Import i VQA Unity oczekują.
