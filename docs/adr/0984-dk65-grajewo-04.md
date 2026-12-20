# ADR 0984 — DK65 Mońki – Grajewo, odcinek 04

Kafel przygotowany do importu. Odbiór playera oczekuje na uzgodnienie Win64. Rejestr planu pozostaje bez zmian. Generator zastąpił definicję regionu produktami GIS.

## Decyzja i odtworzenie

Zachowano route_endpoints.json oraz sources.authored.json z pinem fallbacku ADR 0960. Użyć prywatnego cache, wgpy.cmd i tools/worldgen/build_region.py --region dk65-grajewo-04 --offline-index. Zwykły ingest po kontroli OSM kończy pracę komunikatem o zaakceptowanym indeksie. Wygenerowane pole rebuild w region.yaml nie zawiera wymaganej flagi offline. Następnie w slocie heavy uruchomić przez wgpy.cmd tools/worldgen/roads/build_world.py --region dk65-grajewo-04 najpierw z --check-route, potem z --context --refresh-restrictions i scripts/export-route.py --region dk65-grajewo-04. Sześć kamer authored_override oparto na osi OSM. Parametry widoku WORKING_VALUE według ADR 0209.

## Wynik

- Cache 13/13 SHA-256. Kotwica (747275, 626943) z null na 128,40 m PL-EVRF2007-NH. NMT NoData 1 → 0, w (746844, 626910) pomiar 132,29 m z 2022, IDW 0. Orto braki 0 → 0. Maksymalny błąd R16 względem ważnych próbek wynosi poniżej 0,245 mm.
- Na styku NMT 2024/2025 zmierzono 2154 pary sąsiednich węzłów. Maksimum 0,80 m przy (746812, 627517). Przy trasie od (746876, 626294) na wschód różnica 0,28 m na 1 m. To różnice przestrzenne, nie pomiar zmiany w czasie. Sprawdzić profil jezdni w playerze.
- EPSG:2180. Szew 03 (747630,826 i 625919,000) na 407798960 oraz 05 (746251,000 i 626657,324) na 1471753530 zgodne z definicjami sąsiadów. Graf osi DK65 w obu kierunkach 1567,99 m. Check-route 9 węzłów. Prawy pas 1567,75 m, 784 punkty. Przejazd przez połączone sceny UNVERIFIED.
- OSM podlaskie-261108 pokrywa całą oś. Trzy drogi primary bez tagu budowy ani zakazu HGV. Most 407798961 ma 35,4 m według roads_qa. Wszystkie trzy mają maxaxleload=10 ze źródłem z 2017 r. Reguła ADR 0303 usuwa ten tag w GPS. Odświeżono ograniczenia, 0 relacji. Aktualne oznakowanie i roboty w terenie UNVERIFIED.
- Z braku produktów do 109 węzłów, 109 krawędzi i 248 budynków. Główna składowa 103 węzły, 106 krawędzi. Poza nią 3 pary węzłów. 64 GLB, High 439 MiB, Low 163 MiB. Kontrola spójności na trasie 0 uwag, poza trasą 9 lane_blind_end i 2 obstacle_in_lane. Ściany terenu powyżej 0,15 m wystąpiły 0 razy.
- Cztery zlecone zestawy GIS dały 75 zaliczonych, 2 pominięte. Bez bazowej sceny przed zmianą. Nie uruchomiono Unity ani wizualnego QA High clear i overcast. Po uzgodnieniu importu zająć slot heavy, przywrócić prywatny KRTG z dowodów do CabDisplay/Nav, zaimportować Win64 i sprawdzić obie pogody, oba szwy, styk NMT, pomost oraz uwagi poza trasą. Zwolnić slot w finally.
