# ADR 0992 — kafel `dk65-grajewo-13` (DK65 Mońki – Grajewo, odcinek 13, plan d67-etap3)
Status: przyjęty do odbioru GIS (ten agent, gałąź `tile-dk65-grajewo-13-s25`, 2026-12-20); odbiór playera (import Win64 + visual-qa High clear/overcast i łączny przejazd narożnika 12–13–14) **oczekuje na uzgodnienie z liderem**. Bez zmian w `ProjectSettings/`, `Packages/`, asmdef.
Powiązane: ADR 0203 (siatka), 0166 (potok regionu ≠ C), 0209 (pin NMT / szew), 0231 (`no_standalone_start`), 0960 (luki NMT/PRG), 0991 (`dk65-grajewo-12`), plan `Data/Plans/d67-etap3/PLAN.md`, kolejka `queue.csv` (zależność: `dk65-grajewo-12`).

## Decyzja
1. **Region** `dk65-grajewo-13`: EPSG:2180 `[736011, 634111, 738059, 636159]`, origin `(737035, 635135, 110.18 m PL-EVRF2007-NH z NMT)`, powiat `2004` (far_field też `2008`), rejestr bez flag `rail`/`water`; `definition_only` zdjęte przez `build_region` po udanym buildzie. Kafel ma tryb przejazdowy `no_standalone_start: true` (ADR 0231; w narożniku SW leży odcinek 27,70 m osi DK65). `sources.authored.json` **nie istnieje** → brak pinu NMT; użyto indeksu offline `wave-offline-nmt/orto-dk65-grajewo-13` (oba produkty rocznik **2025-05-27**, arkusze `N-34-94-A-c-3-2`, `A-c-3-4`, `A-c-4-1`, `A-c-4-2`, `A-c-4-3`). Wspólne godła z sąsiadami `12` (`A-c-3-4`, `A-c-4-3`) i `14` (`A-c-3-2`, `A-c-3-4`, `A-c-4-1`) również **2025-05-27** — **brak szwu roczników NMT**.
2. **Staging prywatny** (cache `F:` tylko do odczytu): własny skrypt `artifacts/tile-dk65-grajewo-13-s25/stage.ps1` (`stage-podlasie.ps1` obsługuje tylko `podlaskie-NNN-NNN`). Odpięte junctiony `Data/raw/{gugik,osm,derived}` (`cmd /c rmdir`, main nietknięty), skopiowane **17 plików (624,74 MB)** z `F:\kamion-archiwum\cache-prep\dk65-grajewo-13` (5 ASC NMT 2025, 5 TIF orto 2025 RGB 0,25 m, BDOT10k/LoD1-2024/LoD2-2017 powiatów `2004` i `2008`, PBF `podlaskie-261108`), każdy zweryfikowany SHA-256 + rozmiar względem `Data/SourceManifests` (17/17; cross-check `dk65-grajewo-13.gugik-availability.json` vs manifesty falowe OK). Kesz ekstrakcji OSM (`bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl`, 101 898 964 B) skopiowany read-only z main do prywatnego `derived`.
3. **Build** (wszystko przez `C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`, cwd = worktree): `ingest.py --region dk65-grajewo-13` → rc 1 (`accepted offline index`); `build_region.py --region dk65-grajewo-13 --offline-index` → exit 0; `build_world.py --region dk65-grajewo-13 --context --refresh-restrictions` pod slotem `heavy` (automatycznie zwolnionym w `finally`) → exit 0 w **382,1 s** (429,7 s łącznie ze startem); `export-route.py --region dk65-grajewo-13` → 14 pkt, 28 m → `route_start.json`; `build_world --check-route` → OK (2 węzły).

## Wyniki (zmierzone, z `generated/*` i logów)
- Graf: **8 węzłów, 5 krawędzi** — DK65 `primary ref=65` way `23356619` (**27,70 m**, 2 pasy, `asphalt`, `maxspeed=90`, `maxaxleload=10`, `width=7.5 m` z BDOT10k); `unclassified` way `295554387` (436,507 m, `unpaved`, węzeł brzegowy N `737481.589, 636159.0`); 3 drogi `service=driveway` (`1416972469` 493,578 m z węzłem brzegowym W `736011.0, 634296.647`, `1416972470` 216,306 m, `1471150191` 38,996 m). 11 dróg `track` odfiltrowane.
- Teren: NMT 2025 2049², `missing_samples = 0`, **109,24–118,70 m** EVRF2007-NH (śr. 111,138 m, kotwica 110,18 m; spadek p50 1,28°, p99 9,37°); orto 2025 8192² @ 0,25 m, `missing_pixels = 0 / 67 108 864`. Ściany terenu > 0,15 m: **0** (max 0,0 m).
- Budynki: **6** (`bdot10k`: 5 z kondygnacji, `osm`: 1 z `levels`; 2 domy, 4 gospodarcze; p50/max 4,5 m).
- Świat: **64 chunki GLB, 301 MiB High / 55 MiB Low**; sieć 3 łańcuchy / 0 skrzyżowań; `road_consistency_qa`: **0 przypadków** (`0` na trasie; **`lane_samples_beyond_tile: 13`**); `far_field`: High **63 728** tris (4,04 MB) / Low **7 594** tris (394 KB), 302 budynki, 464 poligony leśne, 3 linie HV BDOT (49 linii ogółem, 0 nieokablowanych słupów). `KRTG v2` przebudowany (0,9 KB, 8 węzłów, 5 krawędzi, 3 SCC o rozmiarach 3, 3, 2; plik `Nav/dk65-grajewo-13_route.bytes` nie commitowany wg ADR 0166).
- **Szwy planu** (oba kierunki): S→W (`12→14` przez `13`) i W→S (`14→12` przez `13`) po **2 węzły, 27,7 m**; węzły brzegowe dokładnie w przecięciach planu:
  - `12→13`: `(736020.354, 634111.000)` way `23356619`, delta **0,000 m**, `z=115,89 m` — identyczny z węzłem brzegowym `dk65-grajewo-12` (`Bw23356619:1204342365-7015605967:0e`, `dxy=0,0000 m`, `dz=0,0000 m`).
  - `13→14`: `(736011.000, 634137.073)` way `23356619`, delta **0,000 m**, `z=115,87 m`.
  - Geometria narożnika SW `(736011, 634111)`: odległość osi (cięciwy) **8,805 m**, kąt od normalnej zachodniej krawędzi **70,26°** (zgodne z planem: 8,80 m / 70,3°).
- **HGV / mosty / budowa / kolej / woda** (z PBF): DK65 `maxaxleload=10`, `maxspeed=90`; brak `hgv`, `maxweight`, `maxheight`, `bridge`, `tunnel`, `construction`; 0 relacji zakazu skrętu (`turn_restrictions.json` puste po `--refresh-restrictions`). Kolej (PBF +50 m): **0**; woda (PBF +50 m): **0** — zgodne z rejestrem bez flag `rail`/`water`. PBF pokrywa bbox kafla (lon 22,5613–22,5937, lat 53,5179–53,5372; ekstrakt 22,19–23,65 / 52,96–53,66). Skrajnia konkretnego zestawu `UNVERIFIED`.
- `route_obstacles.py --tiles dk65-grajewo-13`: **28 m, colliders 0, visual 0, no-surface 0**. `nosurface13.py`: **0** braków (14 próbek, 27,7 m).
- Budżet kadru (`mesh_budget`, 7 kamer, szacunek generatora): max High **971 845** tris (`edge-north`, poniżej hipotezy `docs/06` §6 1,5–2 mln), max Low **161 591** tris (poniżej 600 tys.); na trasie DK65 646 915–693 579 High / 134 834–149 304 Low. Do pomiaru w playerze — `WORKING_VALUE`.
- Testy budżetowe: `test_budget_0221 test_typology_0238 test_world_v31 test_hero_bridge` → **75 passed, 2 skipped, 127,08 s**.

## Znalezione rozbieżności na szwach (do rozstrzygnięcia przy łącznym odbiorze 12–13–14)
1. **Nawis siatki drogi po zachodniej stronie (`chunk_0_7.glb`)**: południowa krawędź `12→13` jest przycięta równo (`N = 634111.00`, `outS = 0,00 m`), ale zachodnia krawędź `13→14` **wystaje poza `E = 736011.00`**: `road_asphalt` o **3,84 m** (`E = 736007.16`), `shoulder_gravel` o **4,78 m** (`E = 736006.22`), `verge_tufts` o **6,47 m** (`E = 736004.53`, `outS = 0,14 m`). Wierzchołków w brakującej ćwiartce SW (`E < 736011 ∧ N < 634111`): **0** (`sw_verts = 0`). Niezależnie potwierdzone przez `road_consistency_qa.json` (`lane_samples_beyond_tile: 13`). Po załadowaniu z `14` trzeba sprawdzić nakładanie się siatki i brak z-fightingu / dziur kolizji.
2. **Skok szerokości jezdni BDOT10k na szwie `12→13` (+0,5 m)**: na tym samym `way 23356619` kafel `12` dopasował obiekt BDOT10k `297a094f-5b11-11ef-b715-b8ca3aa2e5c2` (**7,0 m**, `dist=0,94 m`), a kafel `13` obiekt `12b7028f-5b11-11ef-887f-b8ca3aa2e5c2` (**7,5 m**, `dist=1,09 m`; w powiecie 2004 przy narożniku także `297e4f0f-5b11-11ef-b49c-b8ca3aa2e5c2` ma `SZEROKOSCNAWIERZCHNI = 7,5 m`). Do ujednolicenia w `authored_overrides` po sprawdzeniu szerokości na `14` i na orto/playerze.
3. **Przesunięcie osi OSM↔BDOT10k na odcinku 27,7 m**: `1,21 m` na szwie `12→13`, `1,09 m` w środku (OSM na wschód od BDOT o +1,03 m), `0,97 m` na szwie `13→14` (widoczne na `overlay_osm_bdot.png`).

## Otwarte
1. Import Win64 + `visual-qa` High `clear`/`overcast` (przed/po) oraz łączny odbiór `12–13–14` (narożnik SW + brakująca ćwiartka, oba szwy w obie strony, brak zapór na otwartym połączeniu) — po uzgodnieniu z liderem.
2. Przycięcie zachodniego nawisu `chunk_0_7.glb` (lub sprawdzenie nakładki z `14`) — patrz wyżej.
3. Ujednolicenie szerokości DK65 (`7,0` vs `7,5 m`) między `12`, `13` i `14`.
4. Pełny raport szwów `tools/worldgen/qa/seams.py --tiles dk65-grajewo-12,dk65-grajewo-13,dk65-grajewo-14` po zbudowaniu `14`.
5. `38` latarni z reguły (`lamp_8m`, drogi wiejskie/gospodarcze) oraz `0` słupków U-1a (klasa pominięta na krótkim/wiejskim fragmencie) — do weryfikacji w playerze/orto.

## Odtworzenie
```powershell
pwsh -NoProfile -File artifacts/tile-dk65-grajewo-13-s25/stage.ps1 -Step all
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/ingest.py --region dk65-grajewo-13
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/build_region.py --region dk65-grajewo-13 --offline-index
# z zajętym slotem heavy:
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region dk65-grajewo-13 --context --refresh-restrictions
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd scripts/export-route.py --region dk65-grajewo-13
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region dk65-grajewo-13 --check-route
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa_report.py --region dk65-grajewo-13
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa/junction_topview.py --region dk65-grajewo-13 --out artifacts/tile-dk65-grajewo-13-s25/topview
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa/route_obstacles.py --tiles dk65-grajewo-13
```
