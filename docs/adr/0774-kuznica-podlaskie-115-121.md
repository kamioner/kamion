# ADR 0774 — Kuźnica, podlaskie-115-121

Karta 388, plan 125, siatka ADR 0203 (15,21). Odbiór zablokowany. Zachować blokadę z blocked261-573.csv do decyzji lidera o masce granicy lub dodatkowym źródle. Nie uzupełniać luk wysokością kotwicy.

EPSG:2180 [807691,638207,809739,640255]. Kotwica (808715,639231,179.01 m PL-EVRF2007-NH). GUGiK 2025, NMT bez danych na 1 734 879 z 4 198 401 węzłów rdzenia i 1 852 655 z 4 464 769 z buforem. Audyt prep5 remaining.log podaje lukę PRG/BDOT 2 384 426 m². Orto 2024 ma pełną maskę, lecz czarny obszar na wschodzie. Widać roboty na łuku zachodnim. Osie OSM z 2026 nie mają tu tagu construction. Stan bieżący UNVERIFIED.

## Szew z ADR 0613

W na X 807691. OSM Geofabrik podlaskie-261108 © OpenStreetMap contributors ODbL. Siedem przecięć grafu 114-121 zgodnych do 0,001 m w XY. Cztery dodatkowe track w PBF. DK19 wjazd 1271826150 Y 639393.049, powrót 1271826148 Y 639407.135, po dwa pasy jednokierunkowe, 100 km/h wg tagów. Brak innych przecięć ref=19 z ramką. Drogi 248353378 i 778116275 przecinają W przy Y 638719.398 i 638741.083 i są połączone w obu kierunkach. Problem zamknięcia 0,39 m z ADR 0613 pozostaje otwarty.

Diagnostyka pełnych ways przecinających pole, bez przycinania węzłów i bez walidacji manewrów, wykazała połączenia 1271826150 → 248348550 → 1271826148 oraz 248353378 → 1271826148. Nie znalazła 1271826150 → 248353378. To nie dowodzi zakazu. 248348550 ma hgv=designated. Na innych pasach po stronie M6/P6 m.in. 274707177 i 274707195 mają hgv=no i maxweight=3.5. Nie zatwierdzać trasy ciężarowej bez kontroli dostępu i organizacji przejścia.

Po decyzji o zakresie przygranicznym powtórzyć staging i sprawdzić oba kierunki w generatorze oraz w playerze z 114-121. Szwy N/S i wysokości UNVERIFIED. E poza planem.
## R3 19.12.2026 — ADR 0960 zastępuje blokadę źródeł z pierwszej wersji
Staging i GIS dopuszczone. Odbiór playera oczekuje. Maska PRG z buforem zawiera 1 935 887 pomiarów i 2 528 882 węzły kontynuacji zagranicznej, bez IDW. Braki 1 852 655 → 0. Kotwica ma kod 3, 147,745 m od Polski. Obowiązuje Z 168,98 m z kontynuacji zamiast wcześniejszego 179,01 m. EPSG:2180 [807691,638207,809739,640255], orto 8192², R16 2049². Maksymalne odległości wierzchołków poza PRG to 200,000504 m dla dróg i 143,755 m dla budynków (tolerancja kontroli 0,01 m WORKING_VALUE).

Graf 190 węzłów i 226 krawędzi. Wygenerowano 152 budynki wobec 191 OSM WORKING_VALUE w planie, różne źródła i zakres. Mediana odległości obrysu od osi 10,08 m, maksimum 80,86 m. Orto 2024 pokazuje budowę w korytarzu łuku DK19 i czarny obszar wschodni. OSM 261108 bez construction na badanych ways. Przejezdność bram, ich szerokości, przystanki i funkcje zabudowy UNVERIFIED. Bez ręcznego przypisania typologii.

Trasa kontrolna po DK19 od W przez 1271826150, 1271826143, 1271826142 i 1451422109 do (808317.951,638321.742), przed terminalem. 5 węzłów, 699 punktów, 1397 m. Na tych ways po dwa pasy jednokierunkowe bez jawnych zakazów HGV. Brak relacji zakazów skrętu w eksporcie. Graf kierunkowy potwierdza wcześniejsze wyniki osiągalności, w tym brak dojścia z 1271826150 do 248353378. Nie oznacza to oceny legalności manewrów. Oba wskazane wcześniej odcinki z limitem 3,5 t są poza grafem. Nie zatwierdzono tranzytu przez granicę.

W z 114-121 ma 7 dróg, 0 FAIL, 0 UWAGA, 4 wiersze przejść. DK19 na trasie ΔXY i ΔZ 0 m, szerokość 8,871 → 9 m. N 1 przecięcie, S 6, E 0. Brak grafów N/S w tej rewizji, ciągłość wysokości poza krajem i zamknięcie z ADR 0613 do odbioru z sąsiadami. Na trasie 0 zgłoszeń road_consistency, poza nią 22 ślepe pasy, 2 przeszkody i 1 element wyposażenia na pasie. Dwie ściany terenu powyżej 0,15 m, maks. 0,263 m. Sprawdzić przed aktywacją.
