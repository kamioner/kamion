# Podlaskie 070-090 • karta 21 • ADR 0406

GIS i prywatny świat gotowe. Odbiór Win64 oczekuje. Baza cb5198bcf, staging c90093f04, GIS 396cc86e5, trasa 74dd7d039, eksport 012dd63cf, testy 8638fd4fd. Start 14.12.2026 16:27:47 CET. Kontrola 2,72 s, build_world 560,02 s, eksport 3,58 s bez kolejki. Osobny czas ingestu UNVERIFIED.

## Dane i wynik

Na wejściu tylko sources.authored.json w regionie. stage-podlasie.ps1 -DetachDerived potwierdził rozmiar i SHA 12 plików w tym 4 ASC 2025 i 4 TIFF 2024. Wykorzystano zatwierdzone indeksy lidera i build_region --offline-index zamiast ponownego pobrania WFS. SHA produktów w SHA256.txt, wejść w manifestach i build_manifest.json. Brak własnego zapytania WFS. Orto wyłącznie do QA. © OpenStreetMap contributors, ODbL, Geofabrik 261108. GUGiK BDOT10k 2014 (kod powiatu), NMT, ortofoto.

- Bbox EPSG:2180 [715531,574719,717579,576767]. NMT 2049², 0 braków, 109,40–134,50 m, Z kotwicy 128,08 m. Orto 8192², 0,25 m.
- Plan 10,0039 km, graf 10,003923 km, 57 węzłów i 52 krawędzie, KRTG 52/52. DK63 i DK66 wspólne 291,688 m. S8 1481,138 m. 19 service, 0 motorway_link/trunk_link. Bez łącznicy między jezdniami i drogami lokalnymi. Obie jezdnie czynne wg PBF, po dwa pasy jednokierunkowe, toll:hgv=yes, maxspeed:hgv=80, maxaxleload=11,5 t, brak zakazu HGV i tagu budowy. Graf ogólny ma 120, nie stosować jako limitu HGV. Stan bieżący poza datą źródeł UNVERIFIED.
- E→S 190633581 z (717579,575123.708,133.75) do (716944.032,574719,129.29), 752,979 m. S→E 190633575 z (716964.901,574719,129.38) do (717579,575110.275,133.74), 728,159 m. Różnice N do planu +0,008 i −0,025 m. Powrót sprawdzony kierunkiem krawędzi, bez osobnego eksportu. E s8-zambrow-23 definition_only. S 070-089, W 069-090 i N 070-091 bez grafów w bazie. Wszystkie punkty graniczne w audit.log. Z i ciągłość między produktami UNVERIFIED.
- Eksport E→S 377 próbek, 753 m. route_obstacles 0 kolizji, przeszkód wizualnych i braków powierzchni. edge_closures_check 0 par podejrzanych. Osobny road_consistency_qa wskazuje lane_blind_end na 97648217 i 97643078 oraz obstacle_in_lane na 190633581 (lokalnie 389,56 / −1023,90, what=none, on_route=false). Sprawdzić ostatnie 0,1 m przed szwem S z aktywnym sąsiadem. Nie usuwać zapór na podstawie samego raportu.
- 0 → 64 GLB High (456 560 184 B) i 64 Low (170 356 248 B). Szacunki z 11 kamer, maksima High 1 191 415 i Low 264 961 trójkątów, 0 powyżej 2 mln i 600 tys. Testy budżetowe 75 passed, 2 skipped, 96,57 s. Bez pomiaru VRAM, tekstur i czasu klatki.

## Kontrola wizualna

BDOT 327 przecinających pole → 327 w generatorze, 318 centroidów w polu zgodnie z planem, 9 za granicą. Dodatkowo 22 OSM (21 centroidów w polu), razem 349. Podział wg miejscowosci.csv WORKING_VALUE, bez ponownego przecięcia z granicami SIMC. Cieciorki 1, Klimasze 41, Konopki-Jabłoń 4, Nagórki-Jabłoń 245, Poryte-Jabłoń 8, Pruszki-Jabłoń 0 (część miasta), Zambrów 19. Nie dodawać części do miasta. Zgodność liczebna dla całego pola. Kompletność każdego adresu i każdej wsi na orto UNVERIFIED.

Obejrzano buildings.png (BDOT turkus, OSM żółty), gis.png i top.png (22 zestawienia orto i GLB). Na zachodzie pas zagród wzdłuż drogi, w środku przerwy między siedliskami, przy S8 otwarte pola i las. Widoczne drogi obsługi przy zbiornikach. Wzorcem są zagrody z zapleczem z research/podlasie/wies i peryferie z miasteczka. Wśród 349 obiektów 192 gospodarcze i 121 jednorodzinnych. Na obu szwach widoczne odrębne jezdnie. Dwie próbki DK63/66 mają mediany przesunięcia 1,62 i 0 m. Bez przesuwania osi na podstawie małej próby.

BDOT OIKM_P zawiera 3 przystanki, współrzędne w stops.log. Na stops.png pierwszy przy poboczu DK, pozostałe przy drodze między posesjami. Wiaty i czynność UNVERIFIED. Brak odpowiadających punktów w sprawdzonych tagach OSM. Brak funkcji kościoła lub cerkwi w obrysach i jednoznacznego obiektu na podglądzie. OIOR_P ma 5 figur, kapliczek lub krzyży. Bez dopisywania POI.

## Przekazanie

Logi obok raportu. Prywatne GLB w Data/raw/derived/podlaskie-070-090 tego worktree. Izolowana kopia generatora w katalogu private obok raportu zawiera Data/Regions/podlaskie-070-090/generated, KRTG i docs/reports/map. Nie kopiować całego private z dowiązaniami. Zmiany obejmują pliki regionu, manifest far-field, ADR 0406, STATUS.md i dowody. Brak bazy visual-qa i uzgodnienia importu. Lider po dołączeniu sąsiadów sprawdza PHONE_RUN, zajmuje heavy i importuje Win64. Wykonać High clear i overcast, oględziny PNG, przejazd w obu kierunkach z kontrolą streamingu, oznakowania i kolizji, pomiar względem WORKING_VALUE 5 GB VRAM i 256 MB tekstur.
