# DRAFT B-018 — Świerk ogrodowy z konarami

Status: propozycja, 2026-12-02. Numer po odbiorze lidera. Powiązane ADR 0124, 0132, 0163, 0170, 0187, 0308.

Problem udokumentowano w recenzji 0170 na kamerach G7. Trzy przecinające się karty ogrodowego świerka odsłaniały wspólną oś, prostą krawędź dolną i długi odcinek pnia. ADR 0308 dotyczył innego modelu świerka, stosowanego w drzewostanach.

W High generator stosuje przestrzenny wariant przy jezdni. Do jego wyboru używa odległości poziomej pnia od obrysu jezdni, maksymalnie 4 m plus 110% nominalnego promienia korony. Dzięki temu przestrzenny wariant jest gotowy przed dojazdem kamery. Dalsze ogrody używają lekkiej sylwetki. Podczas jazdy nie ma dodatkowego przełączenia przy 4 m. Dla drzew z G7 istniejący filtr grup zachowuje lekką sylwetkę, jeśli konary przekroczyłyby granice grupy. Bufor wymodelowano dla dróg. Osobną kontrolę przy swobodnej kamerze poza jezdnią należy wykonać w Unity.

Konary są zwężone i osadzone w pniu na różnej wysokości. Każdy niesie załamaną płaszczyznę igieł i ukośny odrost. Dolne końce schodzą do gruntu. Low, Medium i daleki High używają lekkiej siatki ze spódnicą o poszarpanej alfie i mocniejszym przyciemnieniem osi. Proporcje i barwa to `WORKING_VALUE`.

Obie wersje używają istniejącego atlasu i materiału `plot_kit`. Nowe UV dotyczą dwóch pól świerka. Kafle z wyeksportowanym wcześniej GLB czytają własne, osadzone tekstury, więc migracja odbywa się wraz z ich przebudową. Kanały i wymiary atlasu oraz UV pozostałych roślin i płotów zachowano.

Dowody rundy 1 w `artifacts/codex-b018-spruce-s25/`.

## Runda 2

Lider odrzucił pokrój rundy 1. Przy 7,5 m szerokie odrosty zlewały się w nieregularne kępy i zacierały piętra. Nowa korona ma zwężający się obrys świerka pospolitego. W High okółki mają projektowy rozstaw około 0,5 m. Obrót między nimi i drobny rozrzut położenia pędów różnicują kontur. Konar lekko się wznosi przy pniu, a za załamaniem opada. Osobne krótkie karty wypełniają środek, dolne końce schodzą tuż nad grunt, a przewodnik zamyka stożek. Rozstaw, zasięg korony i odcienie to `WORKING_VALUE`.

Wariant bliski High mieści się w 392 trójkątach. Generator ogranicza liczbę kart na okółek wraz ze wzrostem liczby okółków. Low, Medium i dalszy High używają pięciu zachodzących na siebie pasm korony (20 trójkątów). Każde pasmo ma dwie krótkie karty. Kolejne pasma obracają i przesuwają osie kart. Alfa wycina piętra na obrzeżu i nieregularny dół. Każdy wariant używa tego samego materiału `plot_kit`. Wypieczono ponownie dwa istniejące pola świerka.

Porównanie main, rundy 1 i rundy 2 używa tego samego drzewa o wysokości 6 m, kamer 3 / 3,8 / 7,5 / 20 m, High i Low oraz presetów clear i overcast. Dowody i komendy odtworzenia w `artifacts/codex-b018-spruce2-s25/WYNIKI.md`. Lider regeneruje kafle według listy kandydatów `kafle-redo.csv` z rundy 1, wykonuje import Win64 i sprawdza `g7_p03_a`, `g7_p11_a`, `g7_p07_b` w produkcyjnym WorldC.

## Runda 3

Lider zaakceptował stożek, ostry wierzchołek i opadające okółki rundy 2. Prześwity między nimi z 7,5 i 20 m wymagały gęstszej okrywy. W High krótkie pędy drugiego rzędu są rozdzielone po wszystkich okółkach. Szersze karty mają kryjący podszyt igliwia pod rysunkiem pojedynczych igieł. Trzy nachylone karty z ciemną teksturą korony przykrywają pień z trzech stron za konarami. Wariant lekkiej korony ma większe pokrycie alfy między piętrami i większą zakładkę pasm.

Limity pozostają 392 trójkąty dla bliskiego High i 20 dla wariantu lekkiego. Dwa pola świerka w atlasie nadal obsługuje wspólny materiał `plot_kit`. Proporcje i odcienie to `WORKING_VALUE`. Dowody porównania main / runda 2 / runda 3 w `artifacts/codex-b018-spruce3-s25/WYNIKI.md`.

## Budżet produkcyjnego kafla C po redo2

Bliski wariant High ma budżet 270 trójkątów na drzewo (`WORKING_VALUE`). Każdy okółek zachowuje krótką kartę igliwia, a dodatkowy odrost przypada najwyżej raz na konar. Generator zachowuje wysokość i rozstaw okółków, opadające końce konarów, trzy karty zacienionego wnętrza i przewodnik. Kwalifikacja przy jezdni i lekki wariant 20 trójkątów zachowują reguły rundy 3.

W eksporcie `bialystok-industrial-c` względem redo2 karty gałązek świerków zajmują 20 736 zamiast 30 618 trójkątów. W `stretch_04` High cały zysk 9 882 trójkątów pochodzi z warstwy `plots`. Estymata spadła z 2 007 182 do 1 997 300 przy limicie 2 000 000. Podglądy offline High w obu pogodach pokazują rzadsze odrosty z bliska. Kontrola widoku z kabiny po imporcie pozostaje do odbioru. Pomiary, podglądy i inwentarz eksportu są w `artifacts/codex-c-budget-s25/WYNIKI.md`.
