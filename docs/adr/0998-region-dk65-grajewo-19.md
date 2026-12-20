# ADR 0998 — region `dk65-grajewo-19` (DK65 Mońki – Grajewo, odcinek 19)

Status: proponowany (zadanie `tile-dk65-grajewo-19-s25`, gałąź `tile-dk65-grajewo-19-s25`). Siatka ADR 0203, potok ADR 0166, plan `Data/Plans/d67-etap3/PLAN.md`, luki NMT/PRG wg ADR 0960. Do scalenia przez lidera.

## Definicja kafla
EPSG:2180 bbox [731915 642303 733963 644351] (2048 × 2048 m, komórka (-22,23)), kotwica (732939, 643327), z = 115,38 m z NMT PL-EVRF2007-NH (EPSG:9651). TERYT powiatu 2004. `definition_only` do odbioru; rejestr bez flag rail/water. Brak `sources.authored.json` → brak pinu roku NMT (offline-index bierze wave-offline 2025).

## Źródła (SHA w manifestach, staging prywatny z cache F: `cache-prep/dk65-grajewo-19`, 12/12 SHA OK)
- OSM `podlaskie-261108.osm.pbf` (`osm-geofabrik-podlaskie`, ODbL 1.0, sha256 0ff26cd4…3869d) + kesz warstw `bialystok_layers_0ff26cd42f175a57_22af2a80_08db630d_v1.pkl` z main (pełny parse PBF = MemoryError).
- NMT 1 m 2025: N-34-94-A-a-3-1/-3-2/-3-3/-3-4 (`wave-offline-nmt-dk65-grajewo-19`).
- Orto 0,25 m RGB 2025: N-34-94-A-a-3-1/-3-2/-3-3/-3-4 (`wave-offline-orto-dk65-grajewo-19`).
- BDOT10k GPKG, LoD1 2024, LoD2 2017 powiatu 2004 (`gugik-bdot10k-2004`, `gugik-lod1-2024-2004`, `gugik-lod2-2017-2004`).

## Szwy planu (oba kierunki = węzły brzegowe grafu, route_endpoints.json wskazuje dokładnie je)
| szew | przecięcie EPSG:2180 | osm_way | węzeł grafu |
|---|---|---|---|
| 18 → 19 (S) | 732918.688 642303.000 | 205091758 | `Bw205091758:9209251568-2296357576:0s` |
| 19 → 20 (W, przy N) | 731915.000 644130.594 | 442591047 | `Bw442591047:1837467623-10816412802:0s` |

## Wyniki build_region --offline-index (exit 0)
- Graf: 50 węzłów / 52 krawędzie, 7 węzłów brzegowych (W 2, S 4, E 1). DK65 = 10 krawędzi `primary` `ref=65` na 7 way (205091758, 205091761, 205256098, 442591047 ×3, 631865667, 631865668, 631865670), łącznie 2147,08 m w kaflu.
- Tagi HGV na DK65: `maxaxleload=10` na wszystkich 10 krawędziach; `maxspeed` 50 (odcinek południowy) / 90 (północny); brak `hgv=no`, `maxweight`, `maxheight`, `construction`. Most: way 631865670 (`bridge=yes`, 23,9 m — przeprawa w Rudzie wg planu). Zakazy skrętu: 6 relacji (9331411–9331416) przy skrzyżowaniu na południu (ways 177572072/177572075/205091760/670936531), żadna `hgv_only` — zakazów dla ciężarówek brak (UNVERIFIED: brak w OSM nie oznacza legalności).
- Teren: 2049 × 2049 próbek, `missing_samples=0`, NMT 2025, 112.54–123.08 m EVRF2007-NH. Orto: 8192 × 8192 px 0,25 m, `missing_pixels=0`.
- Budynki: 294 (obrysy: 272 BDOT10k + 22 OSM; wysokości: 271 z storeys BDOT, 20 default, 3 z OSM levels; p50 4,5 m, max 7,5 m).
- QA (`qa_report.py`, PNG `docs/reports/map/dk65-grajewo-19_*`): trasa 2147,1 m / 10 krawędzi, pokrycie route lanes/maxspeed/surface 100 %, `zero_length_edges` 0, ostre załamania 0, mosty 1. Wyrównanie OSM–orto na DK65 (w442591047): przesunięcie mediana 5,25 m (IQR 1,75 m), szerokość jezdni z orto ~7 m vs BDOT10k 8,0 m (dist 0,45 m) — WORKING_VALUE, do odbioru wizualnego.
- `--check-route`: „trasa OK (11 węzłów)”, exit 0 — start/via/end spójne w obu kierunkach przez węzły szwowe.

## Uwagi do odbioru
Przejazd kontrolny DK65 w obu kierunkach przez oba szwy, most w Rudzie (way 631865670) i skrzyżowanie z zakazami na S. Import Win64 i wizualizacja (High clear/overcast) oczekują zgody lidera — odbiór playera oznaczony jako oczekujący. Dowody: `artifacts/tile-dk65-grajewo-19-s25/` (stage.log, build_region.log, audit19.log, qa_report.log, check_route.log, qa/*.jpg).
