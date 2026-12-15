# ADR 0521 — Drohiczyn, podlaskie-086-058

## Decyzja

Karta 136, siatka ADR 0203 (-14, -42), potok ADR 0166. Proponowany wlot QA od zachodu na DK62, przejazd Warszawską i Wielkiego Księcia Witolda do wschodniej granicy. DW692 stanowi odnogę północną. Wlot i profil osi do zatwierdzenia przez lidera. OSM na DK62 podaje maxaxleload=8 t ze źródłem z 2017 r. Aktualność oznakowania UNVERIFIED. Bez dopuszczenia cięższej osi na podstawie samej łączności grafu. Trasa omija rynek i uliczki z ograniczeniem 5 t wg research/podlasie/miasteczka/drohiczyn.

## Wejścia i szwy

Prywatny staging prep3, 15 plików po SHA-256. GUGiK BDOT10k i LoD 2010 oraz 1426, NMT 2025 PL-EVRF2007-NH, orto 2024. © OpenStreetMap contributors ODbL, Geofabrik podlaskie-261108. EPSG:2180 [748299,509183,750347,511231], kotwica [749323,510207,149.56]. Brak luk rastrów. Oś DK62 i odnoga DW692 zgodne wizualnie z orto w skali pola. Na południu widoczna różnica barwy mozaiki. Zachować stok i osobny zjazd do przeprawy. Bez ręcznego przypisania wzorców 01/03/06 bez potwierdzenia funkcji i bryły.

| Szew | Sąsiad | Punkt osi EPSG:2180 | OSM way |
|---|---|---|---|
| W | podlaskie-085-058 | 748299, 510268.273 | 31581160 |
| E | podlaskie-087-058 | 750347, 509974.401 | 1509126768 |
| N | podlaskie-086-059 | 750223.479, 511231 | 404714123 |
| S | podlaskie-086-057 | 749027.101, 509183 | 293799521 lokalna |

## Skutki

W↔E 18 węzłów, W↔N 17, E↔N 12. Brak relacji zakazów skrętu w eksporcie oraz tagów construction, oneway i hgv na pięciu sprawdzonych ways DK/DW. Budowy w terenie UNVERIFIED. Oś pasa startuje 0,512 m poza W wskutek przesunięcia względem osi drogi. Sprawdzić ciągłość pasa z sąsiadem przed startem samodzielnym. 14 lane_blind_end poza trasą. Odbiór Win64, pomiar na szwie i widok kierowcy oczekują. Dowody w artifacts/tile-podlaskie-086-058-s25.
