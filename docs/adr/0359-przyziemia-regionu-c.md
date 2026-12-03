# ADR 0359 — dopasowanie terenu do przyziemi regionu C

Status: proponowany, 2026-12-03. B-035, runda 2. Powiązane ADR 0012, 0185, 0196, 0238 i 0242.

## Diagnoza

Rzędna posadzki bloków i biur wynika z mediany próbek NMT na obrysie oraz wysokości cokołu. Na skarpie grunt po wyższej stronie często przecina tę płaszczyznę. Stary clamp pod obrysem ograniczał wynik conform do wygładzonego NMT. Na surowym NMT pomiar rundy 1 daje 15 zakopanych parterów z 161. Zapisany conform obniża liczbę do 11. Liczba budynków z przesłoniętym otworem spada na tym samym etapie z 64 do 49.

## Decyzja

Dla regionu C generator zbiera rzędne posadzek bloków i biur oraz odcinki progów faktycznie wyrysowanych otworów LOD0. Po conform dróg i placów obniża wolny teren pod obrysem i przy progach. Nie zmienia rzędnych brył ani pionowego układu elewacji.

- Pełne dopasowanie sięga 1,5 m od obrysu lub odcinka progu. Ten pas obejmuje sąsiadujące węzły siatki 1 m potrzebne do interpolacji na ścianie. Dalej korekta wygasa w pasie szerokości 3 m.
- Docelowa rzędna to posadzka lub próg minus 0,05 m, ograniczona od dołu przez stopę ściany. Limit cięcia wynosi 3 m dla obrysu oraz 0,8 m dla pojedynczego otworu. Parametry mają status WORKING_VALUE.
- Węzły nawierzchni, obiektów inżynierskich i brzegu kafla są chronione. Korekta korzysta z istniejącej siatki terenu. Każda propozycja wycina z wejściowego poziomu gruntu, a przy nakładaniu obowiązuje niższy wynik.

## Odbiór

Pomiar offline względem zapisanego conform daje 11 → 0 zakopanych parterów i 49 → 13 budynków z zasłoniętym otworem przy progu 0,10 m. Najgłębsze pozostałe otwory wymagają rozpoznania układu hal i placów. Kontrola po imporcie obejmuje uproszczone pasma terenu Unity według ADR 0012, krawędzie nawierzchni i budżet pełnej klatki w High. Kafel do redo to `bialystok-industrial-c`.
