# Fale 20–24 · poprawki po przeglądzie

Gałąź `codex-waves-fix-s25`. Poprawki obejmują 7 ustaleń P1 i 6 ustaleń P2. Kolejność zależności to **19 → 20 → 21 → 24**. Fale 22 i 23 mają własne kotwice w dotychczasowej sieci. Pełny przebieg pozostaje zablokowany przez dane wskazane niżej.

| Ustalenie | Poprawka i stan |
|---|---|
| P1.1 · Inwentarz etapu 2 i Wiadukt | Dodano 54 przypięcia NMT/ORTO, w tym 6 przejętych z etapu 1 dla wspólnych arkuszy. Wszystkie przeszły kontrolę SHA i rozmiaru. `prepare` wymaga zintegrowanego etapu 1 oraz zgodnych grafów, tras i GLB. W tym worktree brak grafu Wiaduktu. |
| P1.2 · Zasięg PRG i kotwice DK65 | Dodano lokalny wycinek PRG z `OT_ADJA_A` BDOT10k i weryfikację rzeczywistych paczek dla rdzenia oraz pierścienia. Fala 21 ma pokrycie 6/23 → 21/23, a fala 24 0/21 → 21/21. Fala 24 wymaga integracji fali 21. W tym worktree brakuje grafów DK65 01–07. |
| P1.3 · Kolejność budowy szwów | Każda faza przygotowuje wszystkie grafy i wysokości, następnie buduje siatki nowych kafli i gotowych sąsiadów po obu stronach szwów. Import następuje po budowie siatek. Kolejność zweryfikowano na atrapach kroków. |
| P1.4 · Dwa algorytmy via | `--check-route` i eksport do Unity korzystają z tej samej funkcji `control_route_path` na grafie skierowanym z zastosowanymi poprawkami jezdni. |
| P1.5 · Pobieranie OSM i CC0 | Bramki sprawdzają przypięty PBF i lokalne skany. W trybie offline oba moduły przerywają pracę przy braku albo niezgodności źródła. PBF przeszedł kontrolę SHA. Cache CC0 ma 10 braków na 80 plików. |
| P1.6 · Współbieżny zapis | Wspólna blokada serializuje fazy 20–24. Cache OSM, LoD i wybrane pliki BDOT/far-field są publikowane przez podmianę ukończonego pliku. Zależności sprawdzają wpisy zintegrowanych etapów i zgodność GLB kotwic z manifestem. |
| P1.7 · Fałszywa ciągłość korytarza | Bramki 20–24 sprawdzają oba kierunki, tożsamość przejazdu wewnątrz kafla, położenie pasa względem punktu z `szwy.csv` oraz odrębne przejazdy przy powtórnych wizytach. Wyboru można dokonać jawnie w `corridors.paths`. Próba syntetyczna odrzuciła błędne połączenie z luką 0 m. |
| P2.1 · Miejsce przed dużym zapisem | Pomiar wolnego miejsca od początku i przed generacją, importem oraz renderem. 40 GiB zapasu i co najmniej 2 GiB na większy zapis to `WORKING_VALUE`. Wpływ innych procesów i koszt pełnej kolejki pozostają `UNVERIFIED`. |
| P2.2 · Znaczniki oparte na czasie | Odciski SHA-256 obejmują plan, przypięcia, grafy sąsiadów, produkty i sceny. Zmiany wymuszają ponowną budowę lub import. `reimport -Tile` obsługuje przebudowane kotwice, w tym etap 3 w fali 24. |
| P2.3 · NoData i roczniki | Osobne raporty NMT i ORTO dla każdej fali. Bramki odrzucają brakujące próbki NMT, naprawy IDW w jezdni i luki w maskach źródłowych ORTO. Rocznik z `sources.authored.json` musi zgadzać się z indeksem offline. Rzędne gotowych GLB pozostają do odbioru. |
| P2.4 · Pochodzenie zakazów i mapowanie KRTG | Schemat, nazwa i SHA PBF są sprawdzane przed budową. Po utworzeniu grafu porównywana jest pełna lista relacji z przypiętym PBF. KRTG loguje identyfikatory relacji poza grafem i zatrzymuje publikację przy utracie relacji mającej lokalne pokrycie. |
| P2.5 · Kolejność odbioru | Korytarze, szwy i budżety są sprawdzane przed renderem. Zestawy kamer muszą się zgadzać dla obu warunków High przed/po i z sąsiadem/bez. `final -VisualAccepted` publikuje katalog, graf i linki po potwierdzeniu aktualnych PNG. |
| P2.6 · Zatrzymanie po pilocie | Fala 21 domyślnie kończy na 09, a fala 23 na 03. `-PilotAccepted` uruchamia pełną kolejkę po udokumentowanym odbiorze pilota. |

## Brakujące wejścia

- **PRG dla Grajewa 22–23.** Braki mają odpowiednio 3 457 873 m² i 4 426 088 m² w dwóch nakładających się pierścieniach. Wspólna obwiednia luki w EPSG:2180 to w przybliżeniu `724643 649764 729546 651623`. Uzupełnij PRG z lokalnej kopii lub pobierz wycinek GUGiK i ustal z niego wymagane paczki. Łączna obwiednia dotychczasowego i wymaganego AOI to `724643 575000 800000 651623`. [Pomiar PRG](prg.txt)
- **Dwa arkusze NMT 2025 pilota fali 21.** Przywróć `83184_1736695_N-34-94-D-a-3-3.asc` i `83334_1748312_N-34-94-D-c-1-1.asc` pod `Data/raw/nmt-grajewo-2025` według SHA z inwentarza. [Audyt rastrów](wejscia.txt)
- **10 map CC0.** Przywróć mapy `diff`, `nor_gl`, `rough`, `ao` i `disp` dla `cobblestone_03` oraz `cobblestone_floor_08` według manifestu. [Audyt CC0](cc0.txt)
- **Kotwice poprzednich etapów.** Po odbiorze fali 19 zintegruj Wiadukt przed falą 20. Po odbiorze fali 21 zintegruj DK65 01–07 przed falą 24. Mońki, Wygoda, DK8 Wasilków 01 i DK8 Korycin 01 przeszły kontrolę graf–manifest–GLB. [Audyt kotwic](kotwice.txt)

## Weryfikacja i pliki

- 30 wywołań `-WhatIf`, 26 skryptów PowerShell bez błędu składni, 63/63 testy budżetowe i 77/77 testów celowanych. Kontrola PRG dla 82 nowych kafli daje 44/82 → 80/82 pierścieni z pokryciem. [WhatIf](whatif.txt) · [Kolejność](kolejnosc.txt) · [Budżety](testy.txt) · [Testy celowane](testy-celowane.txt)
- Zmieniono pakiety `artifacts/regen-wave-20-s25`–`24-s25`, inwentarz i plany `Data/Plans/d67-etap2` oraz `d67-etap3`, wycinek `Data/Admin/powiaty_prg_bdot.geojson`, współdzielone narzędzia worldgen, eksport trasy, kontrolę CC0, ADR 0219/0274, testy i `STATUS.md`.
- W tym zleceniu nie uruchamiano Unity, `build_world`, ingestu ani pobierania. Brak nowych PNG, przejazdów i pomiarów gotowych szwów. Stan wizualny pozostaje `UNVERIFIED`.

Po uzupełnieniu wejść pierwszym krokiem lidera jest odbiór i integracja fali 19 oraz uruchomienie na gałęzi wykonawczej `pwsh -NoProfile -File artifacts/regen-wave-20-s25/prepare.ps1 -Wave19Accepted`. [Procedura fal](../regen-wave-20-s25/README.md)
