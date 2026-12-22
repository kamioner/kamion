# WYNIKI — mistral-potwierdz-mapa-s25 (potwierdzenie ustaleń Groka: kafle i generator)

Data: 2026-12-22 ~13:20–14:30 UTC. Tylko odczyt: żadnych zmian kodu/danych, bez Unity, bez build_world.
Weryfikacja przeciw **main @ 731fad767e** (worktree HEAD 7957d6f9cf różni się od main tylko 4 plikami testów Q10 — wszystkie sprawdzane pliki identyczne z main).

## Wejście i zakres
- Pliki: `artifacts/grok-zk-{00,02,04,05,06,07,08}-s25`, `grok-zp-{00,01,06,08}-s25`, `grok-zw-{00,01,03,06,07}-s25` → `USTALENIA.tsv`. Zk-05, zk-08, zp-08 mają tylko nagłówek (0 ustaleń).
- Wierszy P1/P2 do weryfikacji: **59** (zk 19, zp 25, zw 15). Pełna tabela: `potwierdzone.tsv` (60 linii z nagłówkiem).

## Werdykty
| Werdykt | liczba |
|---|---|
| POTWIERDZONE | 59 |
| FAŁSZYWE | 0 |
| JUŻ NAPRAWIONE | 0 |
| UNVERIFIED (sam werdykt) | 0 |

- Żaden flagowany kafel nie był ruszany dziś (`git log --since 2026-12-22 -- Data/Regions/<kafel>` puste dla wszystkich 22 kafli) — nic nie zostało naprawione dziś po stronie danych.
- Dwa commity dziś są powiązane: `121e194368` (09:26) dodał `experimentalKtl` do nagłówka builda w `BuildCommands.cs:212` — to **wprowadziło** rozjazd z `check-build-scenes.py` (GR-I, nie naprawione); `21f5e0663c` (06:01) zmienił `audit-petla-s25.py` (aliases, effective_graph), ale własny DiGraph dalej last-wins (GR-H) i `via="nNone"` dalej nie działa (GR-J).
- Częściowo UNVERIFIED (z opisu samego ustalenia, zachowane w kolumnie uwagi): stan OSM po dacie PBF (zk-00 r4), słyszalna różnica banku audio (zw-03 r2), obecność klipu FAIL w banku (zw-03 r3), wartość szurania solo na śladzie (zw-06 r2), oznakowanie w terenie (zk-02 r8).

## 5 czynnych ofert (do rankingu)
`cargo_trips.authored.json`: `surveyAccepted=true` = 5 ofert: **dw669-palety, jezewo-materialy, jezewo-powrot, etap2-tam, etap2-powrot** (`NavTrip.DeliveryAvailable`, NavTrip.cs:71-77). Kafle ofert: dw669-*, s8-01..12, dw671-jezewo-01..03, bialystok-industrial-c/maczka/**kleeberga**/knyszynska/porosly, dk8-s8-jeroniki, dk65-01, tykocin, dw678-01..06.
Z flagowanych tylko **bialystok-kleeberga** (zk-04 r2, r3) i **s8-12** (zw-00 r4) leżą na tych ofertach → rangi 1–3. dw671-tykocin-03 jest w d67-full, ale poza ofertami (ranga 4).

## Potwierdzone uszeregowane (ranga = kolejność napraw; najpierw to, co gracz zobaczy na 5 czynnych ofertach)
| ranga | ustalenie | co zweryfikowano w main | grupa | najmniejsza naprawa → plik |
|---|---|---|---|---|
| 1 | zk-04 r2 (P1) — Pileckiego w308701554: znaki B-33_40 z węzłów stoją (QA placed=2), krawędzie ms=50/default | 4 krawędzie w308701554 ms=50 src=default | GR-B | maxspeed=40 między węzłami 3144095647/3144095882 przy rebuildzie → tools/worldgen/roadgraph.py (build) + rebuild bialystok-kleeberga |
| 2 | zk-04 r3 (P1) — 13 living_street w kleeberga ms=50 zamiast 20 | każda krawędź ms=50/default; inne 2 living_street kafla mają ms=20/osm; D-40 count=0 | GR-A | `edge_attrs`: living_street bez tagu → maxspeed=20 src=derived + D-40 → tools/worldgen/roadgraph.py:192 (+ streetscape/furniture.py), rebuild kafli |
| 3 | zw-00 r4 (P2) — audyt pętli nie widzi zakazów via-way na s8-12 | 4 relacje via_node=None, via_is_way=True; kod `via = "n" + str(r["via_node"])` → "nNone" | GR-J | dopasować sekwencję from_way/via_ways/to_way, exit≠0 przy trafieniu → scripts/audit-petla-s25.py:148-151 |
| 4 | zw-00 r2 (P1) — audyt pętli #12 jedzie serwisówką 124 m zamiast DW671 46 m w dw671-tykocin-03 | obie krawędzie potwierdzone (46.025 secondary / 124.445 service, obie oneway=no); route_start ma DW671; `g.add_edge` last-wins | GR-H | zostawiać krótszą krawędź jak roadgraph.to_digraph (ADR 0303) → scripts/audit-petla-s25.py:76-83 |
| 5 | zw-03 r2/r3 (P1) — el_regen03 off-by-one; el_fx zapisuje FAIL-WAV i wychodzi 0 | `range(0, max(1, len(lv)-n-1))`; write() przed check(), brak sys.exit | GR-M/GR-N | zakres do len(lv)-n włącznie → tools/audio/el_regen03.py:69; exit 1 przy FAIL → tools/audio/el_fx.py:431 |
| 5 | zw-03 r4 (P2) — el_prepare gubi klucze promptów REGEN-02 | kopiuje tylko dokładny source_prompt_id | GR-O | kopiować też klucze z prefiksem + " REGEN-02" → tools/audio/el_prepare.py:392-394 |
| 6 | zw-06 r3, zw-07 r2/r3/r4/r5/r6 (P2) — eksport/kontrola trucka (CAB_Glass prefix, AO 2048 vs 4096, bumper_y=1.522, materials.clear(), cichy skip AO, flagi keep) | każda linia potwierdzona w main (cytaty w TSV); FBX/textury idą do game/Assets/_Generated/Truck | GR-Q/R/S/T/U/V | po kolei: CAB_Glass_Windows+samples>0+exit≠0 → exterior/a6_export.py:2404; ao_coverage_4096 → ao_preview.py:21; bumper_y z face_y → scene.py:733; save/restore material_index → fit_render.py:79-85; exit≠0 przy skip → ao_cloth_block.py:39-58; wymagać niepustych plików per flaga → interior/a6_export.py:1475-1486 |
| 7 | zw-06 r2 (P2) — skaner solo bierze alpha tylko z kół "rear", gra bierze wszystkie koła ciągnika | TruckAudioController.cs:709-714 Accumulate(m.Wheels), solo alphaTractor | GR-P | max |alpha| ze wszystkich kół ciągnika → tools/audio/tyre_slip_scan.py:155-159 |
| 8 | zw-00 r3 (P1) — check-build-scenes odrzuca NOWY nagłówek builda (experimentalKtl od dziś) | BuildCommands.cs:212 vs regex :55-58 | GR-I | dopuścić opcjonalne experimentalKtl w WINDOWS_BUILD_HEADER + test → scripts/check-build-scenes.py |
| 9 | zw-01 r2/r3 — kamery audytu na stałej wysokości regionu C; gate3_evidence cicho pomija zły JSON | gate3-segment.py:87 stałe 120.0+...; `except Exception: continue` | GR-K/GR-L | czytać terrain.json → scripts/map-audit-cameras.py; warnings+FAIL → scripts/gate3_evidence.py:101-103 |
| 10 | zk-00 r2/r3/r4/r6, zk-02 r2/r3/r4/r7/r8, zk-06 r2/r3/r4, zk-07 r2 — kafle Białegostoku (candidate, poza d67, NIE na ofertach) | wszystkie krawędzie/QA odtworzone (ms=50/default living_street ×8 grupowo, B-33 z węzłów, hgv=0 krawędzi, alternating, B-33_30 w środku łańcucha) | GR-A/B/C/D/G | roadgraph.py (GR-A/C/D), propagacja tagów węzła (GR-B), furniture.py (GR-G) + rebuild kafli |
| 11 | zk-00 r5, zk-02 r5/r6/r9 — budynki na jezdni (kafle candidate) | pomiary odtworzone: 1.930 / 0.765 / 2.025 / 2.268 m < half-width | GR-E | clip/oddsunięcie obrysów od korytarza przy generacji → tools/worldgen/buildings.py |
| 12 | zp-00 r2..r12, zp-01 r2..r7, zp-06 r2..r9 — kafle podlaskie (poza region_catalog, nie w buildzie) | grafy bez dróg BDOT (GR-F: 5 ustaleń); 20 budynków nachodzących na pas (pomiary odtworzone, wszystkie < half-width, np. 0.110 m na w97514459, 0.149 m na w965569466) | GR-F/GR-E | merge osi BDOT do grafu → tools/worldgen/podlasie_gaps.py / extend_prg_bdot.py + rebuild; GR-E jak wyżej |

## Grupy przyczyn (łączenie ustaleń o tej samej przyczynie)
- **GR-A** (8 ustaleń): `roadgraph.py:192` daje `maxspeed=50 default` dla living_street bez tagu; `built_up.legal_speed` ma 20, ale roadgraph tego nie używa. → 1 fix w `tools/worldgen/roadgraph.py` + rebuild kafli + D-40 w `furniture.py`.
- **GR-B** (4 ustalenia): tagi węzłów OSM (traffic_sign/maxspeed, hgv=no) nie propagowane na krawędzie. → propagacja w build roadgraph + rebuild.
- **GR-C** (1): maxspeed:backward z way nie dochodzi do grafu; gra czyta tylko `maxspeed_kmh` (RegionImporter.cs:176). → ingest/override + osobno GPS kierunkowy.
- **GR-D** (1): `oneway=alternating` odrzucone w edge_attrs. → case w roadgraph.py:153-162.
- **GR-E** (24 ustalenia): budynki (BDOT/OSM) nie clippowane do korytarza drogi — nachodzą na pas. Pomiary własne odtwarzają wszystkie liczby z dowodów (np. 1.930, 0.765, 0.110, 0.149 m). → 1 fix w `tools/worldgen/buildings.py` (lub etap szerokości pasa).
- **GR-F** (5 ustaleń): osie BDOT bez odpowiednika w OSM nie wchodzą do grafu (podlaskie). → merge BDOT w `podlasie_gaps.py`/`extend_prg_bdot.py` + rebuild.
- **GR-G** (1): `furniture.py` speed_signs próbkuje 30 m od końca łańcucha i pomija v=50 — limit 30 w środku łańcucha (w1527541346) nie dostaje B-33. → reguła znaków w `streetscape/furniture.py`.
- **GR-H..GR-V** (15 ustaleń zw): pojedyncze fixy w skryptach/narzędziach — patrz tabela (każdy wiersz ma plik naprawy).

## Używalność w grze (sprawdzone)
- Kafle w buildzie = `region_catalog.json` regions (81; default build) / d67 / d67-full. Z flagowanych kafli w buildzie: **bialystok-kleeberga** (d67), s8-12, dw671-tykocin-03 (d67-full). Kafle `candidate` (antoniuk, bacieczki-*, dojlidy-*, pieczurki, starosielce-klepacze) i wszystkie podlaskie są poza katalogiem — dane w repo, ale nie w aktualnym buildzie.
- Audio: WAV-e z `tools/audio/el_*` są w `game/Assets/_Project/Audio/ElevenLabs/Clips` → GR-M/GR-N dotyczą dźwięku w grze.
- Truck: FBX/tekstury z `tools/blender/truck` są importowane do `game/Assets/_Generated/Truck` → GR-Q/R/U/V dotyczą wyglądu kabiny w grze.
- Skrypty `scripts/*` to bramki QA/wydania, nie kod gracza.

## Czego nie zrobiłem
- Bez zmian kodu i danych (zadanie tylko odczyt) — żadna naprawa nie została wdrożona.
- Nie uruchamiałem Unity/build_world/testów budżetowych (zakazane w tym zadaniu); weryfikacja czysto statyczna (git show main, pomiary geometrii na danych kafli).
- Nie weryfikowałem online stanu OSM (zakaz Google; OSM przez API poza zakresem) — podlega UNVERIFIED tam, gdzie ustalenie samo to oznacza.
- Nie przeglądałem PNG (brak wizualnej części zadania).

## Następny krok dla lidera
1. Zlecić fix GR-I (bramka check-build-scenes vs nagłówek z experimentalKtl — psuje odbiór builda od dziś 09:26) — 1 linia regex + test.
2. Zlecić GR-A + GR-B w `tools/worldgen/roadgraph.py` i rebuild kafli: najpierw **bialystok-kleeberga** (na 5 ofertach), potem pozostałe candidate; osobno GR-G (B-33 w środku łańcucha) i GR-D (alternating).
3. Zlecić GR-E (buildings clip do korytarza) i GR-F (merge osi BDOT) dla podlaskiego przed rejestracją kafli w katalogu.
4. Poprawki narzędziowe GR-H/GR-J (audit-petla), GR-K/GR-L (audyt kamer/gate3), GR-M..GR-V (audio/blender) — małe, pojedyncze pliki, patrz `potwierdzone.tsv` kolumna `plik_naprawy`.

## Pliki raportu
- `artifacts/mistral-potwierdz-mapa-s25/potwierdzone.tsv` — 59 wierszy, werdykt + cytat z main + ranga + grupa + naprawa + plik.
- `artifacts/mistral-potwierdz-mapa-s25/ustalenia-src/` — kopie wejściowych USTALENIA.tsv; `ustalenia-rows/` — wiersze rozwinięte; `gen_tsv.py` — generator tabeli.
- Skopiowane też do `C:\Users\matma\Documents\Claude\kamion\artifacts\mistral-potwierdz-mapa-s25\`.
