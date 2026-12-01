# Etap 3 · DK65 N od Moniek do Grajewa

Decyzja właściciela z 30.11.2026. Od zachodniej krawędzi kafla `monki` do Ełckiej w Grajewie oś DK65 mierzy 34 664,76 m. Przez Downary-Plac prowadzi do skrzyżowania z DW670 na Goniądz (km 8,62, węzeł OSM 1134812140), a dalej przez Osowiec-Twierdzę, Biebrzę, Rudę i Koszarówkę. Dojazd do centrum Goniądza należy do korytarza DW670. Synteza kończy pomiar przy skrzyżowaniu w Grajewie (34,43 km). W tym planie przyjęto dalszy punkt audytu północnego na Ełckiej, wewnątrz tej samej komórki.

Źródłami są `artifacts/codex-road-dk65-north-s25/{odcinki.csv,pomiary.json,bdot-lod2.json}` i `artifacts/codex-road-synthesis-s25/pomiary.json`. Geometria i tagi pochodzą z lokalnego PBF 2026-11-08, © OpenStreetMap contributors, ODbL 1.0. Pozycje podano w metrach EPSG:2180 (E, N). Status wszystkich nowych regionów to `definition_only`.

## Kolejność przejazdu i odbiór

1. Pilot obejmuje kafle 01–09 i 12,73 km do wyjścia za Kanałem Rudzkim. Na szwie z Mońkami way 98072434 przecina krawędź w (750347,000; 623683,951). Zapis istniejącej trasy zaokrągla północną współrzędną do 623684 m. Po imporcie uzgodnić punkty obu pasów i współrzędne grafu. Przy zjeździe na Goniądz sprawdzić skręt i miejsce na oczekującą naczepę. Zweryfikować przejazdy kolejowe w km 9,05 i 10,56, niweletę mostu na Biebrzy (way 58806560) i Kanału Rudzkiego (440562862).
2. Kafle 10–23 prowadzą do Grajewa. Skontrolować przeprawę w Rudzie (631865670), sygnalizację i rozdzielone wloty DW665. Ostatni punkt trasy jest końcem przejazdu kontrolnego wewnątrz miasta. Cztery narożne kafle z odcinkiem krótszym niż 173 m oznaczono `no_standalone_start` według ADR 0231. Sprawdzić po obu stronach zamknięcia, kolizje, wysokość i kierunek przejazdu.
3. Jedyny szew osi z dotychczasową siecią prowadzi przez Mońki. Etap 1 (DW669/S8 W) i etap 2 (DW678 na południe od Krywlan) łączą się pośrednio przez istniejącą sieć. [Kolejka budowy](queue.csv) · [Przecięcia osi z krawędziami i identyfikatory OSM](szwy.csv)
4. Po udostępnieniu danych i zakończeniu pomiarów #11 zająć slot heavy. Wykonać ingest i build_region, następnie build_world, eksport trasy i import Win64. Dla szwów, mostów, przejazdów i wlotu DW665 zapisać kadry z kabiny i z góry w High clear oraz High overcast przed poprawkami i po nich. Obejrzeć pary PNG. Przejechać każdy szew w obu kierunkach, wpisać potwierdzone route_links i dopiero po odbiorze dodać sceny do katalogu. Zestaw do próbnego buildu to `Data/build_regions.d67-etap3.json`.

### Odbiór narożnika 12–14 i przejazdów kolejowych 07–08

W kaflu 13 way OSM 23356619 ma 27,70 m osi. Oś mija narożnik (736011, 634111) o 8,80 m i przechodzi przez zachodni bok pod kątem 70,3° od normalnej. Po południowo-zachodniej stronie narożnika brakuje kafla. W próbie przesunięcia szwu 12→13 o 64 m na południe oś w 13 wydłuża się do 95,69 m, a rozmiary kafli 12 i 13 na osi północ–południe wynoszą odpowiednio 1984 m i 2112 m. Zmiana podzieliłaby też wspólną krawędź z 11. Zachowujemy siatkę ADR 0203 i tryb przejazdowy kafla 13 według ADR 0231. Odbiór wymaga jednoczesnego załadowania 12, 13 i 14. Na szwach (736020,354; 634111) i (736011; 634137,073) sprawdzić w obu kierunkach ciągłość pasów, kolizji, pobocza i rowu oraz brak zapór na otwartym połączeniu. Kadr z góry ma pokazać oba szwy i brakującą ćwiartkę. Szczelina w obrysie jezdni lub kolizji blokuje odbiór.

Etap kolei ADR 0217 jest włączony w 07 i 08. Odczyt przypiętego PBF oraz kilometraż z audytu DK65 wskazują poniższe punkty do odbioru. Identyfikatory OSM służą do kontroli wygenerowanych płyt i wyposażenia. W kaflu 08 oba węzły na DK65 mają ten sam ref OSM i dzieli je 34,3 m, więc trzeba obejrzeć całą strefę przejazdu oraz bliskie skrzyżowanie przed szwem z 09. W kaflu 07 osobno odebrać DW670, przyszłą kotwicę fali 24.

| Kafel | Droga | Węzeł OSM | E, N (EPSG:2180) | Położenie na DK65 |
|---|---|---:|---|---|
| 07 | DK65 | 3466269513 | 742994,26 · 628886,85 | km 9,051 |
| 07 | DW670 | 2296357504 | 743364,64 · 628653,65 | — |
| 08 | DK65 | 1134826743 | 741934,27 · 629896,10 | km 10,528 |
| 08 | DK65 | 1124808606 | 741933,88 · 629930,36 | km 10,562 |

Przed pilotem odtworzyć źródła torów przez `build_region` dla 07 i 08, następnie sprawdzić `rail.json`, zgodność płyt z niweletą jezdni i wyposażenia z referencją oraz ciągłość torów na szwie 07→08. Na szwie 08→09 sprawdzić z DK65 koniec toru OSM 1529391757 (106,55 m na zachód od osi drogi na szwie). W 09 most kolejowy nad Biebrzą ma własne nadpisanie `rail_bridge_silhouette`. Ewentualne przedłużenie torów do 09 wymaga odbioru razem z tym mostem.

## Dane lokalne i dalsza weryfikacja

Kontrola PRG i paczek powiatowych przechodzi dla wszystkich 23 rdzeni i pierścieni ±4200 m. W kaflach 22–23 rdzeń leży w powiecie grajewskim (2004), a pierścienie sięgają powiatu ełckiego (2805). Wspólny wycinek PRG WFS dla tych dwóch pierścieni usuwa luki na styku granic z osobnych paczek BDOT10k. Pilot wymaga również przywrócenia dwóch przypiętych plików NMT 2025, `N-34-94-D-a-3-3` i `N-34-94-D-c-1-1`. Są zapisane w [cache.csv](cache.csv) pod `Data/raw/nmt-grajewo-2025`.

- [Godła 1:5000 według produktu i kafla](arkusze.csv) · [Pokrycie rdzenia według obwiedni lokalnych rastrów](pokrycie.csv). W obu produktach wszystkie 44 godła są lokalnie. Obwiednie rastrów pokrywają 100% każdego z 23 rdzeni. Obliczenia obejmują margines 32 m i tolerancję nominalnych arkuszy 2 m (WORKING_VALUE etapu 1). Metodę porównano z 98 lokalnymi godłami. Roczniki arkuszy zapisano w rejestrze, a pokrycie wyliczono z obwiedni lokalnych rastrów. We wszystkich rdzeniach sprawdzić NoData. Przy szwie w Mońkach zacząć od NMT 1 m PL-EVRF2007-NH 2022 i ortofoto RGB 0,25 m 2025. Wybór roczników dalej na północ pozostaje UNVERIFIED.
- [Paczki BDOT10k i budynków według TERYT](paczki-powiatowe.csv). BDOT10k GPKG, LoD1 2024 i LoD2 2017 są dostępne dla powiatów 2008, 2004 i 2805. Tabela obejmuje powiaty z rdzenia, rejestru kafla i pierścienia. Paczki 2805 są przypięte w manifestach pod `Data/raw/gugik-wave21`.
- Przed generacją potwierdzić, że lokalny PBF pokrywa pełne obwiednie nowych kafli. NMPT w dolinie i na nasypach przyda się do odbioru.

## Ograniczenia i punkty zleceń

[Tagi wszystkich 414 odcinków DK65 z kilometrażem i way ID](hgv.csv). Na całej osi występuje `maxaxleload=10` (t/oś). W audycie dróg brak wartości maxweight, maxheight i hgv na osi. Oznakowanie aktualne, ograniczenia węzłowe, skręty i dojazdy do bram są UNVERIFIED. Przed wystawieniem oferty sprawdzić nacisk każdej osi, masę całkowitą, wysokość, relacje skrętów i legalny powrót. Blokować ofertę przekraczającą potwierdzony limit.

| Propozycja | Punkt odniesienia | Warunek uruchomienia |
|---|---|---|
| Mońki → Downary-Plac, dostawa zaopatrzenia | Rejon stacji przy (746545, 626408), OSM n5249550306 | Wybrać bazę startową w Mońkach i zmierzyć wjazd dostawczy, miejsce rozładunku i skręt powrotny. |
| Mońki → magazyn na podejściu do Grajewa | OSM w815479019, (733146, 642830) | Potwierdzić bramę z drogi publicznej i przejazd zestawu bez cofania na DK65. |
| Grajewo → Mońki, ładunek powrotny | OSM w1137716825, (729479, 646524) | Zmierzyć promień przy bramie, plac manewrowy i trasę powrotu przez węzeł DW665. |

Współrzędne POI z syntezy wskazują obiekt do rozpoznania. Pozycje bram, profil ładunku i dostępność dla HGV pozostają UNVERIFIED.
