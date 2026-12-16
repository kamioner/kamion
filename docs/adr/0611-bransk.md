# ADR 0611 — Brańsk, podlaskie-090-077

Karta 225, plan 110. Przyjmujemy siatkę ADR 0203 (-10, -23), EPSG:2180 [756491,548095,758539,550143]. Kotwica (757515,549119,123.95) w PL-EVRF2007-NH. NMT 2025 z sources.authored.json, orto 2024, BDOT10k i LoD powiatu 2003 z GUGiK. © OpenStreetMap contributors, ODbL, Geofabrik podlaskie-261108.

## Decyzja

Trasa kontrolna DK66 od zachodu do wschodniej granicy z 091-077. Na W jedno przecięcie DK66 przy y=549679,337. Na E wyjazd po 696419267 przy y=549490,553 i powrót po 696419265 przy y=549497,968. Nie łączyć końców jezdni. DW681 ma osobny test E (y=548501,623) ↔ S (x=758257,340). Wszystkie drogi łącznie dają W 2, E 12, S 2, N 2 końce. Na W, S, N brak sąsiednich grafów w bazie. Tagi dróg w grafie nie wskazują zakazów HGV ani budowy. Znaki, węzły z zakazami oraz aktualna organizacja ruchu w terenie UNVERIFIED.

## Kontrola orto

Na orto widać rozdzielenie jezdni DK66, dojazdy boczne i skanalizowany wlot na DW681. Przy 99432919 domy stoją w pierwszej linii, za nimi kilka rzędów zabudowań gospodarczych. Na odcinku 35–350 m od początku polilinii przyjęto pas 90 m (okno WORKING_VALUE). Mediany odległości obrysu od osi po stronie południowej i północnej wynoszą odpowiednio 11,70 i 8,12 m dla domów (16 i 14), 49,91 i 48,56 m dla gospodarczych (43 i 44). Mediany odstępów rzutów środków domów to 16,47 i 20,90 m. Osobne wjazdy widać pomiędzy domami, częściowo zasłaniają je drzewa. Rozstaw zjazdów UNVERIFIED. Bez narzucania jednego wzorca zagrody na podstawie ADMS_A. Dowody w artifacts/tile-podlaskie-090-077-s25, audit.py, audit2.log i front.png.

Graf 114 węzłów i 126 krawędzi, 16 485,553 m, w tym DK66 3269,213 m i DW681 629,994 m. Budynki 888 BDOT10k i 119 OSM. Teren 122,42–138,64 m, braków 0. Odbiór Win64 oczekuje.

## Weryfikacja offline

Cztery przebiegi --check-route zakończone powodzeniem. OSM 19876739–19876741 zakazują zawracania. Szew E z 091-077 ma 12 dróg, 0 FAIL, 0 UWAGA i 3 wpisy przejść ADR 0275. Trasa 2102,2 m, brak kolizji w teście bryły. Pierwszy punkt po przesunięciu na pas leży 0,587 m za zachodnią granicą. Zachowujemy eksport generatora do odbioru z 089-077. Zweryfikować zamknięcia pary jezdni na E po ResolveClosures. Raport i logi w artifacts/tile-podlaskie-090-077-s25/WYNIKI.md.
