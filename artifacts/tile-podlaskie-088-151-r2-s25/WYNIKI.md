# Podlaskie 088-151 • karta 505 • ADR 0891 r2

GIS wykonany, odbiór Win64 oczekuje. 18.12.2026, baza 5084f5f0ae, eksport 37d8a8b59d1f1c4a9dba26a2c60e38b88175dd41. Zmiany w files.txt, czasy i kody w time.txt, bajty i SHA256 w input.csv i products.csv. Katalog dowodów lokalny w tym worktree.

## Dane i wynik

CheckOnly 0, DetachDerived przez alias 1 (stage.log), przez fizyczną ścieżkę tego samego worktree 0 (stage-real.log). Prep6 tylko odczyt. Prywatne raw i derived. 15 plików zgodnych z manifestami, 4 ASC, 4 TIF, BDOT i oba LOD dla 2012 i 2063, OSM 261108 © OpenStreetMap contributors ODbL. Bez ponownego pobierania WFS. Użyto gotowego ingestu. Wywołanie kontrolne ingest.py po build_region zwróciło 1 z komunikatem o zaakceptowanym indeksie offline. Pin i źródła bez zmian.

Przed r2 brak świata i grafu. build_region 89,13 s, build_world 795,10 s pod heavy, slot zwolniony. EPSG:2180 [752395,699647,754443,701695], kotwica 753419 / 700671 / 181,17 m PL-EVRF2007-NH. NMT 2025 2049² min 168,83 max 201,83 m, 0 braków. Orto 2024 8192², 0 braków. Graf 86 węzłów, 89 krawędzi, 15 591,059 m wobec planu 15 591,1 m. 79 budynków (71 obrysów BDOT, 8 OSM, 9 wysokości domyślnych) wobec szacunku 68 OSM WORKING_VALUE. Brak ręcznej typologii.

Prywatne derived regionu 601 633 450 B. High 64 GLB 400 309 012 B, Low 64 GLB 119 861 812 B. Szacunek 26 kamer maks. High 1 228 195, Low 443 878 trójkątów, 0 przekroczeń górnych progów 2 mln i 600 tys. z mesh_budget. Testy czterech modułów 75 OK, 2 pominięte, 108,18 s (tests.log).

## Ruch i szwy

audit.log zawiera 16 końców grafu i osiągalność z uwzględnieniem oneway i relacji 19349835–37 no_u_turn, 19349838 no_left_turn. local.log po ponowieniu z UTF-8. DW652 N x 752577,386 ↔ E y 700303,821 oraz secondary S x 753019,271 w obu kierunkach. S61 S x 752924,719 → N x 753467,202 (dokładne wartości w audit.log) i N x 753454,592 → S x 752911,492. Bez łącznic. Poprzedni audyt tego PBF (artifacts/tile-podlaskie-088-151-s25/WYNIKI.md) potwierdza zakres, 4245,704 m S61 i 2628,684 m DW652, brak construction/proposed i hgv=no w próbie, S61 maxaxleload 11.5, maxspeed:hgv 80, toll:hgv yes. Skrajnia i legalność konkretnego zestawu UNVERIFIED.

NMT 2025 po obu stronach E/S/N. 2/3/6 dopasowań, ΔXYZ 0 na końcach grafu, 0 FAIL i UWAGA. Raporty 089-151.md, 088-150.md, 088-152.md. Na S/N przejścia m.in. S61 9 ↔ 9,5 m przez 9,25 m. E brak szerokości ostatniego buildu w raporcie sąsiada dla w654355264. W 5 końców, brak grafu do porównania. W–N w650089642 stanowi osobny fragment. Wschodni w231689053 nie prowadzi do innego szwu wewnątrz pola. Pełne ciągi poboczy i NMT między punktami UNVERIFIED.

check-route 18 węzłów. Eksport N–E 2467 m, 1234 punkty. route_obstacles.json 0 kolizji, 0 wizualnych, 0 bez nawierzchni. edges.log 0 podejrzanych par. Poza trasą lane_blind_end w317746614 przy W, lokalne E −1025,87 N 649,98. Przy n1584972803 trzy odsłonięcia krawędzi asfaltu do 0,404 m, sprawdzić w playerze.

## Obraz i dalszy odbiór

Obejrzano views.png (8 zestawień junctions), map.png i g1/g2.png. WD-5 przechodzi nad oddzielnymi jezdniami. Na S przy secondary w orto widoczne boczne utwardzenie, model upraszcza przekrój. Czarne połowy to obszar poza polem. Detektor osi wskazał −5,88 m Filipowska, +3,38 m tertiary i −6 m secondary, przy odległości do BDOT 0,50/0,08/0,02 m. Oś na zdjęciach biegnie po jezdni, brak podstaw do przesunięcia o te wartości. Bramy 13879140361 i 13879186568 oddalone od osi w516451919 i w1452822879 o 0,15 i 0,11 m. Końce obu dróg osiągalne z E i z powrotem. Widać utwardzone dojazdy, światło i dostęp prywatny UNVERIFIED. Bez potwierdzenia wszystkich posesji.

Lider po dostarczeniu W sprawdza seams.py z podlaskie-087-151 i uzgadnia import Win64. Brak bazy przed, brak uzgodnionego importu. Po sprawdzeniu PHONE_RUN i zajęciu heavy wykonać High clear i overcast, ocenić wjazdy, przystanki, dominanty i szwy z kabiny oraz zmierzyć VRAM i tekstury (5 GB i 256 MB WORKING_VALUE). Brak pomiaru playera.

