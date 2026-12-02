# Preflight fal 25–27 · 2 grudnia 2026

Audyt statyczny w `codex-preflight-25-27-s25`, baza `5c95cd8e4`. Odczytano plany, przypięty lokalny PBF, grafy i manifesty kotwic. Uruchomiono bramki tylko do odczytu, testy GIS i `-WhatIf`.

| Fala | Kolejka, rejestr, spec i szwy | Cache na dysku | Nowe kafle z zakazami i overrides | Werdykt przed startem |
|---|---|---|---|---|
| 25 · etap 7 · S19 Krynice | 2 nowe, 7 kotwic, 10/8 wizyt, 9/7 szwów kierunkowych | 43/43 | zakazy 2/2, overrides 0/2 → 2/2 | `prepare` ma komplet danych. `chain` ma bloker strict KRTG na istniejących grafach S8/Jeronik. |
| 26 · etap 8 · S8 Zambrów | 23 nowe, 1 kotwica, 24/24 wizyty, 23 podwójne szwy | 104/104 | zakazy 23/23, overrides 0/23 → 23/23 | Czeka na publikację etapu 7. Strict KRTG blokuje kotwica, są też kandydaci w nowych kaflach. |
| 27 · etap 9 · DK19 Sokółka | 21 nowych, 1 kotwica, 22/22 wizyty, 21 szwów (2 podwójne) | 91/91 | zakazy 21/21, overrides 0/21 → 21/21 | Dane pilota kompletne. Po pilocie ryzyko strict w Sokółce. Start po 25–26 wynika z kolejności właściciela. |

## Spójność i dane wspólne

- `prepare`, `chain`, `final` wszystkich fal oraz `pilot-qa` i `chain -PilotAccepted` fali 27 zaliczyły 11 wywołań `-WhatIf`, w tym asercje `common.ps1`. Testy etapów 7–9 potwierdziły kolejki, przejazdy, położenie punktów na wspólnych bokach i rejestr `regions.py` względem definicji. Fale 25 i 27 mają `d67-full` + swoją kolejkę. Fala 26 ma spec etapu 1 + swoją kolejkę, co zachowuje dojazd do `s8-12`.
- `wave_preflight inputs` w trybie odczytu przeszedł dla wszystkich 46 kafli i obu odświeżanych kotwic. Sprawdził przypięcie PBF, zakazy, pliki arkuszy oraz paczki rdzeni i pierścieni z rozmiarem i SHA. Stan wszystkich 238 wierszy `cache.csv` sprawdzono na dysku (także rozmiar, gdzie widnieje w CSV). Okno OSM w kodzie to `(22.19, 52.96, 23.65, 53.66)`.
- Dziewięć kotwic zaliczyło kontrolę graf–trasa–manifest oraz SHA i rozmiar wszystkich GLB High/Low z manifestów. W zapisanym `terrain.json` każda ma `missing_samples: 0` i brak wpisu o IDW. `dk65-04` i `dk65-07`, przebudowywani sąsiedzi fali 25, mają graf, trasę, oba bazowe GLB oraz `missing_samples: 0`. Dla dziewięciu istniejących grafów bez planowanej zmiany (7 nieodświeżanych kotwic + 2 sąsiadów) porównanie zapisanych zakazów z PBF według `osm_way` przeszło.
- Tabele `pokrycie.csv` wykazują 0 NoData NMT w rdzeniu i marginesie oraz 0 NoData ORTO w rdzeniu. To pomiary źródeł. Próbkowanie po wpasowaniu jezdni i wynikowy IDW mają status `UNVERIFIED`. Wspólna bramka wymaga `missing_samples == 0` i dla każdej naprawy IDW w jezdni dopuszcza wyłącznie `samples == 1`. Różnice surowego gruntu na stykach z kotwicą wynoszą maks. 0,221 mm na fali 26 i 0,267 mm na fali 27 według zapisanych pomiarów.
- Aktywny `Data/Streaming/route_links.yaml` zawiera starsze korytarze. Szkice fal mają kolejno 18/48/44 linki i po 2 korytarze, bez kolizji ID z aktywnym plikiem. Przed `final` trzeba dopasować końce pasów i włączyć korytarze. Fala 25 ma do tego `linki.py`, w 26/27 trzeba włączyć dopasowane szkice według README. Przyjęty przez `wave_corridors` promień od punktu osi wynosi 8 m. Drugi punkt ma znaczenie zwłaszcza w fali 26 (rozstaw 11,072–53,829 m).
- Trzy gałęzie i worktree fal 25–27 nie były jeszcze zarejestrowane lokalnie przy audycie. Przeniesienie uzupełnień przed `prepare` pozwala utrzymać ważność jego odcisku, który obejmuje m.in. `overrides.yaml`.

## Strict KRTG

`build_route_graph.py` odwzorowuje zakazy przez węzeł `via_node`. Dla niemapowalnej relacji strict kończy się kodem 1, gdy w surowym grafie jest węzeł via, odcinek via-way lub obie strony from/to. Relację przyciętą z punktem poza kaflem i tylko jedną stroną bramka raportuje jako `clipped references`. Poprawne przypięcie pliku JSON przechodzi wcześniejszą bramkę, także gdy relacja później jest niemapowalna.

| Fala | Ustalenie | Skutek |
|---|---|---|
| 25 | W zapisanym grafie `s8-01` są wszystkie ways relacji via-way `12093945` i `12093946`. W `s8-01` dla `19021705` i w `dk8-s8-jeroniki` dla `20989917` obecny węzeł skrętu ma tylko jedną stronę relacji w grafie. | Obie kotwice należą do zbioru `worlds` w `chain`. Na tych grafach cztery relacje spełniają warunek lokalnego braku mapowania. `s8-02` relacja `12093943` ma via poza kaflem i tylko stronę to, kandydat na zwykły clip. |
| 26 | Kotwica `s8-12` ma w zapisanym grafie wszystkie ways czterech relacji via-way `12093916/17/20/21`. W `s8-zambrow-04` via-way `12093906` obejmuje lokalną drogę `888490237`. W `-02` obie strony `12093907/08` przecinają kafel, a oba węzły via leżą poza nim. W `-22` relacja `4760475` ma `from_way: null`, bez alternatywnego from i z lokalnym punktem via. | Kotwica daje bloker na zapisanym grafie. Dla `-02/-04/-22` to przewidywany FAIL po eksporcie, jeśli surowy graf zachowa wskazane odcinki lub węzeł. Siedem innych relacji w nowych kaflach ma punkt poza kaflem i tylko jedną stronę, co daje przewidywane clips. |
| 27 | W `dk19-sokolka-21` relacja `18943487` wskazuje from `40579855` z `service=parking_aisle`, a węzeł `313937196` leży w kaflu i łączy się z DK19 `1374841328`. `roadgraph.py` filtruje alejki. Relacja `17392007` w `-17/-18` oraz `18958022` w `-21` mają via poza kaflem i po jednej stronie. | `18943487` grozi lokalnym FAIL strict, jeżeli węzeł wystąpi w grafie. Trzy pozostałe wystąpienia przewidywane jako clips. W pilocie 01–03 skan nie wskazał analogicznego przypadku. |

Przed kosztowną budową siatek rozstrzygnąć obsługę via-way, zakazów z obiema stronami w kaflu i punktem poza nim oraz relacji z odnogą świadomie wyłączoną z ruchu. Zachować przypięte relacje, a poprawkę polityki lub odwzorowania sprawdzić na pierwszym grafie każdej kategorii. W wynikach dla nowych kafli geometria źródłowa jest przybliżeniem grafu po filtrach.

## Odbiór poszczególnych fal

### 25 · S19 Białystok Zachód – Krynice

- Brak wymaganego numeru etapu w `dependencyStages`. Kotwice z `d67-full` to `s8-02`, `s8-01`, `dk65-01`, `dk8-s8-jeroniki`, `dk65-02`, `dk65-05`, `dk65-06`. Przebudowy `dk65-05/06` i sąsiadów `dk65-04/07` dotyczą otwarcia węzła według ADR 0357. Najpierw porównać aktywne osie i zachować przejazd przez Fasty.
- Wspólny bok `dk65-01 / dk8-s8-jeroniki` występuje dwa razy w kierunku Krynic. Łącznica `310634007` ma 119,503 m wizyty w Jeronikach i pierwszy punkt 0,733 m od węzła OSM. Dwa portale dzieli 85,698 m. Odbiór z obydwoma kaflami. Pierwsza wizyta w `dk65-01` ma 286,022 m. W `s8-01` obejrzeć zmianę pasa przez klamrę `head_from` z `s8-02` (plan dokumentuje 3,75 m rozjazdu bez klamry).
- Na pozostałych wspólnych bokach CSV zawiera obie osie oraz pole właściwego kierunku. Skan OSM nie znalazł mostu ani wykluczonej alejki na badanych bokach. Istniejące mosty w `dk65-02` obejrzeć po odtworzeniu świata. NMT 2025 i ORTO 2024 pochodzą sprzed otwarcia S19, więc niweleta i roboty ziemne pozostają do odbioru.

### 26 · S8 Jeżewo – Zambrów

- Techniczny dojazd od `s8-11` przez `s8-12`. `prepare` wymaga pełnego katalogu etapów 1 i 7. W kontrolowanym katalogu było 14/14 wpisów etapu 1 i 0/2 etapu 7. Szkic zachowuje wejście `head_from: route:s8-11` i obie jezdnie. Sprawdzić również wcześniejszy wyjazd na DW671.
- Najważniejsze szwy to `16 / 17 / 18` z oboma pomostami `372723840/41` ciętymi na dwóch krawędziach i `21 / 22` z mostami S8 `253656365/73` nad Dębem. Surowy PBF wykazuje dodatkowo most drogi poprzecznej `253656392` 19,461 m od osi na `21 / 22` i przejście dla zwierząt `1155388180` na `01 / 02`, 0,789 m od punktu jezdni powrotnej (odległości w planie poziomym). Na `09 / 10` kąt powrotu 70,88°. Oglądać spod obiektów oraz z obu jezdni. Kafel 17 ma tylko 71,643/32,875 m osi i wymaga jednoczesnego załadowania 16+17+18. `no_standalone_start` obejmuje też 19 i 21.

### 27 · DK19 Wasilków – Sokółka

- Kotwica `dk8-wasilkow-03` już należy do `d67-full`; dojazd przez `dk8-wasilkow-02`. `dependencyStages = @()`, więc `prepare` technicznie nie wymaga wpisów etapów 7 i 8. Kolejność zatwierdzoną przez właściciela zapewnia lider. Pilot obejmuje 01–03, a rozszerzenie wymaga aktualnego stempla kadrów i kafli.
- Dwa punkty są na `01 / 02` (13,591 m) i `02 / 03` (17,311 m). W `02 / 03` szew tnie wiadukt `269075493` 5,251 m od początku pomostu (pomiar planu). Przed przyjęciem pilota obejrzeć spód, dylatację, skrajnię, ewentualny dodatkowy przyczółek i zmianę 2→3 pasów. PBF wykazuje też parkingową `306576272` przecinającą ten bok 262,917 m od najbliższej osi DK19. Porównać z oczekiwanym filtrem przy odbiorze zapór i portali, bez otwierania wyjazdu na parking.
- `02`, `18`, `20` mają `no_standalone_start`. Kafel 20 ma 99,053 m, a osie na bokach `19 / 20` i `20 / 21` są 72,335 i 67,670 m od narożnika. Wschodni bok kotwicy ma dodatkowe przecięcie way `305194000`, do porównania ze stanem zapór. Odbiór obu podejść od DK8 po dopasowaniu szkicu linków.

## Dowody i ograniczenia

- `test-wejscia.log` (188 pozytywnych kontroli wejść), `test-plany-budzety.log` (88 pozytywnych testów planów i czterech zestawów budżetowych), `test-wejscia-runtime.log` (trzy bramki wejść, porównanie zakazów istniejących grafów, dwa testy definicji i noStart), `whatif.log`, `audyt.py`/`audyt.log`, `linki-krtg.log`, `tagi-osm.log` w katalogu zadania.
- Obejrzano archiwalne pary przed/po `s8-12` w clear i overcast, wschodni kadr `dk8-wasilkow-03` oraz ortofoto wiaduktu 02/03. W pokazanych parach `s8-12` geometria drogi w kadrze wygląda spójnie. Kadr Wasilkowa pokazuje teren przy krawędzi. Ortofoto pokazuje dwa ślady przez styk i drogę pod wiaduktem. Bieżące High clear/overcast przed/po i przejazdy wymagają wykonania podczas właściwych fal.
- Zakres wykonania objął statykę i regresje GIS. Nie uruchomiono Unity, generatorów, pobierania ani świeżego pomiaru masek rastrów. Rzędne jezdni po wpasowaniu, aktualne PNG, wydajność i przejezdność są `UNVERIFIED`.

**Następny krok lidera** — przenieść commity wstępne do baz fal, rozwiązać strict KRTG na zapisanych grafach `s8-01` i Jeronik, po czym uruchomić `pwsh -File artifacts/regen-wave-25-s25/prepare.ps1` we właściwym worktree. Przed przejściem do 26 opublikować etap 7. Dla fali 27 zatrzymać rozszerzanie, jeśli wiadukt pilota nie przejdzie oględzin i przejazdu.
