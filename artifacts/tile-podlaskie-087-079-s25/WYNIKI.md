# Karta 381 • podlaskie-087-079 • ADR 0767

GIS częściowo odebrany. Baza b8718d23d2, region 63edf455d3, trasa fbff71fcba, świat f333c3de40. Zmiany w Data/Regions/podlaskie-087-079, manifeście far-field tego ID, ADR i STATUS.md. Plik nawigacji z eksportera przeniesiony do katalogu dowodów poza game.

## Wejścia i produkty

Wskazany cache prep5 niedostępny (check.log, kod 1). Odtworzono prywatny cache z URL przypiętych manifestów i lokalnego PBF. Użyto indeksu offline, bez nowego zapytania WFS i bez ponownego ingest.py, który dla zaakceptowanego indeksu kieruje do build_region. Zachowano sources.authored.json. W fizycznym katalogu tej samej gałęzi CheckOnly i DetachDerived zwróciły 0. SHA i bajty 12/12 w finalhash.log, 271 plików regionu i derived łącznie 446 890 063 B w products.csv. OSM obejmuje bbox źródłowy. NMT 2025, cztery arkusze jednej serii, bez fallbacku i bez styku roczników. Orto RGB 2024.

Przed budową tylko przypięte źródła. Po budowie bbox EPSG:2180 [750347 552191 752395 554239], orto 8192², NMT 2049² bez luk, zakres 127,91–144,74 m, kotwica 751371 553215 140,36 PL-EVRF2007-NH. Heightmap R16 8 396 802 B. High i Low po 64 chunki. Czasy w times.log, region 100,17 s, world 798,55 s, eksport 12,76 s. Logi region.log, world.log, export.log, nmt.log, qa.log.

## Drogi i odbiór

Plan 6452,8 m, graf 6452,841 m, 10 węzłów i 8 krawędzi. DK66 plan 973,5 m, pomiar 973,54 m. Budynki plan 0 WORKING_VALUE, generator 0. Nie dobierano typologii ani szerokości bram. Orto i geometria w dk-axis.png, local-axis.png, top.png i junctions/*.jpg. Oba wjazdy widoczne na orto. Generator przeciąga asfalt na jasne dojazdy, szczególnie wschodni. Sprawdzić materiał przy odbiorze. Bramy, przystanki i dominanty z kabiny UNVERIFIED.

Szwy w EPSG:2180, na W/E podano Y, na S/N X. W 086-079 DK66 552672,622, lokalne 552258,776 i 552868,681. S 087-078 DK66 751193,057 i żwirowa 752069,035. E 088-079 droga 2064B 552384,356, N 087-080 ta sama droga 751504,930. Dodatkowe ślady track poza grafem w osm.log. seams.md ma 0 porównanych par z powodu braku produktów sąsiadów. Nie stanowi zaliczenia.

DK66 w obie strony check.log i reverse.log po 4 węzły. Brak tagów budowy, oneway i hgv na osi w migawce, 0 relacji zakazów. Nacisk osi i wjazdy według ADR 0767, stan faktyczny UNVERIFIED. Eksport 487 punktów, 973,6 m. edge.log 0 podejrzanych par. route_obstacles.json 0 kolizji i 0 wizualnych przeszkód. W probe.log trzy próbki bez nawierzchni poza polem o 0,841 m W oraz 0,704 i 1,695 m S. Nie skracano trasy. QA spójności dróg i ścian terenu 0 usterek.

Cztery zestawy pytest przed odłączeniem derived 77 passed w 129,12 s (tests.log), po izolacji 75 passed, 2 skipped w 188,29 s (budgets.log). Bez importu Unity, pomiaru VRAM, testu przejazdu i High clear/overcast. Brak bazy playera. Lider po integracji sąsiadów powinien ponowić seams, zweryfikować start i naciski osi, uzgodnić import Win64 po PHONE_RUN, następnie sprawdzić kamery i budżety High 5 GB VRAM / 256 MB tekstur WORKING_VALUE.
