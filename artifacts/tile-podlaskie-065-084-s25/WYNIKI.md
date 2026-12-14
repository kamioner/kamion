# Podlaskie 065-084 • ADR 0417

Baza 512cfddc13bea0f736513d8befd1118f64898e0e, świat a49ee1b00. Na wejściu tylko sources.authored.json w katalogu regionu. Bez bazowego renderu. Wzorzec 105-095 niedostępny w gałęzi. Staging z cache prep2, 12/12 SHA sprawdzonych, prywatne derived i generated. Ingest offline przez indeksy, bez ponownego WFS. Skróty i rozmiary w sha.csv i build_manifest.json. Czasy w sekundach, kody zakończenia i nazwy logów w time.txt. Region 61,95 s, świat 1271,09 s, eksport 8,51 s. Sloty zwolnione.

## Geometria

EPSG:2180 [705291,562431,707339,564479], kotwica 706315 563455 125,46 m PL-EVRF2007-NH. NMT 2049², 122,02–140,71 m. Orto 8192², 0 brakujących pikseli. Graf 47 węzłów i 43 krawędzie. Plan / wynik w metrach ogółem 14242,1 / 14242,14, S8 5187,3 / 5187,318. Kierunki E 7 i W 5 węzłów OK. Eksport W 1297 punktów, 2593,4 m. Ograniczenia wg ADR, stan terenowy UNVERIFIED.

Szwy w source.log, E 066 cztery przecięcia (S8 N 564135,394 i 564161,395), W 064 pięć (S8 N 562559,384 i 562586,163), S 083 cztery, N 085 dwa. Brak grafów sąsiadów w tej rewizji, brak innych przyległych region.yaml. Zero podejrzanych zamknięć, kolizji i przeszkód wizualnych. Dwie próbki bez nawierzchni poza W o 0,123 i 1,565 m (check.log). P-7b lokalnie E/N (-1023,97; -889,96) i (1023,99; 700,59) poza jezdnią według QA. Lider sprawdzi ciągłość pasa, wysokość i oznakowanie po złożeniu z 064 i 066.

## Zabudowa i kontrola obrazu

Wyszomierz Wielki 0408050 obejmuje 66 centroidów BDOT w polu, w tym Wyszomierz-Kolonia 0408066 wg planu 9 WORKING_VALUE. Podział przestrzenny wg połowy kafla daje 56 na południu i 10 na północy, bez rozstrzygania granic SIMC. 68/68 przecinających obrysów BDOT liczbowo, w tym dwa graniczne, plus 8 OSM. 42 gospodarcze, 22 jednorodzinne, letniskowy, zajazd, dom weselny i stacja pomp. Brak miasteczka i rozpoznanej świątyni. Dwa punkty kategorii figura/kapliczka/krzyż. Jeden przystanek OIKM_P (705589,74 562553,20), wyposażenie pod drzewami UNVERIFIED, brak trafienia w węzłach OSM.

Obejrzano mapę kontrolną, stop.png i review.png z czterema widokami GLB/orto i PNG GIS. Widoczne zagrody przy południowej drodze, oddzielna grupa NE, pola i las między nimi, zgodne z wzorem research/podlasie/wies. Bez podstaw do stosowania miejskiej pierzei z miasteczka. Osie S8 i przejście nad jezdniami odpowiadają orto, bryła przejścia uproszczona. Nie potwierdzono każdego dachu. Do przeglądu 10 klasyfikacji office. Zmiana barwy arkusza SW na orto. Materiał wyłącznie referencyjny.

## Budżety i przekazanie

High 64 GLB 366875676 B, Low 64 GLB 96931032 B. Maksima z 15 kamer 1326047 / 423146 trójkątów, poniżej górnych progów 2 mln / 600 tys. WORKING_VALUE. Cztery wskazane zestawy pytest 75 passed, 2 skipped przed budową. Brak uzgodnienia importu Win64. High clear/overcast, przejazd, VRAM 5 GB i tekstury 256 MB WORKING_VALUE oczekują na odbiór playera. Produkty pozostają w worktree, plik nawigacji przeniesiony do dowodów. Lider integruje po kontroli szwów.
