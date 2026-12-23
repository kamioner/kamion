# ADR 1078 — Nawigacja: jazda prosto po tej samej drodze nie jest manewrem „lekko” (Slight)

Status: do odbioru przez lidera, 2026-12-06, zadanie `mistral-gps-lekko-lewo-s25`. Powiązane: ADR 0150 (GPS/minimapa),
ADR 0168 (polityka zjazdów z ronda), raport `artifacts/helium-strzalki-pasow-s25/WYNIKI.md` (P1-N2).

## Problem (potwierdzony na danych)

`RoutePlanner.BuildManeuvers` przy kącie skrętu `at < 25°` emitował `SlightLeft/SlightRight`, gdy najprostsza inna
opcja była bliżej niż `at + 20°` (`straightestOther <= at + 20°` → „fork: keep right/left"). Na prostej drodze
z płytkim zjazdem obok (np. `trunk_link` odchodzący pod 10–18°) trasa sama ma kąt ~0°, więc GPS wołał
„lekko w lewo” przy jeździe na wprost. Zmierzone na 5 zaakceptowanych ofertach (6 tras, 648 kroków):
**49 manewrów Slight, z czego 41 ma |kąt| < 10°** — wszystkie z tą samą drogą po obu stronach węzła
(ta sama nazwa ulicy albo obie bez nazwy, ta sama klasa). Przykład referencyjny: 4 skrzyżowania ul. Maczka
(`bialystok-maczka`, węzły końcowe krawędzi `w257357743:2629158252-2357583392`, `w257355873:1889474201-2357579520`,
`w257357907:5837318149-2357570527`, `w606396474:282520087-1847317032`): skręt trasy -0,18..-0,56°,
`straightestOther` 10,5–17,9°, `SlightLeft`, ikona w `NavDraw` zaciskana do -30°.

## Decyzja

W `BuildManeuvers`, gdy `at < 25°`:

1. bez zmian: `straightestOther > at + 20°` → „the obvious way on” (brak manewru);
2. **nowe:** `at < StraightOnSameRoadDeg (10°) && SameRoad(g, ep, ec)` → brak manewru — jazda prosto po tej samej
   drodze to prosto, niezależnie od płytkiego zjazdu obok;
3. inaczej: bez zmian `SlightRight/SlightLeft` — rozwidlenie: trzymaj strony.

`SameRoad(eIn, eOut)`: krawędź wyjściowa nie jest linkiem (`FlagLink`) ORAZ albo obie krawędzie mają tę samą
niepustą nazwę, albo (drogi bez nazwy) tę samą klasę.

**Uzasadnienie progu 10° (WORKING_VALUE):** zmierzone na trasach ofert — fałszywe Slight mają |kąt| ≤ 6,5°
(przy tej samej nazwie), prawdziwe rozwidlenia ≥ 13° (s8-11: 13,3° i 15,5°). 10° leży w luce między nimi.
Zjazd na *inną* drogę (zmiana nazwy, link) ogłaszamy nadal — także płytki (dw669-wiadukt: 4,0°
Paderewskiego → droga bez nazwy zostaje).

## Skutki zmierzone (dump manewrów 5 ofert przed/po, `artifacts/mistral-gps-lekko-lewo-s25/maneuvers_przed.json`
vs `maneuvers_po.json`)

- Manewry: **139 → 101**; usunięte **38**, wszystkie `Slight*` z |kąt| ≤ 6,5° na tej samej drodze
  (w tym 4× `SlightLeft` na ul. Maczka); dodane 0, zmienione 0. Zachowane m.in.: s8-11 `SlightRight` 13,3°/15,5°,
  `etap2-powrot` dw669-wiadukt `SlightRight` 19,8° (Wiadukt → Paderewskiego), `jezewo-powrot`
  bialystok-industrial-c `SlightRight` 14,9° (Andersa → bez nazwy), `dw669-palety` dw669-wiadukt
  `SlightRight` 4,0° (zmiana nazwy = prawdziwy zjazd).
- `golden_routes.json` (bialystok-industrial-c): ręcznie usunięte 7 fałszywych wpisów `SlightRight`
  (G05/G24/G29: 6,3° na al. Tysiąclecia; G25/G26/G27/G36: 0,4° na al. Andersa) — diff wyłącznie usunięcia.
  Pełny re-record odrzucony: sam wprowadza pre-existing drift `costS` (do ~1 s) na 31/36 trasach, niezwiązany
  z tą zmianą (sprawdzone re-recordem spod kodu przed fixem).
- Długości i koszty tras ofert **bez zmian** (fix działa po A*, w `BuildManeuvers`).

## Testy

`tools/nav-runner/Tests/NavLekkoLewoS25Tests.cs` (12 testów, zielone): reguła na grafie syntetycznym
(prosta + płytki zjazd → brak manewru; rozwidlenie ±15/18° → Slight ze stroną; płytki zjazd na inną
nazwaną drogę → Slight zostaje; droga bez nazwy: kontynuacja → brak, link → zostaje); 4 węzły ul. Maczka
 na prawdziwym grafie `bialystok-maczka` (przejazd przez węzeł, brak manewru przy nim); pełne trasy
 5 zaakceptowanych ofert (dump + inwarianty: żaden Slight < 10° na tej samej drodze, Maczka czyste,
 prawdziwe rozwidlenia zachowane). Pełny nav-runner: **231/232** — jedyny failure
 `NavTruckLimitsTests.Parse_V1AndV2_BackwardCompatible` jest pre-existing (identyczny na main; zależy od
 runtime'u .NET 10: `EndOfStreamException` zamiast `FormatException`), niezwiązany z tą zmianą.
`controls-runner`: 25/25. Testy budżetowe GIS uruchomione osobno (patrz WYNIKI.md).

## Co NIE jest w tej zmianie (świadomie)

- `NavDraw.ManeuverIcon` nadal zaciska ikonę Slight do 30–45° — po fixie fałszywe Slight znikają, więc objaw
  z ul. Maczka (strzałka -30° na prostej) znika razem z manewrem; prawdziwe Slight (≥10° lub zjazd) trzymają
  przesadzoną ikonę ze względu na czytelność. UNVERIFIED wizualnie (brak Unity w zadaniu).
- Rozjazd `LaneGuidance.ClassBit` (25–60°) vs `RoutePath.Classify` (45°) i puste sloty `turn:lanes` w OSM
  (raport helium P0-N1 / P1-O1) — osobne zadania, tu nie ruszane.
