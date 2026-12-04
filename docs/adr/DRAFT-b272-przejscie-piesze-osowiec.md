# B-272 — przejście piesze przez tory w Osowcu

Status roboczy. Odbiór offline przed integracją po buildzie #12.

## Decyzja

ADR 0217 pomija węzły `railway=crossing` podczas planowania przejazdów drogowych. Przejście piesze wymaga też osi dojścia i szerokości. Jeden jawny wpis `rail_pedestrian_crossing` w `overrides.yaml` wskazuje oś w EPSG:2180, szerokość oraz węzły OSM. Sam tag nadal nie wystarcza do emisji siatki. Pierwszym przejściem jest droga piesza w339432158 w Osowcu na `dk65-grajewo-07`, z węzłami 3466222943 i 3466222944 na dwóch czynnych torach.

Generator dopasowuje płyty do modelu główek szyn LoD0 i korzysta z istniejącej warstwy oraz materiału `rail_crossing`. Po obu stronach toru płyty schodzą do wysokości wygenerowanej nawierzchni w miejscu styku lub do terenu po konformacji, gdy brakuje siatki utwardzenia. Wartości robocze to 3,0 m szerokości, 15 mm poniżej główki, 70 mm żłobka po stronie prześwitu i 5 mm odstępu po zewnętrznej stronie główki. Północne dojście wydłużono ok. 2,7 m w granicach widocznego utwardzenia. Płyty i boczne ścianki stanowią siatkę wizualną. Mechanizm przejazdów drogowych nadal obsługuje swoje płyty, znaki i urządzenia.

Generator odrzuca m.in. nieaktualne węzły, kolizję obrysu z jezdnią, wyjście poza kafel oraz niezgodną liczbę szyn. Wynik i liczba próbek dopasowanych do utwardzenia trafiają do `rail.json`. Do odbioru po pełnym imporcie należy obejrzeć styki obu wejść, szczeliny szyn i przełączenie High/Low. Niniejsza geometria nie rozstrzyga dostępności przejścia ani projektu zabezpieczeń kolejowych.

Źródła lokalne to migawka `osm-geofabrik-podlaskie` (© OpenStreetMap contributors, ODbL) oraz arkusz GUGiK `N-34-94-C-b-1-4` (ortofoto RGB 0,25 m i NMT 1 m z 2024 r., manifesty `wave-offline-orto-dk65-grajewo-07` i `wave-offline-nmt-dk65-grajewo-07`).
