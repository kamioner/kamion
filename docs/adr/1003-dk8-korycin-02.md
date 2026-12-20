# ADR 1003 — kafelek `dk8-korycin-02`: DK8 Katrynka → Korycin, odcinek 1 (plan d67-etap5)

Status: Proposed (agent tile-dk8-korycin-02-s25, gałąź `tile-dk8-korycin-02-s25`), 2026-12-20. Do odbioru przez lidera.
Powiązane: ADR 0203 (siatka kafli), ADR 0166 (potok regionu ≠ C), ADR 0209 (pin NMT na szwie), ADR 0960 (luki NMT/PRG — tu bez luk), plan `Data/Plans/d67-etap5/PLAN.md`, przygotowanie danych `artifacts/codex-korytarze-dokoncz-s25/WYNIKI.md` (ADR 1003 przydzielony tej karcie).

## Decyzja

1. **Kafel** `dk8-korycin-02` = komórka (-1,4) siatki ADR 0203: EPSG:2180 [774923, 603391, 776971, 605439], origin (775947, 604415), z kotwicy = 138,17 m EVRF2007 z NMT (build_region). Powiat 2002 w 100 % (pokrycie.csv). Bez flag rail/water. `definition_only` do odbioru — definicja nie aktywuje regionu w playerze.
2. **Źródła (offline)**: OSM `podlaskie-261108.osm.pbf` (SHA 0ff26cd4…), NMT 1 m 2025 arkusze N-34-107-A-c-2-2 / c-2-4 / d-1-1 / d-1-3 (`wave-offline-nmt-dk8-korycin-02`), orto RGB 0,25 m 2024 te same godła (`wave-offline-orto-dk8-korycin-02`), BDOT10k + LoD1 2024 + LoD2 2017 powiatu 2002. Staging ręczny z cache `F:\kamion-archiwum\cache-prep\dk8-korycin-02` (tylko odczyt) do prywatnego `Data/raw` po odpięciu junctionów `gugik`+`osm` (unlink, bez kasowania danych main); `derived` zostaje wspólnym junctionem do main (AGENT-RULES 7a). SHA256 12/12 zgodne z `Data/SourceManifests` w miejscu docelowym (`artifacts/tile-dk8-korycin-02-s25/hashes.csv`, skrypt `stage-dk8-korycin-02.ps1`). `build_region.py --region dk8-korycin-02 --offline-index`; ingest kończy się komunikatem „accepted offline index” (oczekiwane). Pin `nmt_year: 2025` w `sources.authored.json` — wspólne godła szwu z `dk8-korycin-01` (d-1-1, d-1-3) to byte-identyczne pliki (ten sam local_path + SHA), więc kolumna szwu pochodzi z tych samych arkuszy (ADR 0209 §3).
3. **Szwy** (EPSG:2180, pomiar `artifacts/tile-dk8-korycin-02-s25/audit.py` → audit.json, OSM 261108 © OSM contributors ODbL):
   - **E x=776971 → dk8-korycin-01**, plan (776971,0; 604291,6): oś DK8 (way 808947563, trunk ref=8) przecina szew dokładnie w punkcie planu (y=604291,6). Po obu stronach te same 3 way (808947563 trunk 8, 208063104 residential, 266117819 unclassified), te same atrybuty klasa/pasy/oneway per way i te same 3 węzły szwu: (776971,0; 604103,7), (776971,0; 604291,6), (776971,0; 604735,0). oneway=no → przejazd w obie strony. Dodatkowo przecinają tylko tracki/dojazdy polne (208063120, 785218506), nie w grafie. **Zgodne.**
   - **N y=605439 → dk8-korycin-03**, plan (776608,1; 605439,0): oś DK8 (way 337082099) przecina szew dokładnie w punkcie planu; w kaflu 02 węzeł szwu (776608,1; 605439,0). Sąsiad `dk8-korycin-03` jeszcze `definition_only` (kolejka czeka_na_dane) — porównanie way po obu stronach szwu N **po jego buildzie** (następny kafelek). Inne przecięcia N: path/track.
4. **Zakazy dla ciężarówek**: w kaflu tylko `maxaxleload=11.5` na 4 odcinkach DK8 (way 337082099, 337082108, 808947563, 808947564) — zgodne z `hgv.csv` planu (41 dróg z maxaxleload=11.5 w pasie 300 m). Brak `hgv=no`, `maxweight`, `maxheight` w kaflu (way 244405897 maxweight=10 i 151082758 maxweight=8 z planu leżą poza kaflem — km 7,409 i 19,600). Relacje `type=restriction`: 0 (`turn_restrictions.json`, odświeżone `--refresh-restrictions`); KRTG: limit-tagged edges 4, hgv=destination 0. Nacisk osi zestawu vs 11,5 t — UNVERIFIED (dane pojazdu, ADR 0164).
5. **Mosty**: 0 w kaflu (OSM i graf; `bridges_graph: []`). Mosty z planu (Brzozówka km 14,28, koło Popiołówki km 19,80, Kumiałka km 26,89) leżą w późniejszych kaflach 03+.
6. **Stan budowy**: 0 way `construction`/`proposed` w kaflu i buforze 50 m (audit). Orto 2024 / NMT 2025 — bez robót na odcinku.
7. **Trasa kontrolna** (`route_endpoints.json`, authored): start (776971,0; 604291,6) i end (776608,1; 605439,0) snapują się do węzłów grafu z odległością 0,01 / 0,04 m — dokładnie punkty szwów planu. `build_world --check-route`: trasa OK, 7 węzłów. `export-route`: 1103 punkty, 2204,37 m → `route_start.json`.

## Wyniki builda (liczby z logów w `artifacts/tile-dk8-korycin-02-s25/`)

| etap | wynik |
|---|---|
| staging cache F: | 12 plików, SHA 12/12 OK (hashes.csv) |
| `build_region --offline-index` | EXIT 0; graf 9 węzłów / 7 krawędzi (DK8 trunk ×4, residential ×2, unclassified ×1), 73 budynki, terrain missing_samples=0 (z 123,52–178,98, śr. 139,78; margines 32 m), orto 8192² px 0,25 m missing_pixels=0 |
| `build_world --context --refresh-restrictions` | EXIT 0, 565 s; 64 chunki GLB, 342 MiB High / 90 MiB Low; KRTG 1,3 KB (9 węzłów, 7 krawędzi, limit-tagged 4); ściany terenu >0,15 m: 0; road consistency: 0 na trasie; hero bridges: pusto; kamery QA 12 (7 stacji trasy + orto_tile + 4 krawędzie) |
| `--check-route` / export-route | OK (7 węzłów) / 1103 pkt, 2204,37 m |
| testy budżetowe | `test_budget_0221.py + test_typology_0238.py + test_world_v31.py + test_hero_bridge.py`: **77 passed in 84.81 s, EXIT 0** (tests.log) |
| wizualna kontrola (GIS) | `junction_topview.py` (GLB vs ortofoto 2024, 6 checkpointów: oba szwy, 2 skrzyżowania, 2 stacje trasy) — oś DK8 i wjazdy zgodne z orto na wszystkich kadrach; PNG/JPG obejrzane: `artifacts/tile-dk8-korycin-02-s25/topview/` |
| Unity import / visual-qa | **OCZEKUJĄCE** — batchmode Unity na main jest obecnie zablokowany błędami kompilacji w cudzych plikach testowych EditMode (B3110/B3209 CS1503, B6508/B7303 kolizja `Platform` vs namespace `Game.Platform`, B9611/B9707/B9711/B9808 — wszystkie preegzystujące na main, weryfikowane tam tylko offline D107); import Win64 wymaga uzgodnienia z liderem. „przed” nie istnieje (kafelek był definition_only). |

## Otwarte

1. Szew N z `dk8-korycin-03`: porównać way/klasy/węzły po obu stronach po buildzie sąsiada (kolejność kolejki: 03 czeka na 02).
2. Przejazd zestawu przez szew E w obie strony przy odłączeniu sąsiada (ADR 0224/0275/0319) — do jazdy po imporcie; odbiór playera **oczekujący** (import Win64 po uzgodnieniu z liderem).
3. Nacisk na oś vs maxaxleload=11.5 — UNVERIFIED (porównanie z danymi pojazdu).
4. visual-qa (Unity, High clear/overcast): **oczekujące** — j.w.; zastępczo wykonano topview GLB-vs-orto (6 kadrów, zgodne). „przed” nie istnieje (kafelek był definition_only, brak bazy buildu). Po odblokowaniu kompilacji main: `pwsh scripts/import-region.ps1 -Region dk8-korycin-02` (slot heavy+unity) → `pwsh scripts/visual-qa.ps1 -Scene World_dk8-korycin-02_High -Tier High -Lighting clear|overcast -OutputDir artifacts/tile-dk8-korycin-02-s25/vqa`.
5. `fidelity/run.py` (fidelity_qa.json) nie uruchomiony — osobny ciężki job lidera; wymagane 4 testy budżetowe są zielone bez niego.

## Odtworzenie

```
pwsh artifacts/tile-dk8-korycin-02-s25/stage-dk8-korycin-02.ps1            # staging z F:\kamion-archiwum\cache-prep\dk8-korycin-02
wgpy.cmd tools/worldgen/ingest.py --region dk8-korycin-02                  # komunikat: accepted offline index
wgpy.cmd tools/worldgen/build_region.py --region dk8-korycin-02 --offline-index
wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-02 --context --refresh-restrictions
wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-02 --check-route
wgpy.cmd scripts/export-route.py --region dk8-korycin-02
wgpy.cmd artifacts/tile-dk8-korycin-02-s25/audit.py
wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
