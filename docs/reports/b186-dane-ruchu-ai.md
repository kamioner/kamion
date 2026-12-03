# B-186 — dane dla przyszłego prototypu ruchu AI

Odbiór offline zakończony. D54 i D101 pozostawiają ruch AI po ciężarówce i świecie. Badany przypadek to Ełcka na szwie `dk65-03`–`dk65-04`, z pierwszym połączeniem wewnątrz kafla północnego. Kierunki poniżej oznaczają fizyczny kierunek przejazdu.

## Wycinek lokalny

| Oznaczenie | Kafel i krawędź grafu źródłowego | Węzły zapisanego KRTG v2 |
| --- | --- | --- |
| A | `dk65-03 / w1024956365:2295268357-839431354` | 1 → 0 |
| B | `dk65-04 / w1024956365:2295268357-8974770999` | 2 → 127 |
| C | `dk65-04 / w1024956365:8974770999-8974771003` | 127 → 128 |

Test dopasowuje węzły po współrzędnych względem kotwicy każdego kafla i odczytuje śledzone pliki `*_route.bytes`. Wszystkie trzy krawędzie są dwukierunkowe. Każda ma `lanes=2` ze źródła OSM w grafie wejściowym i puste tablice masek w obu kierunkach w KRTG. Zgodnie z ADR 0150 `edge_lanes` pomija łączną liczbę pasów drogi dwukierunkowej. Maski, gdy są dostępne, podają manewry przypisane do pozycji pasa na danej krawędzi.

Punkty końcowe osi OSM przy szwie mają identyczne E/N **768694,973 / 599295,000 m** (EPSG:2180) i dwa odrębne identyfikatory węzłów granicznych. Portal kontrolnej trasy zapisany w `tile_graph.json` ma kierunek `dk65-03 → dk65-04`, stronę N i `gapM=0.2` m. Odstęp dotyczy punktów trasy kontrolnej według ADR 0235. Sąsiedztwo kafli działa w obie strony. W `route_links.json` jest 0 wpisów należących do tych dwóch kafli. `F_LINK` w KRTG oznacza klasę drogi `*_link` i wynosi 0 na badanych odcinkach.

## Macierz odbioru

Identyfikator luki ma postać `<próba>-<pole>`. `L-N` i `L-S` oznaczają lokalny przejazd na północ i południe, `F-N` i `F-S` odpowiadają syntetycznym `S-N` i `N-S`. Wykluczenie dotyczy konkretnej próby przyszłego prototypu. Wiersze lokalne mówią o badanych wejściach i formatach.

| Pole | L-N | L-S | F-N / F-S ze wszystkimi danymi | Decyzja dla luki |
| --- | --- | --- | --- | --- |
| `DIR` Kierunek pasa | `L-N-DIR`: jazda A/B/C w orientacji zapisu jest dozwolona, rozkład pasów nieustalony. | `L-S-DIR`: jazda C/B/A wstecz jest dozwolona, rozkład pasów nieustalony. | Oś i kierunek pasa wjazdowego `S.N.in` / `N.S.in`. | Wykluczyć zajętość pasa w tym kierunku do uzyskania skierowanej osi pasa. Usunięcia we fixture: `F-N-DIR`, `F-S-DIR`. |
| `CIAG` Ciągłość pasa | `L-N-CIAG`: wspólny węzeł B → C na poziomie drogi, brak następnika pasa i jego geometrii. | `L-S-CIAG`: wspólny węzeł C → B na poziomie drogi, brak następnika pasa i jego geometrii. | Skierowana oś pasa wyjazdowego `N.N.out` / `S.S.out` ze spójnym końcem wjazdu. | Wykluczyć próbę śledzenia zajętości przez podział odcinka lub szew. Usunięcia: `F-N-CIAG`, `F-S-CIAG`. |
| `STOP` Linia zatrzymania | `L-N-STOP`: brak powiązania linii ze skierowanym pasem w badanym wejściu. | `L-S-STOP`: brak powiązania linii ze skierowanym pasem w badanym wejściu. | Poprzeczne odcinki `STOP-S` / `STOP-N`, po 5 m przed szwem w geometrii umownej fixture. | Wykluczyć próbę z wymogiem zatrzymania do uzyskania geometrii oraz przypisania linii i sposobu sterowania do pasa. Usunięcia: `F-N-STOP`, `F-S-STOP`. |
| `LNK` Łącznik przez szew | `L-N-LNK`: istnieje portal kontrolny A → B, brak mapowania pasa na pas. | `L-S-LNK`: istnieje sąsiad od południa i wspólny punkt osi, brak osobnego portalu kontrolnego wstecz i mapowania pasa na pas. | Jawne pary `S.N.in → N.N.out` / `N.S.in → S.S.out`. | Wykluczyć przejazd AI przez szew do uzyskania jawnego skierowanego powiązania. Usunięcia: `F-N-LNK`, `F-S-LNK`. |
| `SAS` Znikający sąsiad | `L-N-SAS`: sąsiedztwo w JSON i stan sceny w streamerze są dostępne, brak kontraktu unieważniania łącznika i zajętości AI. | `L-S-SAS`: te same sygnały dla sąsiada po stronie S, ten sam brak kontraktu. | Sąsiad obecny na początku. Każdy kierunek ma próbę utraty i odzyskania dostępności. | Przy utracie zablokować nowe wjazdy przed szwem i unieważnić odwołania do sąsiada. Wznowienie po `Ready` i ponownej walidacji danych. Usunięcia: `F-N-SAS`, `F-S-SAS`. |

`L-N` i `L-S` nadają się jako przypadki kontrolne grafu drogi i zamknięć szwu. Decyzja o dopuszczeniu ruchu AI na tych danych jest negatywna w obu kierunkach. `F-N` i `F-S` można dopuścić do późniejszego prototypu z kompletnym fixture. Każda z 10 prób z pojedynczym brakiem ma decyzję odmowną przed wjazdem. Zachowanie pojazdu będącego już na szwie podczas odpinania sceny wymaga osobnego kontraktu prototypu.

Generator `roads.markings` tworzy geometrię oznakowania P-12, P-13 i P-14 według rodzaju wlotu. Sam znak na siatce nie daje KRTG referencji do linii ani pasa, którego dotyczy. Stan fizycznego szwu pochodzi z `EdgeClosureRules.SeamReady` i `WorldStreamer.BeginUnload`. Pierwszy wymaga dwóch stanów `Ready` i obecności sąsiada, który nie jest odpinany. Drugi przywraca zamknięcie przed usunięciem geometrii. Wniosek o danych dotyczy wyłącznie badanej próbki, a położenie rzeczywistej linii zatrzymania jest `UNVERIFIED`.

## Weryfikacja i integracja

- `tools/worldgen/navgraph/tests/test_traffic_data_b186.py` — 13 PASS. Jedna próba lokalna, dwie próby kompletnego fixture i po pięć pojedynczych ubytków w obu kierunkach. Fixture jest propozycją kontraktu danych testowych.
- `dotnet test tools/spawn-runner/Tests/Tests.csproj --filter FullyQualifiedName~EdgeClosureRulesTests --nologo` — 38 PASS, w tym stany sąsiada, odpinanie i brak roota.
- Wymagane cztery zestawy pytest GIS — 77 PASS. Pełny pakiet navgraph — 87 PASS, 1 porażka odtwarzalności istniejącego `bialystok-industrial-c_route.bytes`, powtórzona pojedynczo bez ładowania testu B-186.
- Odświeżenie kafli z powodu B-186: lista pusta. Po #12 lider może użyć istniejącego PlayMode `WorldStreamingPlayModeTests.Dk65_03_To_04_RouteAutopilot_LoadsTheNeighbourAdditively` jako kontroli bazowej, potem przejechać ręcznie w drugą stronę. Na szwie sprawdzić w obu kierunkach, że oba kafle są `Ready` przed otwarciem, przy nieobecnym sąsiedzie szew pozostaje zamknięty i zamknięcie wraca przed odpięciem. Render High `clear` i `overcast` z kontekstem odpowiedniego sąsiada dokumentuje tę kontrolę. Próby AI pozostają przyszłą pracą po D101.
