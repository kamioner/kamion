# ADR 0524 — Jedwabne, podlaskie-072-105

Karta 139, plan 859. Pole (−28, 5) wg ADR 0203, potok regionu wg ADR 0166. Status proponowany, wlot do uzgodnienia z liderem.

## Decyzja

Trasę kontrolną prowadzimy po DW668 od W [719627, 607261.927] do N [719787.466, 607487] w EPSG:2180. Zachowujemy osobno jednokierunkowe ramiona starego przebiegu Łomżyńskiej. Relacja OSM 21434855 zabrania skrętu z 1286250268 przez 11930564566 na 1286250269. Nie dotyczy osi 1286250270 → 1286250266 → 1286250272 ani jej odwrotności. Brak tagów budowy i HGV na tych trzech odcinkach w podlaskie-261108 nie rozstrzyga legalności zestawu. Prędkość 50 km/h i skrajnia 4,5 m z wartości domyślnych są UNVERIFIED.

## Dane i konsekwencje

Przypięty NMT 2025 PL-EVRF2007-NH, orto 2024 i BDOT10k 2007 (kod powiatu). Kotwica [720651,606463,151.55]. Oś łuku i rozwidlenie potwierdzone na orto. Zachować wyspę i przejście przy bocznym wlocie w kontroli z kabiny. Nie przypisujemy rynku ani dominanty kościelnej do tego łuku. Brak potwierdzenia tych funkcji w obrysach BDOT przy trasie. Wymiary z typologii pozostają WORKING_VALUE.

Graf 12 115,355 m wobec 12 234,3 m planu. Filtr roadgraph pomija dwie alejki parkingowe 1561894059 i 1561894571 (118,932 m łącznie). Pozostała różnica mieści się w zaokrągleniu planu. 737 budynków BDOT10k i 33 OSM wobec 727 BDOT10k WORKING_VALUE. Brak produktów sąsiadów w tej rewizji, do połączenia W 071-105, N 072-106, E 073-105 i S 072-104. Pomiary i logi w artifacts/tile-podlaskie-072-105-s25.

## Weryfikacja

Oba kierunki przechodzą kontrolę grafu. Trasy po pasach mają 307,6 m W–N i 303,6 m N–W. Dwa braki nawierzchni N–W leżą poza polem. W obu kierunkach brak trafień w obwiedni ADR 0300. Odbiór warunkowy. Raport spójności wskazuje krawężnik [719719.04,607299.63] przy 11930564498. Odległość od polilinii N–W to 1,06 m. Sprawdzić koła na łuku po integracji. Brak wejściowego route_start przy pierwszej generacji oznacza, że samo on_route=false nie rozstrzyga ryzyka. Dowody detail.log, joins.png oraz reverse_obstacles.json.
