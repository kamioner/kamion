# Skorupy — przekazanie offline, 12.12.2026

Gałąź tile-bialystok-skorupy-s25. Świat wygenerowany, odbiór przejazdu otwarty. Nowy kafel bez bazowej sceny. Przed wznowieniem istniały pin, staging i lokalne indeksy, bez gotowego grafu ani świata. Merge main do gałęzi w 1b7a5da77 zachował indeksy lidera i pin 2025.

## Produkty i odtworzenie

- Data/Regions/bialystok-skorupy obejmuje region, manifest, teren, ortho, graf 702 węzły / 784 krawędzie, 3638 budynków, 28 ograniczeń, trasę, kamery i kontrole, overrides oraz generated. Ponadto manifest far-field w Data/SourceManifests, Nav/bialystok-skorupy_route.bytes z .meta, ADR 0361, STATUS i dowody. Brak zmian konfiguracji wspólnej przez wykonawcę.
- CheckOnly ponownie 15 plików, 605046035 B. Po stagingu i wave_inputs z WIP użyto KAMION_OFFLINE=1 i wgpy.cmd -B -u tools/worldgen/build_region.py --region bialystok-skorupy --offline-index (218,71 s, region.log). build_region.log jest śladem przerwanej pierwszej próby. Polecenia i czasy kolejnych etapów w times.txt. Build świata 02:08:24, eksport 20,33 s. Slot zwolniony.
- wgpy.cmd -X utf8 -B artifacts/bialystok-skorupy/audit.py zweryfikował 135 SHA (sha256.txt), bbox z ADR, ortho EPSG:2180 8192², NMT 2049² bez braków, 132,0–159,3 m. Prywatne Data/raw/derived/bialystok-skorupy ma 270 plików i 1442465154 B. High 64 GLB / 927066032 B, Low 64 / 422519964 B. Zachować worktree do przejęcia derived.
- Testy budżetowe 75 PASS, 2 SKIP, 0 FAIL. Dodatkowe testy seam_z, seams_0224 i seam_service_road_s25 dały 58 PASS. Pełnego tests/gis nie uruchamiano ze względu na zapisy innych regionów. Brak ustalonej listy wyjątków bazowych dla całego zestawu.
- Szacunek mesh_budget bez occlusion culling przekracza robocze górne progi docs/06 w 9/22 kadrach High (maks. 3171944 trójkąty wobec 2 mln) i 11/22 Low (1252177 wobec 600 tys.). FPS UNVERIFIED. Spójność poza trasą wymaga kontroli 40 zakończeń pasów i 2 strzałek. Na trasie 0 zgłoszeń spójności. Sześć ścian terenu powyżej 0,15 m, najwyższa 1,128 m przy lokalnym E/N 143,9 / 960,6.

## Przejazd i szwy

- Check-route 51 węzłów, eksport 1308 punktów, 2616 m w logu, łamana 2615,4 m. W → N przez Ciołkowskiego, Baranowicką, Szosę Baranowicką i Sulika. W 8 przypadkach zgodności from_way i via_node trasa omija zakazany to_way. Źródło podlaskie-261108.osm.pbf, © OpenStreetMap contributors ODbL. Znaki, naciski, rzeczywiste skrajnie i legalność HGV UNVERIFIED.
- 0 colliderów, 0 przeszkód wizualnych, 0 podejrzanych par zapór. Dwie próbki bez nawierzchni w GLB wymagają sprawdzenia przed odbiorem. Indeks 1005 na w1363062515 przy E/N 782928,565 / 592852,664 leży 0,056 m od najbliższego trójkąta w rzucie XY. Indeks 1307 na w263787044 wychodzi 1,704 m za N, od powierzchni dzieli go 1,551 m w XY. Nie przycinano eksportu ręcznie.
- 12/12 punktów z karty w tolerancji 0,006 m (audit.txt podaje way, E, N, Z, pasy, oneway, czy węzeł jest początkiem). W z Mickiewicza 18 dróg, 0 FAIL/UWAGA, 2 wiersze przejścia w180542546 6→6,25←6,5 m. Wlot trasy 8,5 m, Z 142,29 m po obu stronach. S z Dojlidami-Kolonią 6 dróg, 0 FAIL/UWAGA, 1 przejście w484612099 z korektą osi 0,25 m. south.py czyta archiwum a673380a4 do lokalnego snapshot. N Pieczurki bez grafu w sprawdzonym main, E poza planem. Oba UNVERIFIED.
- Obejrzano cztery PNG QA i siedem par ortho–GLB (maps.jpg, preview.jpg, junctions). Zachodnie rondo i rozdzielenie jezdni na N odpowiadają układowi ortho. Na wschodzie widoczna różnica kształtu wyspy na dojeździe do ronda. Czarny pas przy N/S to granica pola. Rzut drogowy nie rozstrzyga prześwitów ani wyglądu sceny.

## Plac pozostaje nieaktywny

W grafie brak nazwy Przemysłowa. Odczyty OSM HTTP 200 w osm-candidates-current.json potwierdzają tylko landuse=industrial. Odległości dotyczą wskazanych punktów wewnętrznych, nie bram. Audyt dojścia z W uwzględnia jednokierunkowość, bez zakazów skrętów i gabarytów.

- 236012465 v11. Orto pokazuje zabudowane podwórza i wąskie przejazdy. Najbliższa service w618614144 w odległości 38,93 m nieosiągalna w tym grafie z W.
- 235062026 v9. Na ortho rozległy otwarty plac, układ dojazdu i parkingu w GLB odbiega od zdjęcia. Do końca krawędzi w481556115 można dotrzeć po 1395,19 m, oś 50,24 m od punktu. Mniejszy promień okręgu przez trzy kolejne punkty osi 154,51 m opisuje łuk drogi, nie skręt do bramy. Kandydat do dalszych pomiarów.
- 760002114 v2. Hala i pas utwardzony na ortho, najbliższa Pozioma w1378354929 w odległości 70,22 m, brak potwierdzonego wjazdu do hali. Dla wszystkich trzech promień skrętu przy bramie, obwiednia naczepy i dostęp HGV UNVERIFIED.

## Lider

Przejąć prywatny derived przed usunięciem worktree. Sprawdzić próbkę 1005, a po udostępnieniu Pieczurek uruchomić wgpy.cmd tools/worldgen/qa/seams.py --tiles bialystok-skorupy,bialystok-pieczurki i sprawdzić próbkę 1307. Po odbiorze zintegrować region_menu, region_catalog, build_regions, route_links, tile_graph, KNAV/KRTG i licencje. Import Win64, PHONE_RUN przed Unity, VQA High clear/overcast po imporcie i jazda w dozwolonych kierunkach oczekują na lidera. Brak renderów Unity i pomiaru playera.
