# ADR 1059 — region `s8-zambrow-13`: S8 Jeżewo – Zambrów, odcinek 13 (etap 8)
Status: Proposed (zadanie `tile-s8-zambrow-13-s25`, gałąź `tile-s8-zambrow-13-s25`), 2026-12-20. Do scalenia i odbioru Win64 przez lidera.
Powiązane: plan `Data/Plans/d67-etap8/PLAN.md`, ADR 0166 (potok dla regionu ≠ C), ADR 0203 (siatka kafli 2048 m), ADR 0209 (pin rocznika NMT), ADR 0960 (luki NMT i PRG).

## Kontekst
Kafel `s8-zambrow-13` jest 13. z 23 nowych odcinków etapu 8 planu Podlasia (`d67-etap8`, łańcuch S8 Jeżewo – Zambrów, zależność kolejki: `s8-zambrow-12`). Zapisany wcześniej jako `definition_only: true` w `Data/Regions/s8-zambrow-13/region.yaml`.
Przez północno-zachodnią część kafla przebiega dwujezdniowa droga ekspresowa **S8** (`highway=motorway`, `ref=S8`, `oneway=yes`, `lanes=2`, `maxspeed=120 km/h`, `maxaxleload=11.5`, `toll:hgv=yes`), otoczona lokalną siecią dróg (`tertiary`, `unclassified`, `residential`, `service`) i terenami leśno-rolnymi.

## Decyzja i wykonanie
1. **Parametry kafla (ADR 0203):** komórka `(-23, -6)`, `EPSG:2180` bbox `[729867.0, 582911.0, 731915.0, 584959.0]` (2048 × 2048 m), kotwica `origin = (730891.0, 583935.0, 157.53)` m (`PL-EVRF2007-NH`). Powiat rdzenia: `2014` (zambrowski); powiat `2013` używany wyłącznie w otoczeniu `far_field` (±4200 m).
2. **Prywatny staging offline (bez zapisu do main i na `F:`):** odpięto junctiony `Data/raw/{derived,gugik,osm}` (`cmd /c rmdir`, bez `Remove-Item -Recurse`), zachowując pozostałe junctiony (`fab`, `gugik-wave21`, `mapillary`, `nmt-grajewo-2025`, `refs`). Zweryfikowano **15/15** plików w cache `F:\kamion-archiwum\cache-prep\s8-zambrow-13` (rozmiar i SHA-256 względem manifestów `Data/SourceManifests/`, zapis w `artifacts/tile-s8-zambrow-13-s25/cache_sha_check.csv`) i skopiowano do prywatnego `Data/raw` wraz z keszem ekstraktu OSM `.pkl`. Brak `sources.authored.json` (bez pina roku NMT).
3. **Potok świata (offline, `wgpy.cmd`):**
   - `ingest.py --region s8-zambrow-13` zwrócił oczekiwane `accepted offline index; run build_region.py --offline-index` (`rc=1`).
   - `build_region.py --region s8-zambrow-13 --offline-index` (`rc=0`, `63 s`): **27 węzłów, 22 krawędzie** (`8798,23 m` dróg), **45 budynków**. Teren: `2049×2049`, `missing_samples=0`, zakres `127,86–165,34 m` (śr. `153,281 m`, `offset_m=126.0`, `span_m=41.0`, `sha256_r16: 7481e9a19eeb6f95...`). ORTO: `8192×8192`, `missing_pixels=0 / 67 108 864` (`sha256: 079340c1932775d2...`).
   - `build_world.py --region s8-zambrow-13 --check-route`: `s8-zambrow-13: trasa OK (3 węzłów)`.
   - Pod blokadą `unity-slot.ps1 -Acquire -Pool heavy -Owner tile-s8-zambrow-13-s25` (zwolnioną w `finally`): `build_world.py --region s8-zambrow-13 --context --refresh-restrictions` (`rc=0`, **`1038,1 s`**) + `export-route.py --region s8-zambrow-13` (`490` pkt, `978,16 m`, `maxspeed_kmh: 120.0`).
   - Wyprodukowano **64** chunki GLB (**335,06 MiB** High / **81,39 MiB** Low, **153 286** instancji), `far_field.glb` (**5 593 268 B**, **82 161** tris High, `pylons=22, spans=22, unwired_power_pylons=0`), `far_field.low.glb` (**566 084 B**, **10 291** tris Low, `pylons=16, spans=16, unwired_power_pylons=0`), KRTG v2 `s8-zambrow-13_route.bytes` (`3811 B`, `3,72 KB` — niecommitowany zgodnie z ADR 0166).
4. **Flagi rejestru (`rail`/`water`):** brak flag w `regions.py` zgodny z danymi OSM (nie modyfikowano `regions.py`, brak kluczy `water`/`banks`/`rail` w `world_manifest.json`).
5. **Import Win64:** oczekuje na uzgodnienie z liderem — odbiór playera (High `clear` i `overcast`) oznaczony jako **oczekujący**.

## Styki roczników NMT/ORTO, zakres OSM, szwy, mosty, HGV i budowa
- **Roczniki i SHA wspólnych arkuszy (brak mieszanych roczników):**
  - Wszystkie 4 arkusze NMT `s8-zambrow-13` pochodzą z `2025-05-01` (`N-34-105-D-d-1-2/1-4/2-1/2-3`).
  - Wszystkie 4 arkusze ORTO `s8-zambrow-13` pochodzą z `2024-05-27` (`N-34-105-D-d-1-2/1-4/2-1/2-3`).
  - `s8-zambrow-12 ↔ s8-zambrow-13` (szew N, `y=584959`): wspólne `N-34-105-D-d-1-2` (NMT `236c2be10547`, ORTO `45666bfb2b2c`) i `N-34-105-D-d-2-1` (NMT `19e731fc3db0`, ORTO `9fa3afeec8b2`) — identyczne SHA i daty.
  - `s8-zambrow-13 ↔ s8-zambrow-14` (szew W, `x=729867`): wspólne `N-34-105-D-d-1-2` (NMT `236c2be10547`, ORTO `45666bfb2b2c`) i `N-34-105-D-d-1-4` (NMT `b1f0aae7130d`, ORTO `57ef13c67b93`) — identyczne SHA i daty.
- **Zakres `osm_extract.BBOX_WGS84`:** `(22.19, 52.96, 23.65, 53.66)` pokrywa w całości rdzeń (`lon 22.43172..22.46372, lat 53.06114..53.08041`).
- **Szwy planu (oba kierunki, `EPSG:2180`):**

| Szew / kierunek | Plan EPSG:2180 | Węzeł grafu | `z_terrain` | Δ |
|---|---|---|---|---|
| `12 → 13` (N, tam) | `730638.220963, 584959.000000` | `Bw743438927:6958745284-4395916177:0s` | `148,71 m` | `0,000037 m` |
| `13 → 12` (N, powrót) | `730665.750805, 584959.000000` | `Bw743438926:5251298669-2916233794:0e` | `148,92 m` | `0,000195 m` |
| `13 → 14` (W, tam) | `729867.000000, 584357.844893` | `Bw441897728:4395916177-5251298668:0e` | `147,89 m` | `0,000107 m` |
| `14 → 13` (W, powrót) | `729867.000000, 584333.202055` | `Bw743438926:5251298669-2916233794:0s` | `147,89 m` | `0,000055 m` |

- Rozstaw osi na szwie N: `27,530 m` (plan `27,53 m`); na szwie W: `24,643 m` (plan `24,643 m`).
- Przejazd skierowany (z poszanowaniem `oneway=yes`):
  - **tam (`12→14`)**: `w743438927:6958745284-4395916177` (`151,54 m`) + `w441897728:4395916177-5251298668` (`826,80 m`) = **`978,34 m`** (plan `978,343 m`).
  - **powrót (`14→12`)**: `w743438926:5251298669-2916233794` = **`1015,41 m`** (plan `1015,410 m`).
- **Mosty / tunele / budowa / relacje skrętu:** **0** mostów i wiaduktów (`bridge`/`tunnel`/`layer` puste), **0** dróg `highway=construction`/`proposed`, **0** relacji `type=restriction` (`turn_restrictions.json`), **1** punkt OSM `highway=crossing` (`11498337555`), **1** obszar `landuse=retail` (`21 234,6 m²`).
- **HGV / ograniczenia:** brak `hgv=no`, `maxweight`, `maxheight`. Wszystkie **3/3** krawędzie S8 mają `maxaxleload=11.5` oraz (po `--refresh-restrictions`) `toll:hgv=yes`. Rzeczywiste ograniczenia lokalne pozostają `UNVERIFIED`.

## Kontrola wizualna z góry (`artifacts/tile-s8-zambrow-13-s25/junctions/`)
Obejrzano 5 par `[ortofoto 2024 | geometria GLB]` z `junction_topview.py` (`Data/Regions/s8-zambrow-13/junction_checks.authored.json`):
- `seam_12_13.jpg`: obie jezdnie S8, pas rozdziału z barierą, równoległa droga serwisowa po NW i łuk drogi lokalnej `tertiary` po S pokrywają się z ortofoto 2024; równe obcięcie na krawędzi N.
- `seam_13_14.jpg`: obie jezdnie S8, droga żwirowa (`road_gravel`) po NW i lokalna droga asfaltowa po SE pokrywają się z ortofoto 2024; drobny detal: koniec pomarańczowej bariery stalowej wystaje minimalnie za krawędź W (do sprawdzenia przy łączeniu z `s8-zambrow-14`).
- `j_north_crossing.jpg`: węzeł `n3725053867` i przejście `P-10` (`11498337555`) w miejscu z ortofoto 2024; prawe ramię pętli (`unclassified` `w441007386`) jest na ortofoto jaśniejsze/węższe, w modelu ma standardowy asfalt `6,0 m`.
- `j_service_blind_end.jpg`: droga serwisowa (`w96977961`) i zjazdy do zabudowań zgodne z ortofoto 2024.
- `j_s8_mid.jpg`: środkowy odcinek S8 (obie jezdnie, bariera środkowa, drogi równoległe) zgodny z ortofoto 2024.

## QA, budżet i otwarte problemy
- **`terrain_walls_qa.json`:** **0** ścian > `0,15 m` (`max_m=0.0`, `p99_m=0.0`; `verge_strips`: 3 `steep_grass`, `max_m=0.69`).
- **`road_consistency_qa.json`:** **2** przypadki (`lane_blind_end: 1` na bocznej drodze `service` `w96977961`, `obstacle_in_lane: 1` na `w743438926` `s=0.5`, `n=1023.83`, `what: "none"`), **0 na trasie**.
- **`roads_qa.json`:** `16` łańcuchów, `5` skrzyżowań, `grade_over_limit: []`, `axis_smoothing_deviation_m` max `0,804 m` (p50 `0,0`, p95 `0,156`), `overrides_stale: []`.
- **`road_clearance`:** `139 564` sprawdzonych, `violations_after: 0`, `removed_final: 0`.
- **Szacunek klatki (`streetscape_qa.json`, `mesh_budget.frame_estimate`):** High **`155 034 – 1 076 476`** tris (max `edge-east`, `route_s0163: 922 147`), Low **`41 455 – 270 022`** tris (max `route_s0163`). Obie wartości poniżej hipotez `docs/06` §6 (`≤ 1,5–2 mln` High, `≤ 400–600 tys.` Low).
- **Wykryty rozjazd UUID dla powiatu `2014` (jak w ADR 1057 i 1060; nie naprawiano poza zakresem):** `buildings.geojson` ma `bdot10k_storeys: 39`, `default: 6`, `0` dopasowań LoD1/LoD2. Cache zawiera `37` budynków LoD1 (`citygml_lod1_123558aad7af5c5a.pkl`) i `28` LoD2 (`citygml_lod2_789855fd6eeb4b10.pkl`) z kluczami Oracle HEX (`1E5F931E-...`), podczas gdy BDOT10k 2024 używa UUID (`31b38486-357c-11ef-...`) — `0` trafień (także case-insensitive). Zalecenie dla lidera: dopasowanie przestrzenne fallback dla powiatu `2014` w osobnym zadaniu.
- **Testy budżetowe GIS (`pytest`):** **`75 passed, 2 skipped in 149.48s`** (`test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`; log `artifacts/tile-s8-zambrow-13-s25/pytest_budgets.log`).
- **Izolacja:** `C:\Users\matma\Documents\Claude\kamion\Data\raw\derived\s8-zambrow-13` nie istnieje (`False`); prywatny `Data/raw/derived/s8-zambrow-13` zajmuje **`516,07 MiB`**.
- **Odbiór playera Win64:** oczekujący (po uzgodnieniu z liderem import Win64 + `visual-qa` High `clear`/`overcast`).

## Odtworzenie
```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
# po prywatnym stagingu z F:\kamion-archiwum\cache-prep\s8-zambrow-13:
& $wgpy tools/worldgen/ingest.py --region s8-zambrow-13
& $wgpy tools/worldgen/build_region.py --region s8-zambrow-13 --offline-index
& $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-13 --check-route
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-s8-zambrow-13-s25
try {
  & $wgpy tools/worldgen/roads/build_world.py --region s8-zambrow-13 --context --refresh-restrictions
  & $wgpy scripts/export-route.py --region s8-zambrow-13
} finally {
  pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner tile-s8-zambrow-13-s25
}
& $wgpy tools/worldgen/qa/junction_topview.py --region s8-zambrow-13 --out artifacts/tile-s8-zambrow-13-s25/junctions
& $wgpy -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
