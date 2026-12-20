# ADR 1061 — kafel `s8-zambrow-15`: S8 Jeżewo – Zambrów, odcinek 15 (etap 8)

Status: Proposed (do odbioru przez lidera; gałąź `tile-s8-zambrow-15-s25`), 2026-12-20.
Powiązane: plan `Data/Plans/d67-etap8/PLAN.md`, ADR 0203 (siatka 2048 m), ADR 0166 (potok regionu ≠ C), ADR 0209 (pin NMT), ADR 0960 (luki NMT / PRG).

## Kontekst
Kafel `s8-zambrow-15` należy do etapu 8 (`d67-etap8`, łańcuch S8 Jeżewo – Zambrów), komórka (−24, −7) siatki ADR 0203.
Zależność kolejki: `s8-zambrow-14` (północny szew N = 582 911). Sąsiad zachodni: `s8-zambrow-16` (E = 727 819).
Kafel ma status `definition_only` do czasu odbioru; rejestr nie zawiera flag `rail` ani `water`.

## Decyzja i wykonanie
1. **Geometria i układ.** EPSG:2180 bbox `[727819, 580863, 729867, 582911]` (2048 × 2048 m), kotwica `(728843.0, 581887.0, 154.51)` m (PL-EVRF2007-NH, EPSG:9651). Powiat rdzenia: `2014` (powiat zambrowski); w `far_field` / cache obecny także `2013` (powiat wysokomazowiecki).
2. **Izolowany staging offline.** Junctiony `Data/raw/{gugik,osm,derived}` odpięte bez usuwania danych `main`. Skopiowano 15 plików z cache tylko do odczytu `F:\kamion-archiwum\cache-prep\s8-zambrow-15` (4 × NMT 1 m 2025-05-01, 4 × ORTO RGB 0,25 m 2024-05-27, BDOT10k/LoD1 2024/LoD2 2017 dla 2013 i 2014, OSM `podlaskie-261108.osm.pbf`); 15/15 SHA-256 i rozmiarów zgodnych z manifestami w `Data/SourceManifests/`. Skopiowano kesz OSM `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl` (101 898 964 B). Bez `sources.authored.json` (brak pinu NMT — wszystkie arkusze serii 2025-05-01).
3. **Styki roczników NMT i zakres OSM.**
   - `s8-zambrow-14` (`1-1..1-4`), `s8-zambrow-15` (`1-1..1-4`) i `s8-zambrow-16` (`1-1, 1-3` współdzielone) używają tej samej serii NMT `2025-05-01`. Brak styków rocznikowych.
   - Kafel WGS84: `lon 22.39976..22.43172, lat 53.04364..53.06290`; bufor ±4200 m: `lon 22.33429..22.49736, lat 53.00412..53.10238` — w całości wewnątrz `BBOX_WGS84 = (22.19, 52.96, 23.65, 53.66)`.
   - Surowych plików `heightmap_2049.r16` dla `14` i `16` nie ma w `main` (nie porównano całej krawędzi 2049 próbek); na wszystkich 11 węzłach dróg przecinających szwy `z_terrain` jest identyczne (Δ = 0,00 m).
4. **Build danych i świata** (przez `wgpy.cmd`, `build_world` w slocie `heavy`):
   - `ingest.py` zwrócił oczekiwany komunikat `accepted offline index` (rc 1).
   - `build_region.py --region s8-zambrow-15 --offline-index` (60 s, rc 0): 20 węzłów, 14 krawędzi, 52 budynki (51 `bdot10k_storeys`, 1 `default`). NMT: min 132,37 / śr. 149,659 / max 159,90 m, `missing_samples=0`. Orto: 8192 × 8192 px, `missing_pixels=0`.
   - `build_world.py --region s8-zambrow-15 --context --refresh-restrictions` (965,3 s, rc 0): 64 GLB (**356 MiB High**, **102 MiB Low**), `far_field` 79 049 tris High / 8 906 tris Low, 54 086 m² nawierzchni, 191 latarni (`lamp_9m` 21, `lamp_old_steel_8m` 170), bariery `median` 994 m / `embankment` 953 m (spadek max 5,81 m), ekran akustyczny OSM `solid` 142 m, `road clearance` `violations_after: 0`.
   - `scripts/export-route.py --region s8-zambrow-15` (rc 0): 241 punktów, **481 m** (`route_start.json`).
   - `--check-route`: `s8-zambrow-15: trasa OK (2 węzłów)`.

## Szwy, HGV, mosty i budowa
- **Szew N (`s8-zambrow-14` ↔ `s8-zambrow-15`, N = 582 911,0):** 5/5 dróg zgodnych (te same `osm_way`, punkty przecięcia, kąty, klasy, pasy, kierunek i `z_terrain` Δ = 0,00 m):
  - `w1195195093` service (2 pasy, `oneway=no`): `(728132.459, 582911.0)`, 48,47°, z = 143,73 m
  - `w451776578` motorway (S8 tam, 2 pasy, `oneway=yes`): `(728183.550, 582911.0)`, 48,34°, z = 149,72 m (zgodnie z planem)
  - `w451776571` motorway (S8 powrót, 2 pasy, `oneway=yes`): `(728212.132, 582911.0)`, 48,27°, z = 149,75 m (zgodnie z planem)
  - `w223595148` tertiary (2 pasy, `oneway=no`): `(728275.103, 582911.0)`, 50,10°, z = 143,77 m
  - `w1349805350` unclassified (2 pasy, `oneway=no`): `(728651.940, 582911.0)`, 33,49°, z = 146,74 m
- **Szew W (`s8-zambrow-15` ↔ `s8-zambrow-16`, E = 727 819,0):** 6/6 dróg zgodnych (Δz = 0,00 m):
  - `w317716678` residential (2 pasy, `oneway=no`): `(727819.0, 581434.007)`, 37,46°, z = 137,39 m
  - `w223595148` tertiary (2 pasy, `oneway=no`): `(727819.0, 582470.623)`, 64,56°, z = 146,67 m
  - `w891489107` motorway_link (1 pas, `oneway=yes`): `(727819.0, 582561.966)`, 59,50°, z = 146,56 m (łącznica wchodzi w S8 w węźle `n2916233713` 15,14 m za krawędzią kafla)
  - `w561339888` motorway (S8 powrót, 2 pasy, `oneway=yes`): `(727819.0, 582571.908)`, 40,03°, z = 146,78 m (zgodnie z planem; `seam_tapers`: własna szer. 10,0 m vs sąsiad 9,5 m → szew 9,75 m)
  - `w451776578` motorway (S8 tam, 2 pasy, `oneway=yes`): `(727819.0, 582597.768)`, 40,30°, z = 146,96 m (zgodnie z planem)
  - `w1195195094` service (2 pasy, `oneway=no`): `(727819.0, 582642.126)`, 32,09°, z = 142,34 m
- **HGV i ograniczenia:** wszystkie 4 odcinki S8 (`w451776571`, `w451776578`, `w561339888`, `w561339890`, łącznie 999,9 m; w tym 316,63 m 3-pasowego `w561339890` z `turn:lanes=||merge_to_left`) mają `toll:hgv=yes` (OSM + `s8-etoll-mainline-to-choroszcz-dp2287b`), `maxaxleload=11.5`, `maxspeed=120`. Brak `hgv=no`, `maxweight`, `maxheight`, `maxlength`. Relacje zakazu skrętu OSM: `0`. Rzeczywiste ograniczenia lokalne (nośność, tymczasowe znaki): `UNVERIFIED`.
- **Mosty, budowy, tory:** `0` mostów/wiaduktów, `0` tuneli, `0` odcinków `layer != 0`, `0` dróg `construction`/`proposed`, `0` obiektów `railway=*` w PBF.

## Otwarte znaleziska (do decyzji lidera / kolejnej fali)
1. **Woda w PBF bez flagi `water` w rejestrze:** kafel przecinają rzeka **Kołomyja** (`way=444968640`, 1229,6 m w kaflu) oraz 3 zbiorniki `natural=water` (`way=318495607`, `653073121`, `1060853271`, 47,4–527,8 m), widoczne też na ortofoto w `s8_mid_15.jpg`. Sąsiad `s8-zambrow-16` ma `water: enabled`. Nie zmieniano rejestru `regions.py` poza zakresem zadania — do decyzji lidera czy włączyć `water` dla ciągłości Kołomyi.
2. **Fałszywy plac `yard_concrete` z liniami parkingowymi (1943 m²) przy włączeniu łącznicy `w891489107`:** widoczny na `artifacts/tile-s8-zambrow-15-s25/junctions/seam_15_16_merge.jpg` tuż na południe od klina P-21 (`8,1 m²`). Źródło zidentyfikowane w `streetscape_sources.json`: wschodni narożnik poligonu BDOT10k `OT_KUKO_A` (`id: 4f266d90-357c-11ef-aed1-480fcf3c9bd7:0`, `rodzaj: "miejsce obsługi podróżnych"` — główny teren MOP-u leży w `s8-zambrow-16`). Na ortofoto 2024 w tej części poligonu w granicach kafla 15 jest zielona skarpa/rów między S8 a drogą `tertiary`, a nie utwardzony parking — generator utwardził cały wycinek `OT_KUKO_A` jako `yard_concrete` z liniami postojowymi.
3. **Przejście `w561339888` na szwie W:** `roads_qa.json` odnotowuje `seam_tapers` (`width_own=10.0`, `width_other=9.5`, `width_seam=9.75`), a `fork_shifts` na `n2916233713` przesuwa łącznicę o `−4,38 m` i jezdnię główną o `+1,62 m`.
4. **Spójność nawierzchni (`road_consistency_qa.json`):** 2 przypadki `obstacle_in_lane` (`on_route: false`, `what: "none"`, oba `s = 0,5 m` od krawędzi kafla na `w223595148` i `w451776571`). `terrain walls > 0,15 m`: 8, max 0,568 m.
5. **Strzałki P-9 na pasie włączenia (`w561339890`):** widoczne na ortofoto 2024 (`s8_mid_15.jpg`), nie wygenerowane w oznakowaniu poziomym (brak w generatorze).
6. **Odbiór w Unity / playerze Win64:** oczekujący — nie wykonywano `import-region.ps1` ani `visual-qa.ps1` (do uzgodnienia z liderem).

## Walidacja
- Testy budżetowe (`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`, slot `heavy`): **75 passed, 2 skipped** w 150,71 s.
- `junction_topview.py` (4 widoki `[ortofoto | GLB]`: `seam_14_15`, `seam_15_16_merge`, `s8_mid_15`, `s8_unclassified_n`) obejrzane i zapisane w `artifacts/tile-s8-zambrow-15-s25/junctions/`.
- `game/Assets/_Project/UI/Resources/CabDisplay/Nav/s8-zambrow-15_route.bytes` (2,6 KB) nie commitowany (ADR 0166).
