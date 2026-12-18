# Karta 382 · podlaskie-086-079 · ADR 0768

Odbiór częściowy. Baza 3108ea6e2b, staging e15854c50a, region 3acfa921ab, graf 96f975a700, świat 3ae4edce41. Zmiany w Data/Regions/podlaskie-086-079, Data/SourceManifests/podlaskie-086-079-far-field.manifest.json, ADR 0768, STATUS.md i niniejszym raporcie. Plik nawigacji z generatora przeniesiony z game do dowodów.

## Wejścia i pomiary

Brak cache prep5, check.log exit 1. Prywatne odtworzenie z URL manifestów GUGiK i zgodnych lokalnych plików. Po wznowieniu transferów 15/15 SHA i rozmiarów zgodnych, -CheckOnly i -DetachDerived exit 0. Lokalny derived i generated. Zgodnie z receptą użyto zatwierdzonych indeksów offline zamiast ponownego ingest.py i zapytań WFS. Bez zmian pinów, kamer i końców trasy. OSM bbox PBF obejmuje zakres źródłowy. BDOT 2003 i 2013, cztery arkusze NMT 2025 bez styku roczników i fallbacku, cztery orto 2024.

Przed generacją tylko pliki authored i konfiguracja. Po niej EPSG:2180 [748299 552191 750347 554239], orto 8192², R16 2049², 0 braków, 120,84–140,07 m. High i Low po 64 GLB. Region i derived 274 pliki, 494 154 298 B. Graf 15 węzłów i 13 krawędzi. Plan → pomiar w metrach, drogi 5489,6 → 5489,606, DK66 2217,6 → 2217,64. Budynki 6 WORKING_VALUE → 6 BDOT. Eksport N→E 1110 punktów, 2219 m, 0 kolizji, przeszkód wizualnych i braków nawierzchni. Spójność dróg i ściany terenu bez usterek. Region 78,86 s, world 546,02 s, eksport 6,72 s.

## Odbiór GIS karty 382

Kotwica Z 124,43 m PL-EVRF2007-NH. DK66 2217,640 m, most 39,328 m. Graf ma po 6 węzłów na trasie w obu kierunkach. OSM 261108 potwierdza maxaxleload=10 na wszystkich trzech ways, bez tagów oneway, hgv i construction. Brak relacji zakazów. Aktualne znaki, roboty i dopuszczenie konkretnego zestawu UNVERIFIED.

Szwy E 087-079 (3 drogi) i N 086-080 (2 drogi) bez uwag w seams. Na DK66 różnice osi i wysokości 0 m, odpowiednio 138,47 i 125,36 m na szwach. S i W bez pary. Z powyższego wykazu OSM poza grafem pozostają 205225327, 223445447, 223321409 i 1537947786.

Orto 2024 potwierdza włączenia po obu stronach DK66. Przy 2322307532 widać zachodni dojazd w kierunku zabudowy, którego nie ma w grafie i podglądzie drogi. Przy 4643236092 widać wjazd, szerokość bramy UNVERIFIED. BDOT10k daje dwa domy jednorodzinne i cztery budynki gospodarcze. Bez przypisania wzorca i bez dopisania prywatnego przejazdu. Odbiór Win64 oczekuje.

## Dowody lokalne i dalszy odbiór

W artifacts/tile-podlaskie-086-079-s25 tego worktree pozostają hash.csv, products.csv, time.log, region.log, forward.log, reverse.log, world.log, export.log, osm.log, qa.log, obstacles.json, seams.md i seams.json. Pierwszy wydruk seams miał błąd CP1250, powtórzenie UTF-8 exit 0. Obejrzano detail.png i review.png z porównaniem czterech junctions oraz map QA. Źródła GUGiK i © OpenStreetMap contributors. Cztery wskazane zestawy pytest w tests.log 75 passed, 2 skipped w 65,41 s. Powtórzenie reasons.log potwierdza brak instancji świata testowego i chunków mostu dla test_world_v31.py:42 i test_hero_bridge.py:138.

Lider powinien sprawdzić dostęp do posesji, uzupełnić S/W i powtórzyć seams. Brak uzgodnienia importu Win64. Po sprawdzeniu PHONE_RUN i zajęciu slotu wykonać import, High clear i overcast, kontrolę przystanków, dominant i dojazdów z kabiny oraz przejazd w obu kierunkach przez szwy. Brak bazy playera, PNG Unity i pomiarów wydajności. High 5 GB VRAM i 256 MB tekstur WORKING_VALUE.
