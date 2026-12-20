# ADR 0970 — DK19 Wasilków – Sokółka, odcinek 11 (`dk19-sokolka-11`)

Status: Proposed (agent `tile-dk19-sokolka-11-s25`, gałąź `tile-dk19-sokolka-11-s25`), 2026-12-20. Do scalenia przez lidera.
Powiązane: ADR 0203 (siatka kafli), ADR 0166 (potok regionu ≠ C), ADR 0209 (pin NMT i kamery szwów), ADR 0960 (luki NMT/PRG), plan `Data/Plans/d67-etap9/PLAN.md` (fala 27).

## Decyzja

Kafel `dk19-sokolka-11` budujemy z siatki ADR 0203: EPSG:2180 bbox [787211, 613631, 789259, 615679], kotwica (788235, 614655), komórka (5, 9), TERYT 2002. Wysokość z NMT PL-EVRF2007-NH, wspólny cykl 2025 z pinem w `sources.authored.json` (`nmt_year: "2025"`, jak kotwica dk8-wasilkow-03). Przejazd istniejącą DK19 między szwami planu; budowa S19 nie wchodzi w trasę (poza kaflem). Odbiór playera pozostaje otwarty (import Win64 po uzgodnieniu z liderem).

## Dane i pomiary

Staging prywatny z cache `F:\kamion-archiwum\cache-prep\dk19-sokolka-11` (tylko odczyt) po odpięciu junctionów `Data/raw/{gugik,osm,derived}` — SHA-256 + size zgodne 15/15 z `Data/SourceManifests` (4 arkusze NMT 2025 N-34-107-B-a-2-1..4, 4 arkusze orto 2024, BDOT10k 2002/2011, LoD1 2024 2002/2011, LoD2 2017 2002/2011, OSM podlaskie-261108). Wszystkie arkusze NMT kafla mają rocznik 2025 — brak styków mieszanych roczników wewnątrz kafla (pin `nmt_year=2025` zgodny). Zakres OSM: kafel mieści się w bbox PBF (WGS84 22.53–22.59 E, 53.55–53.57 N wewnątrz 21.58–24.31 E, 52.27–55.09 N).

Po `ingest.py` (accepted offline index) i `build_region.py --offline-index`: graf 2 węzły / 1 krawędź (way 278995108, trunk ref=19, 2367,777 m w kaflu, 2 pasy, maxspeed=90, maxaxleload=11.5, asphalt, oneway=no, brak mostu/tunelu), 0 budynków w rdzeniu (zgodnie z sąsiednim kaflem dk19-sokolka-10: 2/1/0). NMT 146,04–189,93 m (śr. 161,47), `missing_samples=0`, kotwica z = 173,82 m. Orto 8192×8192 px 0,25 m, `missing_pixels=0`. `--check-route`: trasa OK (2 węzły).

| Szew | Węzeł EPSG:2180 | Odchylenie od planu | Z w m |
|---|---|---:|---:|
| 10/11 | 787594.166, 613631.000 | 0,000064 m | 167,23 |
| 11/12 | 789259.000, 615314.650 | 0,000287 m | 152,74 |

Przecięcia osi DK19 z krawędziami kafla (oba kierunki) pokrywają się z planem: S (787594.166064, 613631.000000), E (789259.000000, 615314.650287); rozstaw 0,000 m, kąty 44,53°/45,38°, narożniki 383,166/364,350 m. W bbox+32 m: 0 way `highway=construction` w pobliżu DK19, 0 mostów przecinających oś, 0 przejazdów kolejowych, 0 tagów `hgv`/`maxweight`/`maxheight` — zakazów dla ciężarówek brak (stan: brak tagów w PBF, oznakowanie UNVERIFIED).

## Kontrola po imporcie

`route_endpoints.json` (authored): start (787594.166064, 613631.0), via (788425.907, 614473.494), end (789259.0, 615314.650). Kamery QA (`control_cameras_place.authored.json`, ADR 0209 wzorzec): `dk19_south` i `dk19_north`, 300 m od szwu na osi, heading 224,68°/44,68°, oko 2,5 m, FOV 60°. Po imporcie Win64: visual-qa High clear i overcast, obejrzeć PNG, przejechać 10–11–12 w obu kierunkach; zgodność wysokości na szwach z sąsiednimi kaflami UNVERIFIED (sąsiedzi niezbudowani).

Dowody w `artifacts/tile-dk19-sokolka-11-s25/`. Testy budżetowe GIS zielone (patrz WYNIKI.md).
