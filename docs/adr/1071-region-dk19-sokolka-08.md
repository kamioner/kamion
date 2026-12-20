# ADR 1071 — region `dk19-sokolka-08`: DK19 Wasilków – Sokółka, odcinek 8

Status: Proposed (agent `tile-dk19-sokolka-08-s25`, gałąź `tile-dk19-sokolka-08-s25`, 2026-12-20). Do scalenia i odbioru Win64 przez lidera.
Powiązane: ADR 0166, ADR 0203, ADR 0209, ADR 0960, plan `Data/Plans/d67-etap9/PLAN.md`. Numer ADR zmieniony z `0967` na `1071` (kolizja z istniejącym ADR, audyt 20.12 `codex-korytarze-dokoncz-s25`).

## Kontekst
Kafel `dk19-sokolka-08` należy do etapu 9 planu Podlasia (`d67-etap9`, łańcuch DK19, zależność kolejki: `dk19-sokolka-07`). Przez kafel przebiega DK19 (`highway=trunk`, `ref=19`, `lanes=2`, `maxspeed=90`, `maxaxleload=11.5`, `surface=asphalt`). W kaflu jest też budowa S19 (10 ways `highway=construction`, w tym 3 wiadukty `bridge=yes layer=1`), która przecina oś DK19 dwa razy na poziomie terenu; generator nie wstawia `highway=construction` do grafu.

## Decyzja
1. **Geometria i siatka (ADR 0203):** komórka `(4, 7)`, `EPSG:2180` bbox `[785163, 609535, 787211, 611583]` (2048 × 2048 m), kotwica `(786187, 610559)`, `origin.z = 152,49 m` (`PL-EVRF2007-NH`). Powiat TERYT `2002`.
2. **Prywatny staging offline (bez zapisu do main):** odpięto junctiony `Data/raw/{derived,gugik,osm}` w worktree (nie-rekurencyjny unlink; main nienaruszony). Skopiowano 12/12 plików z `F:\kamion-archiwum\cache-prep\dk19-sokolka-08` ze sprawdzeniem SHA-256 + rozmiaru względem `Data/SourceManifests/` przed i po kopii (`artifacts/tile-dk19-sokolka-08-s25/stage.ps1`, `sha.csv`). Zachowano `sources.authored.json` z pinem `nmt_year=2025`. Użyto `build_region.py --region dk19-sokolka-08 --offline-index` (ADR 0960, margines 32 m).
3. **Brak importu Win64 w tym kroku:** import Win64 i visual-qa High (`clear` + `overcast`) oczekują na uzgodnienie z liderem. Odbiór playera pozostaje otwarty.

## Dane, styki NMT i audyt OSM
- **NMT (`wave-offline-nmt-dk19-sokolka-08`, 2025-05-21, `PL-EVRF2007-NH`):** 4 arkusze `N-34-107-B-a-1-3`, `N-34-107-B-a-1-4`, `N-34-107-B-a-3-1`, `N-34-107-B-a-3-2` — wszystkie `akt_rok=2025`, brak styków różnych roczników w kaflu. `2049×2049`, `missing_samples=0`, zakres `143,10–181,04 m` (śr. `153,958 m`), `sha256_r16 = 4eea277db019737c4afb32591e172d77061203c81e4326f5582a5d75692861fa`.
- **Zgodność SHA na szwach NMT:** z `dk19-sokolka-07` wspólne `B-a-1-3` (`946f707c…`) i `B-a-3-1` (`05f5573c…`); z `dk19-sokolka-09` wspólne `B-a-1-3`, `B-a-1-4` (`e5caeacb…`), `B-a-3-2` (`4f9fd5b3…`) — identyczne SHA, rok 2025 po obu stronach.
- **ORTO (`wave-offline-orto-dk19-sokolka-08`, RGB 0,25 m, 2024-05-26):** te same 4 godła, `8192×8192`, `missing_pixels=0 / 67 108 864`, wspólne arkusze z 07/09 mają identyczne SHA (orto 2024 po obu stronach).
- **Zakres OSM:** `podlaskie-261108.osm.pbf` (SHA `0ff26cd4…`), nagłówek PBF WGS84 `[21.58465, 52.27112, 24.31467, 55.08646]` ⊇ kafel `[23.278715, 53.273021, 23.311200, 53.292490]`.
- **Graf:** 16 węzłów, 15 krawędzi, 2,33 km, 7 węzłów brzegowych, 3 słabe składowe (największa 12 węzłów), 0 krawędzi zerowej długości, 0 ostrych wierzchołków, 0 mostów w grafie.
- **Budynki:** 2 (oba `gugik_lod1_2024` wysokość, footprint `bdot10k`; wys. p50 `5,38 m`, max `8,4 m`).
- **DK19 w kaflu:** 4 krawędzie (way `569433549` ×2, `1111506728`, `1111506729`), 1369,427 m w grafie vs 1369,433 m w PBF (przycięcie do kafla). `trunk`, `ref=19`, `lanes=2`, `maxspeed=90`, `maxaxleload=11.5`. Brak `hgv=no`, `maxweight`, `maxheight`, mostu na DK19 — dopuszczalność HGV `UNVERIFIED` (brak tagu ≠ legalność). 0 relacji `type=restriction` (`turn_restrictions.json` puste po `--refresh-restrictions`).
- **Budowa S19 w kaflu:** 10 ways `construction` (w tym `781124016`, `781124031` równolegle do DK19; wiadukty `1547622993/2995/2996` `bridge=yes layer=1`). Dwa przecięcia z osią DK19: `(785426.373, 610842.940)` i `(785286.526, 610614.851)` — na poziomie, bez mostu na DK19. Budowa poza siatką świata (jak w ADR 1067).
- **Kolej/woda:** 0 przejazdów kolejowych w kaflu (zgodne z rejestrem bez flagi rail); brak waterway w pasie trasy.
- **Wyrównanie do orto (qa_report):** oś DK19 vs orto 2024: przes. `-0,88 m` (IQR `2,50 m`), jezdnia `~11 m`; tertiary `przes. -3,31 m` (IQR `4,91 m`, droga przez las). BDOT10k: 14/15 krawędzi sparowanych, zgodność szerokości bez rozbieżności > 2 m.

## Szwy planu i trasa dwukierunkowa
- `dk19-sokolka-07 → 08` (W): plan `(785163.000000, 610413.924619)` vs graf `Bw569433549:392007964-131608829:0s` `(785163.000, 610413.925)`, Δ=`0,000381 m`, `z_terrain=159,02 m`.
- `dk19-sokolka-08 → 09` (N): plan `(785876.155930, 611583.000000)` vs graf `Bw1111506728:770181560-131609446:0e` `(785876.156, 611583.000)`, Δ=`0,000059 m`, `z_terrain=153,17 m`.
- `--check-route`: trasa OK, 5 węzłów (start→via→end). Eksport trasy i liczba punktów — patrz sekcja „Kontrola po build_world”.

## Kontrola po build_world
`build_world.py --region dk19-sokolka-08 --context --refresh-restrictions` exit 0 w 453,8 s (slot heavy, `world.log`): 64 chunków GLB, 301 MiB (High) / 52 MiB (Low); 12 chunków dróg, 64 terenu. `road_consistency_qa.json`: 0 przypadków ( też 0 na trasie). `roads_qa.json`: 13 łańcuchów, 0 mostów, wygładzenie osi max 1,205 m (p95 0,07 m). Kamery kontrolne: 10 (`control_cameras.json`, oko kierowcy 2,5 m co ~274 m + orto kafla). KRTG v2: `dk19-sokolka-08_route.bytes` 1,2 KB, 16 węzłów / 15 krawędzi (oneway 2, krawędzie z limitami 4, hgv=destination 0). Eksport trasy (`export-route.py`): 685 punktów, 1369,47 m, maxspeed 90 → `route_start.json`. Testy budżetowe: `75 passed, 2 skipped in 111.47s` (`gis.log`). Import Win64 + visual-qa High clear/overcast — oczekuje na uzgodnienie z liderem; odbiór playera otwarty. Sąsiednie kafle (07/09) i zgodność wysokości na szwach: UNVERIFIED do odbioru zbiorczego.
