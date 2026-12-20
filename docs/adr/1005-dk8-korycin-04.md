# ADR 1005 — kafel korytarza `dk8-korycin-04` (DK8 Katrynka → Korycin, odcinek 3)

Status: Proposed (zadanie `tile-dk8-korycin-04-s25`, gałąź `tile-dk8-korycin-04-s25`), 2026-12-20. Do scalenia przez lidera.
Powiązane: ADR 0203 (siatka kafli i plan DK8), ADR 0166 (potok regionu ≠ C), ADR 0209 (pin rocznika NMT na szwach),
ADR 0960 (luki NMT / PRG — dla tego kafla brak luk i brak wyjątków), ADR 1004 (poprzedni kafel łańcucha), plan
`Data/Plans/d67-etap5/PLAN.md`, przygotowanie danych `artifacts/codex-korytarze-dokoncz-s25/WYNIKI.md`
(ADR 1005 przydzielony tam kaflowi `dk8-korycin-04`).

## Kontekst

Korytarz etapu 0 planu Podlasia, etap 5 (d67): DK8 od Katrynki do Korycina. Kafel 04 to komórka (-1,6) siatki ADR 0203.
Rejestr `tools/worldgen/regions.py` i katalog `Data/Regions/dk8-korycin-04/` istnieją z definicją
(`status: definition_only`); kafel nie był nigdy budowany (brak `build_manifest.json`). Zależność kolejki: `dk8-korycin-03`
(zbudowany na gałęzi `tile-dk8-korycin-03-s25`, ADR 1004 — spełniona).

## Decyzja

1. **Geometria kafla** (z rejestru/zlecenia): EPSG:2180 bbox [774923 607487 776971 609535] (2048 × 2048 m),
   kotwica (origin) 775947 608511, wysokość Z z NMT PL-EVRF2007-NH (wyznacza `build_region`), TERYT powiat 2002.
   Osie Unity: X = wschód, Y = góra, Z = północ (ADR 0003). Bez flag `water`/`rail` w rejestrze.
2. **Źródła (offline, z cache tylko do odczytu)**: OSM `podlaskie-261108.osm.pbf` (sha256 `0ff26cd4…c3869d`,
   manifest `osm-geofabrik-podlaskie`); NMT 1 m 2025 PL-EVRF2007-NH arkusze N-34-107-A-a-4-2, N-34-107-A-a-4-4,
   N-34-107-A-b-3-1, N-34-107-A-b-3-2, N-34-107-A-b-3-3 (indeks `wave-offline-nmt-dk8-korycin-04`); ortofoto RGB 0,25 m
   2024 te same godła (indeks `wave-offline-orto-dk8-korycin-04`); paczki powiatowe 2002: BDOT10k, LoD1 2024, LoD2 2017.
   Cache przygotowany: `F:\kamion-archiwum\cache-prep\dk8-korycin-04` (SHA zgodne z manifestami).
   Staging prywatny w worktree własnym skryptem `artifacts/tile-dk8-korycin-04-s25/stage-dk8-korycin-04.ps1`
   (`stage-podlasie.ps1` obsługuje wyłącznie `podlaskie-NNN-NNN`): odpięcie junctionów `Data/raw/{gugik,osm,derived}`
   (usunięcie samego linku, bez kasowania danych main) i kopia 14 plików / 624 943 348 B z cache do prywatnego
   `Data/raw`, SHA-256 14/14 zgodne przed i po kopii względem `Data/SourceManifests`. Bez zapisu do wspólnych
   junctionów, junctiony NIE przestawiane na F:, cache tylko do odczytu. `--offline-index`.
3. **Pin NMT**: `sources.authored.json` z `pins.nmt_year = "2025"` — cały łańcuch DK8 (od `dk8-korycin-01`)
   budowany z serii 2025, więc wspólne kolumny szwów pochodzą z tych samych arkuszy (ADR 0209/0212).
   Wszystkie 5 arkuszy kafla (z marginesem) jest z 2025 — pin zgodny z indeksem. Kontrola `mosaic_nodes` z marginesem
   32 m: NMT rdzeń 0 luk, orto 0 nodata (8192², 0/67 108 864 missing), kafel w 100 % wewnątrz PRG (ADR 0960 pkt 3 —
   bez kontynuacji za granicą).
4. **Szwy planu** (współrzędne EPSG:2180, kierunek do Korycina), sprawdzone w obu kierunkach na osi DK8 z lokalnego
   PBF (`artifacts/tile-dk8-korycin-04-s25/seam_audit.log`):
   - z `dk8-korycin-03` · do `dk8-korycin-04` · południowa krawędź y=607487 · plan 775769.7 607487.0 ·
     zmierzone przecięcie way 337082099 (ref=8, trunk, lanes=2) **775769.7 607487.0, Δ 0,01 m**;
   - z `dk8-korycin-04` · do `dk8-korycin-05` · zachodnia krawędź x=774923 · plan 774923.0 608258.6 ·
     zmierzone przecięcie way 99899579 (ref=8, trunk, lanes=2) **774923.0 608258.6, Δ 0,03 m**.
   Pozostałe drogi przecinające boki: S 6 (DK8 + 2 service + 3 track), N 1 (track), W 5 (DK8 + 3 track + 1 service),
   E 4 (3 track + 1 unclassified). Oś DK8 ciągła przez kafel (way 99899579 → 337082094 → 337082099, ten sam PBF).
   Sąsiedzi 03 (zbudowany) i 05 (jeszcze `definition_only`) — test pary szwu `seams.py --tiles dk8-korycin-03,dk8-korycin-04`
   możliwy po scaleniu 03; z 05 UNVERIFIED do zbudowania 05.
5. **Trasa kontrolna** (`route_endpoints.json`, authored_override z `codex-road-dk8-north-s25/pomiar.json`):
   start 775769.7 607487.0 → end 774923.0 608258.6 (oba na szwach), via 3 punkty osi DK8; `--check-route` zielony
   (8 węzłów na trasie); export `route_start.json` 574 pkt / 1147 m. Odbiór pasa i zestawu po imporcie — UNVERIFIED.
6. **Potok** (wszystko przez `scripts/cli-jobs/wgpy.cmd`, foreground, cwd = worktree, slot heavy przed `build_world`):
   `wave_inputs.py Data/Plans/d67-etap5 --tiles dk8-korycin-04 --write` → `ingest.py --region dk8-korycin-04`
   (KAMION_OFFLINE=1, „accepted offline index”) → `build_region.py --region dk8-korycin-04 --offline-index` →
   `build_world.py --region dk8-korycin-04 --check-route` → `--context --refresh-restrictions` → `export-route.py` →
   `qa_report.py`, `junction_topview.py` (z `junction_checks.authored.json`), `edge_closures_check.py dk8-korycin-04`,
   `route_obstacles.py --tiles dk8-korycin-04` → testy budżetowe `tests/gis/test_budget_0221.py test_typology_0238.py
   test_world_v31.py test_hero_bridge.py`.
7. **Wyniki** (logi w `artifacts/tile-dk8-korycin-04-s25/`): graf 63 węzły / 66 krawędzi, 290 budynków
   (216 LoD1 2024, 47 BDOT storeys, 9 OSM levels, 18 default); heightmap 2049² 0 braków, zakres 126,67–158,84 m,
   kotwica z = **142,82 m** PL-EVRF2007-NH; orto 8192² 0 missing; 64 chunki GLB (High 436 MiB / Low 173 MiB),
   far_field High 98 559 / Low 12 486 tris; KRTG `dk8-korycin-04_route.bytes` 7,6 KB (7 krawędzi z limitami,
   hgv=destination 0), 2 SCC (główna 59/63, off-reach 4/3); terrain walls 0; road_consistency 3 `lane_blind_end`
   poza trasą; edge closures 0 podejrzanych par; route_obstacles 1147 m — 0 kolizji / 0 wizualnych / 0 no-surface;
   testy budżetowe **75 passed, 2 skipped**.
8. **Zakres oddania**: tylko `Data/Regions/dk8-korycin-04/`, prywatne produkty `Data/raw/derived/dk8-korycin-04/`
   (poza gitem, ~713 MB w prywatnym `derived` worktree), `Data/SourceManifests/*dk8-korycin-04*.json`, ten ADR
   i `STATUS.md`. Bez zmian ProjectSettings / Packages / asmdef, bez kasowania `.meta`, bez merge i push.
   Import Win64 i visual-qa High clear/overcast wyłącznie po uzgodnieniu z liderem; bez importu odbiór playera
   oznaczony jako **oczekujący**.
9. **Ograniczenia dla ciężarówek** (audyt PBF, pas 300 m od osi, `seam_audit.log`): `maxaxleload=11.5` na odcinkach
   DK8 (w99899579, w99899994, w337082094/099/108 — odległość 0 m; w808947563/808947564 ~118–185 m); `maxweight=10`
   na drodze bocznej w244405897 (wspólny węzeł z DK8, plan km 7,409 — wykluczyć skręt dla cięższych zestawów);
   brak `hgv=no`, `maxheight`, `hazmat` w pasie kafla. Mosty: 3 przepusty `bridge=yes layer=1` na drogach bocznych
   (w211136824 residential, w959105095, w959105097 track) — DK8 w kaflu bez mostu/wiaduktu; brak `highway=construction`
   w bbox. Przejezdność konkretnej konfiguracji zestawu: UNVERIFIED (do odbioru po imporcie).
