# Etap 3 · DK65 N od Moniek do Grajewa

Decyzja właściciela z 30.11.2026. Od zachodniej krawędzi kafla `monki` do Ełckiej w Grajewie oś DK65 mierzy 34 664,76 m. Przez Downary-Plac prowadzi do skrzyżowania z DW670 na Goniądz (km 8,62, węzeł OSM 1134812140), a dalej przez Osowiec-Twierdzę, Biebrzę, Rudę i Koszarówkę. Dojazd do centrum Goniądza należy do korytarza DW670. Synteza kończy pomiar przy skrzyżowaniu w Grajewie (34,43 km). W tym planie przyjęto dalszy punkt audytu północnego na Ełckiej, wewnątrz tej samej komórki.

Źródłami są `artifacts/codex-road-dk65-north-s25/{odcinki.csv,pomiary.json,bdot-lod2.json}` i `artifacts/codex-road-synthesis-s25/pomiary.json`. Geometria i tagi pochodzą z lokalnego PBF 2026-11-08, © OpenStreetMap contributors, ODbL 1.0. Pozycje podano w metrach EPSG:2180 (E, N). Status wszystkich nowych regionów to `definition_only`.

## Kolejność przejazdu i odbiór

1. Pilot obejmuje kafle 01–09 i 12,73 km do wyjścia za Kanałem Rudzkim. Na szwie z Mońkami way 98072434 przecina krawędź w (750347,000; 623683,951). Zapis istniejącej trasy zaokrągla północną współrzędną do 623684 m. Po imporcie uzgodnić punkty obu pasów i współrzędne grafu. Przy zjeździe na Goniądz sprawdzić skręt i miejsce na oczekującą naczepę. Zweryfikować przejazdy kolejowe w km 9,05 i 10,56, niweletę mostu na Biebrzy (way 58806560) i Kanału Rudzkiego (440562862).
2. Kafle 10–23 prowadzą do Grajewa. Skontrolować przeprawę w Rudzie (631865670), sygnalizację i rozdzielone wloty DW665. Ostatni punkt trasy jest końcem przejazdu kontrolnego wewnątrz miasta. Cztery narożne kafle z odcinkiem krótszym niż 173 m oznaczono `no_standalone_start` według ADR 0231. Sprawdzić po obu stronach zamknięcia, kolizje, wysokość i kierunek przejazdu.
3. Jedyny szew osi z dotychczasową siecią prowadzi przez Mońki. Etap 1 (DW669/S8 W) i etap 2 (DW678 na południe od Krywlan) łączą się pośrednio przez istniejącą sieć. [Kolejka budowy](queue.csv) · [Przecięcia osi z krawędziami i identyfikatory OSM](szwy.csv)
4. Po udostępnieniu danych i zakończeniu pomiarów #11 zająć slot heavy. Wykonać ingest i build_region, następnie build_world, eksport trasy i import Win64. Dla szwów, mostów, przejazdów i wlotu DW665 zapisać kadry z kabiny i z góry w High clear oraz High overcast przed poprawkami i po nich. Obejrzeć pary PNG. Przejechać każdy szew w obu kierunkach, wpisać potwierdzone route_links i dopiero po odbiorze dodać sceny do katalogu. Zestaw do próbnego buildu to `Data/build_regions.d67-etap3.json`.

## Dane lokalne i dalsza weryfikacja

Aktualizacja po przeglądzie fal 20–24. Lokalna warstwa BDOT10k pochodząca z PRG uzupełniła 15 z 17 pierścieni poza pierwotnym AOI. Do pełnej kolejki brakuje granic i wynikających z nich paczek dla pierścieni 22–23. Wspólna obwiednia luki w EPSG:2180 wynosi w przybliżeniu (724643, 649764, 729546, 651623). Pilot wymaga również przywrócenia dwóch przypiętych plików NMT 2025, `N-34-94-D-a-3-3` i `N-34-94-D-c-1-1`. Są zapisane w [cache.csv](cache.csv) pod `Data/raw/nmt-grajewo-2025`. Audyt odnalazł brak obu w lokalnym cache.

- [Godła 1:5000 według produktu i kafla](arkusze.csv) · [Pokrycie rdzenia według obwiedni lokalnych rastrów](pokrycie.csv). W obu produktach wszystkie 44 godła są lokalnie. Obwiednie rastrów pokrywają 100% każdego z 23 rdzeni. Obliczenia obejmują margines 32 m i tolerancję nominalnych arkuszy 2 m (WORKING_VALUE etapu 1). Metodę porównano z 98 lokalnymi godłami. Roczniki arkuszy zapisano w rejestrze, a pokrycie wyliczono z obwiedni lokalnych rastrów. We wszystkich rdzeniach sprawdzić NoData. Przy szwie w Mońkach zacząć od NMT 1 m PL-EVRF2007-NH 2022 i ortofoto RGB 0,25 m 2025. Wybór roczników dalej na północ pozostaje UNVERIFIED.
- [Paczki BDOT10k i budynków według TERYT](paczki-powiatowe.csv). Paczki BDOT10k GPKG, LoD2 2017 i LoD1 2024 są lokalnie dla powiatów monieckiego (2008) i grajewskiego (2004). Na styku 2008/2004 wczytać oba zestawy. Dla 17 pierścieni otoczenia lista jest minimalna. Rejestr poza lokalnym PRG zawiera robocze przypisania na podstawie udziału BDOT 2008 i przebiegu trasy w powiecie grajewskim. Dodatkowe powiaty na obrzeżach są UNVERIFIED.
- Przed generacją rozszerzyć istniejący wycinek PRG na wszystkie nowe pierścienie ±4200 m i zachować dotychczasowy zasięg. Minimalna wspólna obwiednia obu zakresów to (724643, 575000, 800000, 651623). Ponowić dobór powiatów według ADR 0219 i testy rejestru. Okno `osm_extract.BBOX_WGS84` kończy się na 53,50°N i 22,60°E od zachodu. Rozszerzyć je o pełne bbox nowych kafli przed ekstrakcją z lokalnego PBF. NMPT w dolinie i na nasypach przyda się do odbioru.

## Ograniczenia i punkty zleceń

[Tagi wszystkich 414 odcinków DK65 z kilometrażem i way ID](hgv.csv). Na całej osi występuje `maxaxleload=10` (t/oś). W audycie dróg brak wartości maxweight, maxheight i hgv na osi. Oznakowanie aktualne, ograniczenia węzłowe, skręty i dojazdy do bram są UNVERIFIED. Przed wystawieniem oferty sprawdzić nacisk każdej osi, masę całkowitą, wysokość, relacje skrętów i legalny powrót. Blokować ofertę przekraczającą potwierdzony limit.

| Propozycja | Punkt odniesienia | Warunek uruchomienia |
|---|---|---|
| Mońki → Downary-Plac, dostawa zaopatrzenia | Rejon stacji przy (746545, 626408), OSM n5249550306 | Wybrać bazę startową w Mońkach i zmierzyć wjazd dostawczy, miejsce rozładunku i skręt powrotny. |
| Mońki → magazyn na podejściu do Grajewa | OSM w815479019, (733146, 642830) | Potwierdzić bramę z drogi publicznej i przejazd zestawu bez cofania na DK65. |
| Grajewo → Mońki, ładunek powrotny | OSM w1137716825, (729479, 646524) | Zmierzyć promień przy bramie, plac manewrowy i trasę powrotu przez węzeł DW665. |

Współrzędne POI z syntezy wskazują obiekt do rozpoznania. Pozycje bram, profil ładunku i dostępność dla HGV pozostają UNVERIFIED.
