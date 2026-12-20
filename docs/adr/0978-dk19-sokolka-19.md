# ADR 0978 — DK19 Wasilków – Sokółka, kafel 19

Stan po generacji GIS. Odbiór Win64 oczekuje na uzgodnienie z liderem.

## Decyzja i pomiary

Zachowujemy oś DK19 z planu d67-etap9 i istniejące route_endpoints.json oraz sources.authored.json. Przed pracą była tylko definicja z pustym z. Po build_region --offline-index kotwica EPSG:2180 (796427, 622847) ma z = 155,25 m PL-EVRF2007-NH. NMT 2025 ma 0 brakujących próbek. Kafle 18 i 20 pinują ten sam rok. Nie porównano całych krawędzi wysokościowych z wygenerowanymi sąsiadami.

Zweryfikowano SHA-256 12 plików. Prywatne derived i generated. Graf ma 67 węzłów i 72 krawędzie, zabudowa 203 obiekty. Trasa ma 22 węzły, 1375 punktów i 2748 m. Kamery authored_override pochodzą z początku, środka i ostatnich sześciu próbek trasy. Parametry widoku WORKING_VALUE.

## Szwy i przejazd

Punkty definicji sąsiadów zgadzają się z końcami trasy. Na zachodzie graf przecina granicę w (795403, 621962.580), odchylenie od planu 0,201 mm. Na północy (797378.665, 623871), odchylenie 0,228 mm. Kąty osi względem normalnej do granicy z końcowych segmentów wynoszą odpowiednio 44,29° i 46,89° w obu kierunkach. Wszystkie 21 krawędzi jest dwukierunkowych. Odwrócenie kolejności krawędzi i węzłów daje tę samą oś. W obu kierunkach brak konfliktu z czterema relacjami OSM.

Według podlaskie-261108 (© OpenStreetMap contributors, ODbL) osiem dróg składowych DK19 ma maxaxleload 11,5 t. Odcinki z maxspeed 90 mają maxspeed:hgv 70 km/h, pozostałe mają ogólny limit 50 km/h. Nie znaleziono zakazu HGV na osi ani ograniczeń HGV na węzłach w bbox. Most 990952538 leży na drodze tertiary poza trasą. S19 jest proposed. Na osi DK19 brak oznaczeń mostu lub budowy. Stan terenowy UNVERIFIED.

## Odbiór

build_world --context --refresh-restrictions wyeksportował 64 GLB, High 395 MiB, Low 133 MiB. Ściany terenu powyżej 0,15 m — 0. Testy 0221, 0238, world_v31 i hero_bridge — 75 zaliczonych, 2 pominięte.

Do sprawdzenia w playerze pozostaje 5 lane_blind_end, w tym 1 na trasie (sidewalk przy n11764306181, lokalnie E −958,16 m, N −816,56 m). Poza główną składową grafu jest 14 węzłów i 10 krawędzi. Bez ręcznej korekty przed oględzinami. Lider powinien uzgodnić import Win64, odtworzyć prywatny plik nawigacji przy integracji, sprawdzić szwy 18–19–20 i przejazd w obu kierunkach oraz wykonać High clear i overcast. Brak bazy przed i PNG po imporcie.
