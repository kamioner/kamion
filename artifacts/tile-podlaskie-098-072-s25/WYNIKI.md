# Boćki · podlaskie-098-072 · ADR 0438

Etap GIS i świat gotowe. **S19 wyłącznie jako kontekst do decyzji lidera.** Brak dopuszczonego przejazdu od 099-072 w przypiętym OSM. Trasa testowa DK19 nie łączy się z S19 na tym polu. Odbiór szwów i playera oczekuje.

## Przebieg 14.12.2026 CET

Baza 4a4f4f583, staging 7899aa34a, region 302160fdd, QA cf3d4f41a, ADR 0f3e48a71, check 91c9e9ed0, świat 57322763c, testy i manifest 30dfe9e3a. Zmiany produktowe w files.txt. Tylko własna gałąź. Start 19:01:22, build_region 19:01:51–19:03:29, po oczekiwaniu na heavy świat 21:39:12–21:56:50 (wewnętrzny licznik 946,4 s), koniec testów 21:58:18. Sloty zwolnione.

stage-podlasie.ps1 -DetachDerived potwierdził rozmiary i SHA 12 plików. Prywatne katalogi, ingest offline zgodnie z receptą na gotowych manifestach lidera, bez odpytywania WFS i ponownego pobrania. SHA i bajty w sha256.txt, build_manifest.json i generated/world_manifest.json. OSM podlaskie-261108 SHA256 0ff26cd42f175a571c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d. GUGiK 2003, cztery arkusze NMT 2025 i cztery orto 2024. EPSG:2180 [772875,537855,774923,539903], Z kotwicy 137,47 m PL-EVRF2007-NH. R16 2049² bez luk 8 396 802 B, orto 8192² 16 931 905 B. Prywatne derived tego ID 847 298 558 B. Przed generacją tylko sources.authored.json. Po generacji High 64 GLB 540 466 520 B, Low 64 GLB 224 427 544 B. Wszystkie rozmiary i SHA zgodne.

## Drogi i szwy

Plan 18 507,9 m, graf 18 344,810 m (−163,090 m, przyczyna UNVERIFIED). KRTG 109 węzłów, 125/125 krawędzi, 7 poza zasięgiem głównej składowej. KRTG zachowuje geometrię zamkniętych dróg. Nie potwierdzono blokady w playerze. Plik bytes przeniesiony z Nav do prywatnych dowodów. Brak relacji restriction na drogach grafu.

- S19 plan 1463,2 m, graf 1463,187 m. E→S 753,857 m, S→E 709,330 m. Po filtrze access=no 0/4 krawędzi, bez wyjątków HGV. OSM motorway bez construction, orto pokazuje budowę. Stan bieżący UNVERIFIED. Brak *_link, 20 krawędzi service, w tym zamknięte 1417885013 i 1417885017.
- DK19 plan 2142,1 m, graf 2142,144 m w obu kierunkach. Limit osi 11,5 t, brak zakazu HGV w odczytanych tagach. Check N→W 23 węzły, eksport 1072 próbki, 2142,97 m. Trzy próbki na N do 1,639 m za polem i dwie na W do 1,359 m. Bez samodzielnego startu do odbioru granic.
- Jednostronne pomiary E N Z w metrach, Z z najbliższego węzła NMT. E 099-072 (774923 538487,150 140,34) i (774923 538528,708 140,60). S 098-071 (774585,351 537855 137,68) i (774601,631 537855 138,13). N 098-073 (774197,301 539903 153,29). W 097-072 (772875 538546,559 141,70). Wszystkie 22 końce w audit.log. Przeszukano region.yaml, zero wspólnych boków z gotowymi regionami w bazie. Bez dwustronnego pomiaru.
- Oś DK19 bez przecięć z obrysami. Skrajnia 26 579 sprawdzeń, po korektach 0 naruszeń. Ściany terenu >0,15 m 0. Poza trasą 4 lane_blind_end i 1 marking_off_carriageway, szczegóły w generated/road_consistency_qa.json. Na trasie 0. Cztery wymagane zestawy pytest 75 passed, 2 skipped w 82,36 s.

## Zabudowa i kontrola obrazu

Boćki 0024035. Plan OSM 1110, wynik mieszany 1140 (+30). BDOT 1031 centroidów i 1043/1043 przecinających obrysów według ID, dodatkowo 97 OSM. Grabarka 0024064 (9) i Zarzecze 0024070 (136) to części wsi, WORKING_VALUE z planu, bez niezależnej granicy do ponownego liczenia. Pełność względem wszystkich dachów orto UNVERIFIED. Generator rozdzielił 593 shed, 396 house, 129 office, 3 block, 19 hall. Typologia research/podlasie/wies i miasteczka w ADR. Nie potwierdzono indywidualnych brył świątyń.

Obejrzano map.png (turkus BDOT, pomarańcz OSM, czerwony zakaz, żółte pozostałe osie), detail.png (orto i nakładka kolejno cerkiew, kościół, łuk DK19, serwis S19), stops.png i glb.png (rzut wybranych siatek High, żółta trasa). Obie świątynie trafione w obrysy. Zwarta zabudowa północy, przerwy między zagrodami i pola na południu widoczne na rzucie. Cztery punkty OT_OIKM_P, dwa przy poboczach na zachodzie i dwa przy zatoce i przejściu w centrum. Brak węzłów bus_stop w wycinku OSM. Generator raportuje 3 bus_stop i 3 wiaty różnych typów. Do sprawdzenia przypisanie w playerze. Orto nie rozstrzyga wyposażenia wszystkich stanowisk.

## Odbiór

Logi stage, build, osm, audit, check, world, export, tests, verify i times obok raportu. Skrypty pomiarowe osm.py, audit.py i verify.py przez wgpy.cmd. Bez bazowego świata tego ID. Brak uzgodnienia importu Win64, bez Unity, visual-qa High clear/overcast, przejazdu i pomiarów VRAM oraz tekstur. Lider powinien rozstrzygnąć kontekst S19 i sprawdzić dostęp w KRTG, po integracji wykonać poniższą komendę przez wgpy.cmd, następnie uzgodnić import po PHONE_RUN i zweryfikować próbki na granicach oraz budżety.

    tools/worldgen/qa/seams.py --tiles podlaskie-098-072,podlaskie-099-072,podlaskie-098-071,podlaskie-097-072,podlaskie-098-073 --json seam.json --md seam.md

© OpenStreetMap contributors, ODbL. Orto, NMT i BDOT10k GUGiK.
