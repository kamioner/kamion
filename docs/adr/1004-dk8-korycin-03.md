# ADR 1004 — kafel korytarza `dk8-korycin-03` (DK8 Katrynka → Korycin, odcinek 2)

Status: Proposed (zadanie `tile-dk8-korycin-03-s25`, gałąź `tile-dk8-korycin-03-s25`), 2026-12-20. Do scalenia przez lidera.
Powiązane: ADR 0203 (siatka kafli i plan DK8), ADR 0166 (potok regionu ≠ C), ADR 0209 (pin rocznika NMT na szwach),
ADR 0960 (luki NMT / PRG — dla tego kafla brak luk i brak wyjątków), plan `Data/Plans/d67-etap5/PLAN.md`,
przygotowanie danych `artifacts/codex-korytarze-dokoncz-s25/WYNIKI.md` (ADR 1004 przydzielony tam kaflowi `dk8-korycin-03`).

## Kontekst

Korytarz etapu 0 planu Podlasia, etap 5 (d67): DK8 od Katrynki do Korycina. Kafel 03 to komórka (-1,5) siatki ADR 0203.
Rejestr `tools/worldgen/regions.py` i katalog `Data/Regions/dk8-korycin-03/` istnieją z definicją
(`status: definition_only`); kafel nie był nigdy budowany (brak `build_manifest.json`). Zależność kolejki: `dk8-korycin-02`.

## Decyzja

1. **Geometria kafla** (z rejestru/zlecenia): EPSG:2180 bbox [774923 605439 776971 607487] (2048 × 2048 m),
   kotwica (origin) 775947 606463, wysokość Z z NMT PL-EVRF2007-NH (wyznacza `build_region`), TERYT powiat 2002.
   Osie Unity: X = wschód, Y = góra, Z = północ (ADR 0003). Bez flag `water`/`rail` w rejestrze.
2. **Źródła (offline, z cache tylko do odczytu)**: OSM `podlaskie-261108.osm.pbf` (sha256 `0ff26cd4…c3869d`,
   manifest `osm-geofabrik-podlaskie`); NMT 1 m 2025 PL-EVRF2007-NH arkusze N-34-107-A-a-4-4, -A-b-3-3, -A-c-2-2,
   -A-d-1-1 (indeks `wave-offline-nmt-dk8-korycin-03`); ortofoto RGB 0,25 m 2024 te same godła
   (indeks `wave-offline-orto-dk8-korycin-03`); paczki powiatowe 2002: BDOT10k, LoD1 2024, LoD2 2017.
   Cache przygotowany: `F:\kamion-archiwum\cache-prep\dk8-korycin-03` (SHA zgodne z manifestami, 460/460 w skali fali).
   Staging prywatny w worktree: odpięcie junctionów `Data/raw/{gugik,osm,derived}` (usunięcie samego linku,
   bez kasowania danych main) i kopia plików z cache do prywatnego `Data/raw`, weryfikacja SHA-256 względem
   `Data/SourceManifests`. Bez zapisu do wspólnych junctionów i bez zmiany junctionów na F:.
3. **Pin NMT**: `sources.authored.json` z `pins.nmt_year = "2025"` — cały łańcuch DK8 (od `dk8-korycin-01`)
   budowany z serii 2025, więc wspólne kolumny szwów pochodzą z tych samych arkuszy (ADR 0209/0212).
   Wszystkie 4 arkusze kafla są z 2025 — pin jest zgodny z indeksem. Kontrola `mosaic_nodes` z marginesem 32 m:
   NMT rdzeń 0 luk, orto 0 nodata, kafel w 100 % wewnątrz PRG (ADR 0960 pkt 3 — bez kontynuacji za granicą).
4. **Szwy planu** (współrzędne EPSG:2180, kierunek do Korycina):
   - z `dk8-korycin-02` · do `dk8-korycin-03` · przecięcie osi 776608.1 605439.0 (południowa krawędź kafla, y=605439);
   - z `dk8-korycin-03` · do `dk8-korycin-04` · przecięcie osi 775769.7 607487.0 (północna krawędź, y=607487).
   Oba przecięcia sprawdzane w obu kierunkach na osi DK8 z lokalnego PBF; sąsiad `dk8-korycin-02` jest jeszcze
   `definition_only` (bez grafu), więc test pary szwu z sąsiadem pozostaje do odbioru przez lidera — UNVERIFIED.
5. **Trasa kontrolna** (`route_endpoints.json`, authored_override z `codex-road-dk8-north-s25/pomiar.json`):
   start 776608.1 605439.0 → end 775769.7 607487.0 (oba na szwach), via 3 punkty osi DK8; weryfikacja
   `--check-route` po zbudowaniu grafu; odbiór pasa i zestawu po imporcie — UNVERIFIED.
6. **Potok**: `ingest.py --region dk8-korycin-03` (offline — indeks już zaakceptowany), `wave_inputs.py
   Data/Plans/d67-etap5 --tiles dk8-korycin-03 --write`, `build_region.py --region dk8-korycin-03 --offline-index`,
   `build_world.py --region dk8-korycin-03 --check-route` potem `--context --refresh-restrictions` pod slotem heavy,
   `export-route.py`, `qa_report.py`, testy budżetowe `tests/gis/test_budget_0221.py test_typology_0238.py
   test_world_v31.py test_hero_bridge.py`. Wszystko przez `scripts/cli-jobs/wgpy.cmd`, na pierwszym planie.
7. **Zakres oddania**: tylko `Data/Regions/dk8-korycin-03/`, prywatne produkty `Data/raw/derived/dk8-korycin-03/`
   (poza gitem), `Data/SourceManifests/*dk8-korycin-03*.json`, ten ADR i `STATUS.md`. Bez zmian ProjectSettings /
   Packages / asmdef, bez kasowania `.meta`, bez merge i push. Import Win64 i visual-qa High clear/overcast
   wyłącznie po uzgodnieniu z liderem; bez importu odbiór playera oznaczony jako oczekujący.
8. **Ograniczenia dla ciężarówek** (hgv.csv, pas 300 m od osi): w badanym pasie `maxaxleload=11.5` na 41 drogach;
   limity masy `maxweight=10` (way 244405897, km 7,409) i `maxweight=8` (way 151082758, km 19,600) dotyczą dróg
   bocznych poza kaflem 03 — do wykluczenia skrętów dla cięższych zestawów przy aktywacji zleceń; brak jawnego
   limitu wysokości. Przejezdność konkretnej konfiguracji: UNVERIFIED.
