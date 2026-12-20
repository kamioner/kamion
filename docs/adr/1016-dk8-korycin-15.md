# ADR 1016 — kafelek `dk8-korycin-15`: DK8 Katrynka → Korycin, odcinek 14 (plan d67-etap5)

Status: Proposed (agent tile-dk8-korycin-15-s25, gałąź `tile-dk8-korycin-15-s25`), 2026-12-20. Do odbioru przez lidera.
Powiązane: ADR 0203 (siatka kafli), ADR 0166 (potok regionu ≠ C), ADR 0209 (pin NMT na szwie), ADR 0960 (luki NMT/PRG — tu bez luk: NMT rdzeń 0 missing po kontroli mosaic_nodes z marginesem 32 m), plan `Data/Plans/d67-etap5/PLAN.md`, przygotowanie danych `artifacts/codex-korytarze-dokoncz-s25/WYNIKI.md` (ADR 1016 przydzielony tej karcie). Sąsiedzi: ADR 1015 (`dk8-korycin-14`, osobna gałąź), ADR 1017 (`dk8-korycin-16`, w main).

## Decyzja

1. **Kafel** `dk8-korycin-15` = komórka (-2,14) siatki ADR 0203: EPSG:2180 [772875, 623871, 774923, 625919], origin (773899, 624895), z kotwicy = **146,17 m** EVRF2007 z NMT (build_region). Powiat 2011 (kafel i far_field; paczki 2008 i 2002 tylko far_field wg paczki-powiatowe.csv). **Bez flag rail/water** (rejestr). `definition_only` do odbioru — definicja nie aktywuje regionu w playerze.
2. **Źródła (offline)**: OSM `podlaskie-261108.osm.pbf` (SHA 0ff26cd4…; kafel w pełni wewnątrz nagłówka PBF: narożniki WGS84 23.107–23.140 E, 53.408–53.427 N vs header 21.58–24.31 E, 52.27–55.09 N), NMT 1 m 2025 arkusze N-34-95-C-a-4-4 / b-3-3 / c-2-2 / d-1-1 (`wave-offline-nmt-dk8-korycin-15`), orto RGB 0,25 m 2024 te same godła (`wave-offline-orto-dk8-korycin-15`), BDOT10k + LoD1 2024 + LoD2 2017 powiatów 2011, 2008, 2002. Staging ręczny z cache `F:\kamion-archiwum\cache-prep\dk8-korycin-15` (tylko odczyt) do prywatnego `Data/raw` po odpięciu junctionów `gugik`+`osm`+`derived` (unlink w tym worktree, dane main nietknięte — sprawdzone przed/po); kesz OSM pkl skopiowany do prywatnego `derived` (SHA EDAF76…37F5, 101 898 964 B). **SHA256 18/18** zgodne z `Data/SourceManifests` w cache i po kopii (stage.ps1 CheckOnly + końcowa weryfikacja, `artifacts/tile-dk8-korycin-15-s25/stage*.log`). `build_region.py --region dk8-korycin-15 --offline-index`; ingest kończy się komunikatem „accepted offline index” (oczekiwane, rc 1). Pin `nmt_year: 2025` w `sources.authored.json` — wszystkie 4 godła kafla 2025, a godła szwów S (C-c-2-2, C-d-1-1 z kaflem 14) i W (C-a-4-4, C-c-2-2 z kaflem 16) są byte-identyczne z manifestami sąsiadów (ten sam local_path + SHA), więc kolumny szwów pochodzą z tych samych plików (ADR 0209 §3); orto 2024 na wszystkich godłach. Brak szwu roczników NMT.
3. **Szwy** (EPSG:2180, pomiar `artifacts/tile-dk8-korycin-15-s25/audit.py` → audit.json, OSM 261108 © OSM contributors ODbL):
   - **S y=623871 → dk8-korycin-14**, plan (773586.2; 623871.0): oś DK8 (way 337082072, trunk ref=8, 2 pasy, oneway=no) przecina szew dokładnie w punkcie planu; węzeł szwu (773586.221; 623871.0), Δ **0,021 m**. Dodatkowo przecinają tylko tracki (812403654, 319033171), nie w grafie. Kafel 14 budowany na osobnej gałęzi — wg ADR 1015 jego szew N to ten sam way 337082072 w (773586.2; 623871.0) Δ 0,021 m; pełne porównanie way/klas po obu stronach **po scaleniu gałęzi 14**. oneway=no → przejazd w obie strony. **Zgodne z planem.**
   - **W x=772875 → dk8-korycin-16**, plan (772875.0; 625511.7): oś DK8 (way 337082072) przecina dokładnie w punkcie planu; węzeł szwu (772875.0; 625511.665), Δ **0,035 m**. Porównanie dwustronne z kaflem 16 (graf w main): **ten sam way po obu stronach, atrybuty zgodne per way, węzły szwu identyczne** (772875.0; 625511.7) — `same_ways_both_sides: true`, `attrs_match_per_way: {337082072: true}`. Dodatkowo track 151082689 (y=624065.6), nie w grafie. **Zgodne z planem i z ADR 1017.**
4. **Zakazy dla ciężarówek**: w kaflu tylko `maxaxleload=11.5` na way 337082072 (5 krawędzi grafu, DK8) — zgodne z `hgv.csv` planu (41 dróg z maxaxleload=11.5 w pasie 300 m). Brak `hgv`, `maxweight`, `maxheight`, `maxlength`, `maxwidth`, `hazmat` w kaflu i buforze 50 m (way 151082758 maxweight=8 z planu leży w kaflu 14). Relacje `type=restriction`: **0** (`turn_restrictions.json`, odświeżone `--refresh-restrictions`; KRTG: limit-tagged edges 5). Nacisk osi zestawu vs 11,5 t — UNVERIFIED (dane pojazdu, ADR 0164).
5. **Mosty**: 0 w kaflu (OSM i graf; most nad Popiołówką way 1134603972 w kaflu 14, nad Kumiałką km 26,89 w kaflu 18). `hero bridges` puste.
6. **Stan budowy**: 0 way `construction`/`proposed` w kaflu i buforze 50 m (audit). Orto 2024 / NMT 2025 — bez robót na odcinku.
7. **Trasa kontrolna** (`route_endpoints.json`, authored, z planu): start (773586.2; 623871.0) i end (772875.0; 625511.7) snapują się do węzłów grafu z odległością 0,02 / 0,03 m — dokładnie punkty szwów planu. `build_world --check-route`: **trasa OK, 10 węzłów**. `export-route`: 1944 punkty, 3887 m → `route_start.json`.

## Wyniki builda (liczby z logów w `artifacts/tile-dk8-korycin-15-s25/`)

| etap | wynik |
|---|---|
| staging cache F: | CheckOnly 18/18, pełny staging 18 plików + pkl, SHA 18/18 OK po kopii |
| ingest | rc 1 „accepted offline index” (oczekiwane) |
| `build_region --offline-index` | EXIT 0; graf 19 węzłów / 19 krawędzi, 175 budynków (LoD1 2024 159 / storeys BDOT 9 / OSM levels 1 / default 6); NMT 2049² missing_samples 0 (z 139,59–167,85, śr. 153,71; kotwica z = 146,17, PL-EVRF2007-NH); orto 8192² px 0,25 m missing_pixels 0; DK8 way 337082072 5 krawędzi / 1830,1 m, oneway=no, 2 pasy, maxspeed 90 |
| `build_world --context --refresh-restrictions` (slot heavy 1/5, ~440 s) | EXIT 0; **64 GLB, 400 MiB High / 137 MiB Low**; far_field 51 336 / 4 464 tris; KRTG 2,6 KB (19 węzłów, 19 krawędzi, oneway 0, limit-tagged 5); ściany terenu >0,15 m: **0**; road consistency: **0** (0 na trasie); road clearance violations_after **0**; 13 kamer (Trasa: oko kierowcy 2,5 m co ~485 m + orto kafla) |
| `--check-route` / export-route | OK (10 węzłów) / 1944 pkt, 3887 m |
| testy budżetowe | `test_budget_0221.py + test_typology_0238.py + test_world_v31.py + test_hero_bridge.py`: **75 passed, 2 skipped w 84,75 s, EXIT 0** |
| wizualna kontrola (GIS) | `junction_topview.py` (GLB vs ortofoto 2024, 10 checkpointów: 8 skrzyżowań st.≥3 + oba szwy) — oś DK8, zjazdy i zabudowa zgodne z orto na wszystkich kadrach; JPG obejrzane: `artifacts/tile-dk8-korycin-15-s25/topview/` (view_* ≤ 960 px); mapy QA: `docs/reports/map/dk8-korycin-15_*.png` + `_qa.json` |
| Unity import / visual-qa | **OCZEKUJĄCE** — import Win64 wymaga uzgodnienia z liderem. „przed” nie istnieje (kafelek był definition_only). |

## Otwarte

1. Szew S (z dk8-korycin-14): porównać way/klasy/węzły po obu stronach po scaleniu gałęzi `tile-dk8-korycin-14-s25` (ADR 1015; do tej pory zgodność na podstawie tego samego way 337082072 i punktu planu po obu stronach).
2. Przejazd zestawu przez oba szwy w obie strony przy odłączeniu sąsiada (ADR 0224/0275/0319) — do jazdy po imporcie; odbiór playera **oczekujący** (import Win64 po uzgodnieniu z liderem).
3. Nacisk na oś vs maxaxleload=11.5 — UNVERIFIED (porównanie z danymi pojazdu).
4. visual-qa (Unity, High clear/overcast): **oczekujące** — j.w.; zastępczo wykonano topview GLB-vs-orto (10 kadrów, zgodne). Po uzgodnieniu z liderem: `pwsh scripts/import-region.ps1 -Region dk8-korycin-15` (slot heavy+unity) → `pwsh scripts/visual-qa.ps1 -Scene World_dk8-korycin-15 -Tier High -Lighting clear|overcast -OutputDir artifacts/tile-dk8-korycin-15-s25/vqa`.
5. `fidelity/run.py` (fidelity_qa.json) nie uruchomiony — osobny ciężki job lidera; wymagane 4 testy budżetowe są zielone bez niego.
6. `game/.../Nav/dk8-korycin-15_route.bytes` wygenerowany (KRTG 2,6 KB), **nie commitowany** (ADR 0166 — trafi do buildu dopiero po imporcie regionu).

## Odtworzenie

```
pwsh artifacts/tile-dk8-korycin-15-s25/stage.ps1            # staging z F:\kamion-archiwum\cache-prep\dk8-korycin-15
wgpy.cmd tools/worldgen/ingest.py --region dk8-korycin-15                  # komunikat: accepted offline index
wgpy.cmd tools/worldgen/build_region.py --region dk8-korycin-15 --offline-index
wgpy.cmd tools/worldgen/qa_report.py --region dk8-korycin-15
wgpy.cmd artifacts/tile-dk8-korycin-15-s25/gen_junction_checks.py
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-dk8-korycin-15-s25
wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-15 --context --refresh-restrictions
wgpy.cmd tools/worldgen/roads/build_world.py --region dk8-korycin-15 --check-route
wgpy.cmd scripts/export-route.py --region dk8-korycin-15
wgpy.cmd artifacts/tile-dk8-korycin-15-s25/audit.py
wgpy.cmd tools/worldgen/qa/junction_topview.py --region dk8-korycin-15 --out artifacts/tile-dk8-korycin-15-s25/topview
wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner tile-dk8-korycin-15-s25
```
