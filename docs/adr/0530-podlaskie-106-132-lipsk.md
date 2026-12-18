# ADR 0530 — Lipsk, podlaskie-106-132

Status częściowy. Propozycja wlotu N do zatwierdzenia przez lidera. Siatka ADR 0203 (6,32), EPSG:2180 [789259,660735,791307,662783], kotwica [790283,661759]. Zgodnie z ADR 0166 oddzielny region. TERYT 2001 / 2001043.

DW673 w OSM Geofabrik podlaskie-261108 (© OpenStreetMap contributors, ODbL) przecina N [790662.185,662783] do 106-133 i W [789259,660914.534] do 105-132. Najbliższe próbki NMT 2025 PL-EVRF2007-NH odpowiednio 135,61 i 121,86 m. Bez przecięcia DW673 z E 107-132 i S 106-131. Odcinki 174034885, 257190500, 286052394, 630564543, 630564546 łącznie 2429,418 m w obu kierunkach grafu osi. Brak tagów budowy, hgv, limitu masy i relacji restriction na tych odcinkach w wycinku. Stan bieżący, skrajnia i legalność konkretnego zestawu UNVERIFIED. Nie prowadzić objazdu bez sprawdzenia DMC przez 226522688 i 632429687 (15 t) ani 229412702 (14 t).

Na orto GUGiK 2024 widać północny dojazd wśród pól, łuk przy zabudowie i zachodnie wyjście. Oś zgodna w skali przeglądowej. Punkty QA obejmują oba szwy i wlot na Batorego. Kadry WORKING_VALUE. BDOT10k OT_BUBD_A ma 1210 centroidów w polu i 1228 przecinających obrysów. Nie przypisano fasad ani dominant bez potwierdzenia funkcji poszczególnych obiektów. Brak korekt geometrii.

## Odbiór GIS 18.12.2026

Prywatny staging na C po odłączeniu junction, 8/8 SHA. Pin NMT 2025, kotwica Z 138,91 m. Zakres 118,41–144,97 m. R16 2049² 8 396 802 B, orto 8192² 15 875 794 B. Brak luk w obu rastrach. Plan 1210 centroidów BDOT10k, wynik 1228 obrysów BDOT10k + 50 OSM, 47 wysokości domyślnych. Graf 144 węzły i 170 krawędzi, 21 111,322 m wobec 23 621,1 m planu. Różnica 2509,778 m niewyjaśniona. Osobna składowa n2542410034.

DW673 przechodzi check-route w obu kierunkach po 16 węzłów. Eksport N–W 1215 punktów, 2429,1 m. Graf na N ma Z 135,62 m, na W 121,85 m. Zero koliderów, przeszkód wizualnych i podejrzanych zamknięć. Dwie próbki bez nawierzchni leżą poza granicą N o 0,479 m i W o 1,107 m. Sześć lane_blind_end poza trasą. Wszystkie 16 węzłów brzegowych w seams18.csv. Brak grafów czterech sąsiadów w tej rewizji, ciągłość 3D UNVERIFIED.

High 64 chunki 564 592 056 B, Low 64 chunki 233 910 856 B, bez far field. Maksima estymacji 18 kamer 1 567 740 i 587 279 trójkątów. Na porównaniu orto–GLB zachowano kierunek północnego dojazdu i łuk przy skrzyżowaniu. Na zachodzie boczny wjazd ma w GLB węższy, zaokrąglony kształt względem jasnego placu na orto. Sprawdzić z kabiny. Bez ręcznej korekty.

Lider zatwierdza wlot N, porównuje szwy po dostarczeniu sąsiadów i uzgadnia import Win64 po kontroli PHONE_RUN pod heavy. Brak bazy przed. High clear i overcast, widok kierowcy na przystanki i dominanty, przejazd w obie strony, FPS, VRAM 5 GB i tekstury 256 MB (budżety WORKING_VALUE) oczekują na playera.
