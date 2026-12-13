# ADR 0372 — Dojlidy, Zabłudowska

**Kafel zbudowany offline. Odbiór szwów i Win64 otwarty.** Wznowienie od d64e2c40a, scalenie main fd41b93a4. SHA źródeł zgodne, przyjęto czas UTC z manifestów lidera.

## Wynik

| Pomiar | Przed wznowieniem | Po |
|---|---|---|
| Graf i budynki | 238 węzłów, 241 krawędzi, 759 budynków | bez zmian |
| High / Low | brak świata | 64 / 64 GLB, 601075948 / 295418292 B |
| Instancje | brak eksportu | 48370, zgodne SHA 192 produktów razem z GLB |
| N→E / E→N | wybrane końce | 1634,03 / 1635,41 m, po 818 punktów i 23 krawędzie |
| Kolizje i konflikty skrętów | bez pomiaru | 0 w obu kierunkach |

EPSG:2180 [783115,587007,785163,589055], kotwica [784139,588031,157.45] w PL-EVRF2007-NH. NMT 2025 2049² bez luk i orto 8192² opisuje region-rastry.csv. Najcięższy kadr route_s0163 ma 1240014 / 404483 trójkątów, zero przekroczeń 2 mln / 600 tys. To estymacja geometrii. Cztery moduły pytest zakończyły się kodem 0, 75 zaliczeń i dwa pominięcia z powodu braku bazowych instancji test_world_v31 oraz chunków test_hero_bridge. Pełny tests/gis wymaga prywatnych baz innych regionów i pozostaje do integracji.

## Wyjątki

- Surowy world-audit zwraca 1. check-boundaries.py porównał próbki z trójkątami road_collision. Dokładnie indeksy 0, 1, 816, 817 E→N są poza polem i nie mają podparcia. W polu braków 0, N→E braków 0. Zobacz boundaries.log. Zachowano oryginalną trasę.
- KRTG zawiera 11 składowych, 77 węzłów poza główną. Osiem lane_blind_end poza trasą, zero ścian terenu powyżej 0,15 m. Brak relacji zakazów skrętu w wycinku. Nacisk osi 11,5 t według danych OSM.
- Obejrzano pięć porównań orto–GLB i planszę osi GIS (qa.jpg, junctions/, gis/). Widać zjazdy DK19, częściowe odwzorowanie utwardzenia 264843214 i brak osi wewnętrznej 1432555870. W siedmiu pomiarach mediany przesunięcia od −0,62 do +1,50 m. Przy 784407,5/588675,6 IQR 8,38 m nie uzasadnia automatycznego przesuwania osi. Warunki wjazdu i promień zestawu UNVERIFIED, bez aktywnego zlecenia. Szczegóły w DOJAZDY.md.
- SZWY.md i seam-exits.csv opisują 24 wyjścia. Brak produktów N i W do testu par, E i S poza planem. Na W sprawdzić dwa wyjścia odległe o 0,453 m. Nie wykonano opcjonalnego importu, Win64 ani VQA. Brak sceny bazowej.

## Pliki i odtworzenie

Zmieniono Data/Regions/bialystok-dojlidy-zabludowska/ wraz z generated, manifest far field w Data/SourceManifests, KRTG i meta w CabDisplay/Nav, ADR 0372, STATUS i dowody. Produkty Data/raw/derived/bialystok-dojlidy-zabludowska/ pozostają lokalne. Logi i skrypty w artifacts/bialystok-dojlidy-zabludowska/ względem worktree. build_region offline-index 144,06 s, check-route 2,82 s, build_world 722,20 s, export-route 3,19 s, pytest 87,97 s. Pozostałe czasy w *-time.txt.

~~~powershell
$a='artifacts/bialystok-dojlidy-zabludowska'
pwsh -File $a/build-world-offline.ps1
pwsh -File $a/qa-world-offline.ps1
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B $a/check-boundaries.py
~~~

Lider po zebraniu produktów Dojlidy-Stoczni i Dojlidy-Górne uruchamia seams.py dla obu par, sprawdza zapory i końce obu pasów, następnie integruje region_menu, region_catalog, build_regions, route_links i tile_graph. Przed dopuszczeniem wykonać Win64, przejazd w obu kierunkach i High clear/overcast po imporcie pod slotem z kontrolą PHONE_RUN.
