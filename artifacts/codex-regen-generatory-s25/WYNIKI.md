# codex-regen-generatory-s25 · wynik częściowy

Scalenie main 05219c3e6, dane 56669ba9a. Z 12 kandydatów 11 eksportów High w prywatnej kopii przed scaleniem. Zakres i źródła w zakresie opisanym w pliku zakres.md. Po scaleniu wykorzystano te eksporty bez ponownego build_world. Main zmienił m.in. roadgraph.py i roads/network.py, więc zgodność eksportów z nowym generatorem pozostaje UNVERIFIED.

## Dane i pomiary

Zapisano grafy, manifesty, konfigurację i pozostałe dane regionów poza generated w Data/Regions i Data/SourceManifests. Wykaz paczek w files.tsv. Zgodnie z zakazem zapisu do generated wyniki dla tego katalogu są w commitach jako pliki patch w artifacts/codex-regen-generatory-s25. GLB lokalnie w products w worktree. Nie stosować całych paczek drugi raz. Sprawdzenie pozostałej części po scaleniu zakończone powodzeniem.

|Kafel|High przed [B]|High po [B]|
|---|---:|---:|
|bialystok-industrial-c|542192528|542177884|
|bialystok-mickiewicza|1147261284|1147264304|
|dw669-wiadukt|929935088|929935604|
|knyszyn-w|410574528|410567276|
|knyszyn|614358812|612015668|
|dk19-sokolka-02|brak|543445048|
|dk19-sokolka-03|brak|338102652|
|dw676-suprasl-08|brak|565180964|
|s8-zambrow-16|brak|430924876|
|s8-zambrow-17|brak|359506648|
|s8-zambrow-18|brak|365488600|

Każdy ukończony eksport ma 64 GLB, zero niezgodności SHA w kontroli eksportu. Wzrost o 3020 B na Mickiewicza i 516 B na wiadukcie. Szwy 17 → 20, FAIL 0 → 0, po zmianach 156 dróg i 0 WARN. Dowody network-before.json i network-after.json. High clear i overcast w screens, 62 PNG, w tym 20 par na pięciu kaflach z bazą. Dwie pary dw678-seam-dojlidy identyczne, największa różnica w pixels.txt na knyszyn-w, dw671-seam-east-lines clear. Brak potwierdzonej regresji wizualnej, sześć nowych kafli bez porównania przed. Zrzuty dotyczą eksportów sprzed scalenia.

## Testy i blokady

- Po scaleniu test odtwarzalności wskazał bajt 11759. Jedyny region tego testu to bialystok-industrial-c. Odtworzono game/Assets/_Project/UI/Resources/CabDisplay/Nav/bialystok-industrial-c_route.bytes, 56366 → 56382 B. Po zmianie 18/18 tras i 77/77 wymaganych budżetów na gałęzi (resume.log). W kopii przejściowy błąd test_asset_matches_spec ustąpił po odtworzeniu metadanych wiaduktu, 77/77 (final.budget.log).
- Dodatkowe testy szwów Białegostoku i Knyszyna oraz budżetów miejskich po scaleniu 94 zaliczone, 4 błędy (seams.log). Wszystkie cztery występowały już w knyszyn-w.gis.log. Katalog nie obejmuje wszystkich raportów. High ponad 2000000 trójkątów na dk8-wasilkow-02 (2025864), dw671-jezewo-02 (2102422), dw678-01 (2113103). Poza jedenastką. Brak podstaw, by przypisać je regeneracji.
- Pełny GIS w kopii po knyszyn-w miał 32 błędy, 5085 zaliczeń, 127 pominiętych i 1 xfailed. Kolejne próby GIS per kafel zatrzymywały się na pierwszym błędzie. Końcowy final.gis.log przerwany przy 97%. Pełnej zielonej serii po scaleniu nie potwierdzono.
- dk65-grajewo-09 bez eksportu. beam_bridge.py w _rail_approaches odejmuje tuple od list (wiersz 399, dk65-grajewo-09.world.log). Bez zmian generatorów. Nie potwierdzono naprawy B-207 ani działania strzałek w grze.

## Następny krok lidera

Zlecić naprawę B-153 i rozstrzygnąć integrację chronionych wyników po zmianach main. Przed integracją sprawdzić w PowerShell pozostały zakres paczek z katalogu worktree.

    $patches=(Get-ChildItem artifacts/codex-regen-generatory-s25/*.patch).FullName
    git apply --check --whitespace=nowarn '--include=Data/Regions/*/generated/*' '--include=art-source/*' @patches

Następnie ponowić eksport w prywatnej kopii pod heavy i pełny GIS. Nie traktować gałęzi jako gotowej do wydania.
