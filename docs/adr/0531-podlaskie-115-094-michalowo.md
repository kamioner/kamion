# ADR 0531 — Michałowo, podlaskie-115-094

Propozycja do integracji, karta 146, 2026-12-15. Odbiór Win64 oczekuje.

## Decyzja

Przyjąć roboczo kierunek N–E przez Michałowo dla kontroli DW686. Nie ma jeszcze grafów sąsiadów w tej rewizji. Wlot wymaga uzgodnienia z liderem. Zachować obrysy źródłowe i automatykę generatora. Nie przypisano indywidualnych wzorców drewnianych szczytów, cerkwi ani ratusza bez potwierdzenia funkcji i bryły. Sprawdzić rytm ogrodzeń i cofnięcia fasad, przystanki, wjazdy i zieleń przy moście w widoku kierowcy.

## Dane i odtworzenie

Siatka ADR 0203 (15, −6), EPSG:2180 [807691,582911,809739,584959], kotwica [808715,583935,150.54]. GUGiK BDOT10k 2002, LoD1 2024 i LoD2 2017, N-34-108-C-c-4-1 i -2 z zatwierdzonego indeksu WFS prep3. NMT 2025 PL-EVRF2007-NH, orto 2024. © OpenStreetMap contributors ODbL, Geofabrik podlaskie-261108. Atrybucje, SHA i status prawny w manifestach.

Po prywatnym stage-podlasie.ps1 -DetachDerived, KAMION_OFFLINE=1 przez wgpy.cmd, dla --region podlaskie-115-094 uruchomić tools/worldgen/build_region.py --offline-index, tools/worldgen/roads/build_world.py --check-route, pod slotem heavy tools/worldgen/roads/build_world.py --context --refresh-restrictions i scripts/export-route.py. Ingest zgłasza zaakceptowany indeks offline kodem 1.

## Kontrola

- NMT 143,37–162,47 m, 0 braków, R16 2049² 8 396 802 B. Orto 8192² 17 811 744 B. Po 64 GLB, High 689 947 176 B, Low 335 399 056 B.
- Plan 32 451,5 m, graf 31 694,47 m (różnica −757,03 m, przyczyna UNVERIFIED), 253 węzły i 306 krawędzi. Plan BDOT10k 1498 WORKING_VALUE, wynik 1503 + 203 OSM, 204 domyślne wysokości.
- DW686 z planu 2556,1 m, pomiar osi 2556,107 m. N [808005.234,584959] way 1394161556 do 115-095, E [809739,583195.845] way 345711350 do 116-094. Most 297762861. Oba kierunki po 34 węzły. Eksport N–E 1278 punktów, 2555,42 m. KRTG 306/306, 0 relacji zakazów. Na DW686 nie znaleziono tagów ograniczeń ciężarowych ani budowy w PBF. 50 km/h i 4,5 m w grafie nie potwierdzają oznakowania. Aktualne roboty, nośność i legalność zestawu UNVERIFIED.
- 0 koliderów i 0 przeszkód wizualnych w teście trasy. Pierwsza próbka bez pokrycia jest 0,29 mm od siatki, po 1 cm jest nawierzchnia. Bez ręcznej korekty. Poza trasą 13 lane_blind_end. Przed ResolveClosures dwa przecięcia na E, pary 1474673024/297762868 i 345711350/624387521. Zweryfikować w streamingu po integracji. Końce grafu W/E/S/N odpowiednio 1/8/2/5, sąsiedzi 114-094, 116-094, 115-093, 115-095.
- Na orto DW686 biegnie przez miasto, łuk na północy i most. Automatyczny profil Młynowej −3,38 m przy IQR 9,12 m i dystansie BDOT 0,02 m nie uzasadnia przesunięcia osi. Brak odbioru szwów w parach i testu playera.

## Wznowienie 16.12.2026

Po aktualizacji do ca6bca8dd odtworzono prywatnie 8/8 SHA wejść. Poprzedni prywatny world nie zachował się. Nowy katalog produktów względem worktree to artifacts/tile-podlaskie-115-094-s25/rebuild/Data/raw/derived/podlaskie-115-094. Wspólny derived odłączony. Ponowne testy czterech zestawów GIS 77/77 w 105,69 s (wcześniej 75 + 2 pominięte).

Ponownie 253 węzły, 306 krawędzi, 1706 budynków, 34 węzły N–E. Wszystkie 128 chunków, rastry i eksport trasy zgodne z wcześniejszym SHA. Kontrola po obecnym już route_start przypisuje 1 z 13 lane_blind_end do trasy (poprzednio 0). Węzeł j:n1588489385, pas 1, 2 pasy do 1, verge_grass, E/N lokalnie −28,49 / 182,67 m, najbliższa próbka toru 4,47 m. Sprawdzić w kabinie. Test obwiedni potwierdza 0 kolizji, 0 przeszkód wizualnych i 1 próbkę bez nawierzchni na początku (0,288 mm, pokrycie po 1 cm).

Prywatny wariant zawiera tylko trasę tego pola w wejściach tła. Wykluczono 74 budynki zamiast 0. Nie zastępować śledzonego manifestu tym wariantem. Przed importem odtworzyć tło i rekwizyty z kompletnym zestawem tras i zasobów integracji. Brak grafów czterech sąsiadów w tej rewizji. Odbiór szwów i Win64 pozostaje otwarty.
