# Recenzja scaleń s25b

Zakres `97c36fae0..f968ed9083a96a4a0546b0e4ef4b90dddf0bd761` obejmuje 33 scalenia i 586 zmienionych ścieżek. Punktem odniesienia jest poprzednia recenzja s25. Numery linii odnoszą się do przypiętej migawki. Wynik: **2 ważne i 2 drobne**.

## Ważne

### 1. Osadzenie na siatce 1 m traci kontakt po zmianie LOD terenu

**Miejsca** · `tools/worldgen/streetscape/grounding.py:11`, `tools/worldgen/roads/build_world.py:1125`, `:1162`, `tools/worldgen/terrain_mesh/chunks.py:33`, `tools/worldgen/streetscape/barn_yards.py:165`, `game/Assets/_Project/World/Import/RegionImporter.cs:736`, `WorldSceneBuilder.cs:350`, `:357`, `InstanceImporter.cs:416` · `86f3d87b9`, `222b3475c`.

**Dowód.** Produkcyjne `reseat` i karta z `emit_cards` dostały tę samą siatkę testową z wyniesieniem przy masce drogi. Wysokość instancji po osadzeniu i siatka 1 m mają **100,60 m**, a obie siatki po filtracji LOD 2 i 4 m mają **100,00 m**. Po uwzględnieniu zagłębienia o 0,15 m z importera punkt osadzenia drzewa na grubszych LOD jest **0,45 m** nad gruntem. Dolne końce karty chwastów są **0,55 i 0,43 m** nad siatką 2 m, pomimo zagłębienia przewidzianego przez generator. Low i Medium zaczynają od terenu 2 m lub grubszego. W High zestaw zawierający nadal `banks` i `plots` ma także wariant z terenem 2 m. Wpływ na faktyczny kadr i zasięg tego przypadku w danych są **UNVERIFIED**. [Reprodukcja](probe.txt)

**Poprawka.** Sprawdzić eksport wspólnych stóp przy powierzchniach obu LOD. Dobrać zagłębienie lub podstawę, która sięga niższej siatki bez obniżania całej rośliny. Dodać test tego samego XY dla 1/2/4 m oraz pomiar kadrów, które przełączają LOD w obecności kart i pni.

### 2. Rozszerzony eksport KRTG może zapisać zakaz jazdy prosto jako zakaz zawracania

**Miejsca** · `tools/worldgen/navgraph/build_route_graph.py:523–546`, `game/Assets/_Project/Core/Navigation/RouteGraph.cs:499` · `9f3c26707`, dane `be3982788`.

**Dowód.** W grafie testowym jedna dwukierunkowa droga OSM dzieli się w węźle `via` na dwie krawędzie. Produkcyjny parser relacji `no_u_turn`, generator i serializacja KRTG dają **4 zakazy zamiast 2**. Dwie dodatkowe pary zabraniają przejazdu między prostymi ramionami w obu kierunkach. Pętla kombinacji była już w bazie recenzji. Uogólnienie eksportu objęło nią nowe kafle. Na dwóch zapisanych relacjach tego typu, `10524802` i `10524805` na Mickiewicza, nie odtworzyłem dodatkowej blokady. Zachowanie runtime jest **UNVERIFIED** w Unity. [Reprodukcja](probe.txt)

**Poprawka.** Dla `no_u_turn` z tym samym `from_way` i `to_way` rozpoznawać powrót po tej samej krawędzi. Dla rozdzielonych jezdni zachować osobny przypadek, gdy relacja wskazuje różne ways. Testować razem parę blokowaną i dozwoloną po serializacji.

## Drobne

### 3. Remis dojazdów do klepiska zależy od kolejności źródeł

**Miejsca** · `tools/worldgen/streetscape/barn_yards.py:35–44`, `:82–103` · `222b3475c`.

**Dowód.** Dwa dostępne cele po obu stronach osi leżą dokładnie **10,0 m** od końca klepiska. Zmieniłem wyłącznie kolejność celów przekazanych do `plan`. Liczba dojazdów pozostaje **1 → 1**, ale współrzędna E środka pierwszej koleiny zmienia się z **3,281 m na 9,071 m**. W remisie generator używa indeksu STRtree. Występowanie remisu w danych kafli jest **UNVERIFIED**. [Reprodukcja](probe.txt)

**Poprawka.** Oprzeć rozstrzygnięcie remisu na stałym identyfikatorze źródła i geometrii. Dodać test permutacji celów.

### 4. Krótki most z włączonym zwężeniem chodnika przerywa generowanie

**Miejsca** · `tools/worldgen/streetscape/truss_bridge.py:103–115`, `:308–343`, `:461–467` · `d9d40af30`.

**Dowód.** Syntetyczny pomost o długości **6,0 m** z aktywnym `footway_landings` i domyślnym zwężeniem **4,0 m** z każdej strony daje **0 stacji** pasa bocznego. Produkcyjne `_footway` wywołuje `_strip` z pustą tablicą i zgłasza `ValueError`. Dla długości równej podwójnemu zwężeniu pozostaje jedna stacja, a `_strip` zakłada co najmniej dwie. Test dotyczy krótkiej geometrii lub przyszłego przycięcia. Nie stwierdzono awarii obecnego mostu w Tykocinie. [Reprodukcja](probe.txt)

**Poprawka.** Wyznaczać stacje w granicach rzeczywistej długości pomostu, ograniczyć zwężenie na krótkich odcinkach i pomijać pas bez dwóch różnych stacji.

## Weryfikacja i przekazanie

- **152/152 PASS** w zestawie budżetów i regresji uziemienia, mostu, klepisk, podjazdów, kukurydzy, poboczy, drzew, cieni kontaktowych, elewacji i nawigacji. Osobne uruchomienie czterech obowiązkowych plików budżetowych daje **62/62 PASS** i pokrywa się z częścią pierwszego zestawu. [Testy GIS i nawigacji](pytest.txt) · [Budżety](pytest-budzet.txt)
- **164/164 PASS** w dodatkowym zestawie obejmującym przewody WN, szwy, rekwizyty przy jezdni, znaki, materiały, zieleń Dojlid, meble, układ upraw i chodniki. [Testy integracyjne](pytest-integracja.txt)
- Przejrzałem także deduplikację przęseł według klasy napięcia, współdzielone planowanie podpór, parowanie końców dróg na szwach i wznawianie fidelity fali 16. Wcześniejsze zgłoszenia dotyczące prawego przycisku klaksonu, jednopróbkowego `DepthOnly` oraz przerwania sprzątania dalszych kafli mają odpowiednie zmiany w kodzie. `RegionImporter` rozdziela asfalt przez dopasowanie do trójkątów węzła `paved`, a `WorldSceneBuilder` odrzuca kolider propa na `col_asphalt`. C#, HLSL oraz zachowanie fizyki i importu są **UNVERIFIED** w Unity.
- W Tykocinie sprawdziłem współpracę przypisania `lamp_heritage_4m` z promieniem osadzenia i `contact_spec`. Dopasowanie bazuje na prefiksie `lamp_heritage_` w obu ścieżkach. Sprawdziłem również okresy i tier prefilter bruku, maskowanie krawędzi łanu, grupowanie kart i dobór materiałów LoD2 kościoła. Obraz po wszystkich aktualnych scaleniach pozostaje **UNVERIFIED**.
- Obejrzane PNG archiwalne pokazują kadry High clear i overcast z fali 14 oraz porównanie geometrii mostu przed i po. Arkusz osadzenia zawiera archiwalne kadry fali 14 wybrane przez autora poprawki. Dół arkusza Tykocina to podgląd siatek, góra to High z wcześniejszej fali. [Osadzenie](archiwum-osadzenie.png) · [Tykocin](archiwum-tykocin.png)
- Recenzja używała odczytu danych i prób w pamięci. Unity, pełne `build_world`, `far_field`, pomiary klatek i nowy visual-qa zostały pominięte zgodnie z ograniczeniami zadania. Zakres testów był sekwencją zestawów celowanych. Pełny pytest GIS pozostaje **UNVERIFIED**.
- Dla lidera: odtworzyć `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-review-s25b/probe.py`. Po zamknięciu regeneracji sprawdzić osadzenie na przełączeniu LOD w scenie z klepiskami oraz w Tykocinie ocenić styki mostu, bryłę kościoła, bruk i podstawy latarni w High clear i overcast.
