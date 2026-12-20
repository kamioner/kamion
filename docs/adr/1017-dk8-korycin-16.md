# ADR 1017 — kafelek `dk8-korycin-16`: DK8 Katrynka → Korycin, odcinek 15 (plan d67-etap5)

Status: Proposed (agent tile-dk8-korycin-16-s25, gałąź `tile-dk8-korycin-16-s25`), 2026-12-20. Do odbioru przez lidera.
Powiązane: ADR 0203 (siatka kafli), ADR 0166 (potok regionu ≠ C), ADR 0209 (pin NMT na szwie), ADR 0960 (luki NMT/PRG — tu bez luk), plan `Data/Plans/d67-etap5/PLAN.md`, przygotowanie danych `artifacts/codex-korytarze-dokoncz-s25/WYNIKI.md` (ADR 1017 przydzielony tej karcie).

## Decyzja

1. **Kafel** `dk8-korycin-16` = komórka (-3,14) siatki ADR 0203: EPSG:2180 [770827, 623871, 772875, 625919], origin (771851, 624895), z kotwicy = 132,52 m EVRF2007 z NMT (build_region). Powiat 2011 (kafel i far_field; paczki 2008 tylko far_field wg paczki-powiatowe.csv). Bez flag rail/water. `definition_only` do odbioru — definicja nie aktywuje regionu w playerze.
2. **Źródła (offline)**: OSM `podlaskie-261108.osm.pbf` (SHA 0ff26cd4…), NMT 1 m 2025 arkusze N-34-95-C-a-4-3 / a-4-4 / c-2-1 / c-2-2 (`wave-offline-nmt-dk8-korycin-16`), orto RGB 0,25 m 2024 te same godła (`wave-offline-orto-dk8-korycin-16`), BDOT10k + LoD1 2024 + LoD2 2017 powiatów 2011 i 2008. Staging ręczny z cache `F:\kamion-archiwum\cache-prep\dk8-korycin-16` (tylko odczyt) do prywatnego `Data/raw` po odpięciu junctionów `gugik`+`osm` (unlink, bez kasowania danych main); `derived` zostaje wspólnym junctionem do main (AGENT-RULES 7a). SHA256 15/15 zgodne z `Data/SourceManifests` w miejscu docelowym (`artifacts/tile-dk8-korycin-16-s25/hashes.csv`, skrypt `stage-dk8-korycin-16.ps1`). `build_region.py --region dk8-korycin-16 --offline-index`; ingest kończy się komunikatem „accepted offline index” (oczekiwane). Pin `nmt_year: 2025` w `sources.authored.json` — wspólne godła szwów: E x=772875 z `dk8-korycin-15` (N-34-95-C-a-4-4, C-c-2-2) i N y=625919 z `dk8-korycin-17` (C-a-4-3, C-a-4-4) to byte-identyczne pliki (ten sam local_path + SHA), więc kolumna szwu pochodzi z tych samych arkuszy (ADR 0209 §3).
3. **Szwy** (EPSG:2180, pomiar `artifacts/tile-dk8-korycin-16-s25/audit.py` → audit.json, OSM 261108 © OSM contributors ODbL):
   - **E x=772875 → dk8-korycin-15**, plan (772875,0; 625511,7): oś DK8 (way 337082072, trunk ref=8, 2 pasy, oneway=no) przecina szew dokładnie w punkcie planu; w kaflu 16 węzeł szwu (772875,0; 625511,7). Dodatkowo przecina tylko track (way 151082689, y=624065,6), nie w grafie. Sąsiad `dk8-korycin-15` jeszcze bez grafu (kolejność kolejki) — porównanie way/klas po obu stronach **po jego buildzie**. oneway=no → przejazd w obie strony. **Zgodne z planem.**
   - **N y=625919 → dk8-korycin-17**, plan (772644,1; 625919,0): oś DK8 (way 337082072) przecina dokładnie w punkcie planu; w kaflu 16 węzły szwu (772644,1; 625919,0) i (771201,8; 625919,0) — drugie to tertiary way 250616282 (odnoga rozjazdu DW671). Jeszcze tracki (810649265, 957824082). Sąsiad `dk8-korycin-17` jeszcze `definition_only` — porównanie po obu stronach po jego buildzie. **Zgodne z planem.**
4. **Zakazy dla ciężarówek**: w kaflu tylko `maxaxleload=11.5` na way 337082072 (2 krawędzie grafu, DK8) — zgodne z `hgv.csv` planu (41 dróg z maxaxleload=11.5 w pasie 300 m). Brak `hgv`, `maxweight`, `maxheight` w kaflu i buforze 50 m (way 151082758 maxweight=8 z planu leży poza kaflem). Relacje `type=restriction`: 0 (`turn_restrictions.json`, odświeżone `--refresh-restrictions`). Nacisk osi zestawu vs 11,5 t — UNVERIFIED (dane pojazdu, ADR 0164).
5. **Mosty**: 0 w kaflu (OSM i graf; `bridges_graph: []`). Most nad Kumiałką (km 26,89) leży w kaflu 18.
6. **Stan budowy**: 0 way `construction`/`proposed` w kaflu i buforze 50 m (audit). Orto 2024 / NMT 2025 — bez robót na odcinku.
7. **Trasa kontrolna** (`route_endpoints.json`, authored): start (772875,0; 625511,7) i end (772644,1; 625919,0) snapują się do węzłów grafu z odległością 0,03 / 0,01 m — dokładnie punkty szwów planu. `build_world --check-route`: trasa OK, 5 węzłów. `export-route`: 649 punktów, 1296,1 m → `route_start.json`.

## Wyniki builda (liczby z logów w `artifacts/tile-dk8-korycin-16-s25/`)

| etap | wynik |
|---|---|
| staging cache F: | 15 plików, SHA 15/15 OK (hashes.csv) |
| `build_region --offline-index` | EXIT 0; graf 7 węzłów / 6 krawędzi (DK8 trunk + tertiary odnoga DW671), 280 budynków, terrain missing_samples=0 (z 127,15–160,61, śr. 138,84; margines 32 m), orto 8192² px 0,25 m, origin z=132,52 |
| `build_world --context --refresh-restrictions` | EXIT 0; 64 chunki GLB, 386 MiB High / 123 MiB Low; KRTG 0,7 KB (7 węzłów, 6 krawędzi, oneway 0); ściany terenu >0,15 m: 0; road consistency: 0 na trasie; hero bridges: pusto; kamery QA w `generated/control_cameras.json` |
| `--check-route` / export-route | OK (5 węzłów) / 649 pkt, 1296,1 m |
| testy budżetowe | `test_budget_0221.py + test_typology_0238.py + test_world_v31.py + test_hero_bridge.py`: **77 passed in 126.35 s, EXIT 0** (tests.log) |
| wizualna kontrola (GIS) | `junction_topview.py` (GLB vs ortofoto 2024, 6 checkpointów: oba szwy, 2 junctiony, 2 stacje trasy) — oś DK8, rozjazd DW671 i wjazdy zgodne z orto na wszystkich kadrach; JPG obejrzane: `artifacts/tile-dk8-korycin-16-s25/topview/` |
| Unity import / visual-qa | **OCZEKUJĄCE** — import Win64 wymaga uzgodnienia z liderem. „przed” nie istnieje (kafelek był definition_only). |

## Otwarte

1. Szwy E (z dk8-korycin-15) i N (z dk8-korycin-17): porównać way/klasy/węzły po obu stronach po buildzie sąsiadów (kolejność kolejki: 15 przed 16, 17 po 16).
2. Przejazd zestawu przez oba szwy w obie strony przy odłączeniu sąsiada (ADR 0224/0275/0319) — do jazdy po imporcie; odbiór playera **oczekujący** (import Win64 po uzgodnieniu z liderem).
3. Nacisk na oś vs maxaxleload=11.5 — UNVERIFIED (porównanie z danymi pojazdu).
4. visual-qa (Unity, High clear/overcast): **oczekujące** — j.w.; zastępczo wykonano topview GLB-vs-orto (6 kadrów, zgodne). Po uzgodnieniu z liderem: `pwsh scripts/import-region.ps1 -Region dk8-korycin-16` (slot heavy+unity) → `pwsh scripts/visual-qa.ps1 -Scene World_dk8-korycin-16_High -Tier High -Lighting clear|overcast -OutputDir artifacts/tile-dk8-korycin-16-s25/vqa`.
5. `fidelity/run.py` (fidelity_qa.json) nie uruchomiony — osobny ciężki job lidera; wymagane 4 testy budżetowe są zielone bez niego.

## Odtworzenie

```
pwsh artifacts/tile-dk8-korycin-16-s25/stage-dk8-korycin-16.ps1            # staging z F:\kamion-archiwum\cache-prep\dk8-korycin-16
wgpy.cmd tools/worldgen/ingest.py --region dk8-korycin-16                  # komunikat: accepted offline index
wgpy.cmd tools/worldgen/build_region.py --region dk8-korycin-16 --offline-index
wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-16 --context --refresh-restrictions
wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-16 --check-route
wgpy.cmd scripts/export-route.py --region dk8-korycin-16
wgpy.cmd artifacts/tile-dk8-korycin-16-s25/audit.py
wgpy.cmd tools/worldgen/qa/junction_topview.py --region dk8-korycin-16 --out artifacts/tile-dk8-korycin-16-s25/topview
wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
