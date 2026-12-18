# Karta 446 · podlaskie-108-065 · ADR 0832

**Częściowy wynik GIS. Wstrzymać import.** Baza 683e903e16, wejścia 182c8836bd, produkty do 4ff779ff9d. Zmienione pliki pod Data/Regions/podlaskie-108-065, ADR 0832, STATUS i ten raport. Dowody lokalne obok raportu w worktree, bez zapisu w głównym repo.

## Odtworzenie i pomiary

- Brak wskazanego cache prep5 (check.log, exit 1). WFS 2024 potwierdził 4 godła i URL dla obu produktów (nmt.xml, orto.xml). Odtworzono prywatny cache z URL manifestów GUGiK i odczytu PBF. Wejścia 456661939 B, 12/12 zgodnych SHA-256 (inputs.csv). CheckOnly 0. DetachDerived odrzucony przez alias junction, następnie exit 0 z zarejestrowanej ścieżki C:/kamion-wt/tile-podlaskie-108-065-s25 (stage.log). Lokalne derived i generated. Ingest offline wg recepty, zachowano sources.authored.json, bez fallbacku. Bbox OSM z przypięcia mieści się w nagłówku PBF.
- build_region --offline-index 60,94 s. EPSG:2180 [793355,523519,795403,525567], kotwica [794379,524543,180.68] PL-EVRF2007-NH. NMT 2049², 8396802 B, 174,83–184,47 m, 0 braków, jeden rocznik 2024. RGB 8192² 0,25 m, 0 braków. Daty w tytułach wykresów QA są niespójne z manifestami, używać metadanych źródeł.
- Plan 17,4978 km, graf 17,238629 km (−259,171 m, różnica zakresu do wyjaśnienia), 92 węzły, 100 krawędzi. Plan OSM 714 WORKING_VALUE, po integracji 756 (+42, 604 obrysy BDOT i 152 OSM). Wysokości 567 LoD1, 37 BDOT, 152 domyślne. Nie przypisano wzorców bez potwierdzenia funkcji.
- build_world --context --refresh-restrictions po 923,06 s exit 1 w far_field.ring_sources. Brak PRG/BDOT 6084458 m² w [795775.585,520343,798579,524676.247], całkowicie poza kaflem (world.log). Bez obejścia walidacji. High 64 GLB 501912456 B, Low 64 GLB 204108856 B. Brak far_field w world_manifest. KRTG przeniesiono z Nav do lokalnych dowodów. Slot heavy zwolniony.
- Cztery wymagane zestawy pytest 77 passed, 93,99 s, exit 0 (tests.log). Czasy, również nieudane próby, w times.log. Ponowienie seams w UTF-8 i topview po dodaniu punktów QA zakończone kodem 0.

## Drogi i wyjątki

DK66 plan 2014,0 m, graf 2013,960 m. W 492674292 [793355,525290.321,180.91] → 634770198 → 634770199 → S 634770197 [794313.263,523519,179.73]. Oba kierunki check-route po 6 węzłów, exit 0. Eksport W–S 1008 punktów, 2014,3 m. OSM unclassified, ref 66, bez tagu budowy ani zakazu hgv na tych ways, maxaxleload 8 t, notatka OSM o zamknięciu przejścia. Zero relacji zakazów w ekstrakcie. Aktualne znaki, roboty i zgodność nacisków UNVERIFIED. Bez deklaracji legalnego przejazdu.

- portals.csv zawiera W 3, E 5, S 2, N 8. S z 108-064 2/2 bez FAIL i uwag (s.md), DK66 ΔXY i ΔZ 0, szerokość ostatniego buildu 6,5 m po obu stronach, w grafie tutaj 6 m. W 107-065 (435), E 109-065 i N 108-066 bez lokalnych grafów, UNVERIFIED.
- obstacles.json 0 koliderów i 0 przeszkód wizualnych. Wszystkie 3 braki powierzchni są poza bbox, W [793353.577,525289.536] i [793354.543,525287.785], S [794311.831,523518.231]. Sprawdzić po połączeniu kafli. verify.log zawiera pomiary i 9 bram bez width/maxwidth. Szerokości UNVERIFIED.
- KRTG główna składowa 86 węzłów, 96 krawędzi. Poza zasięgiem 5 węzłów i 3 krawędzie (Polna, Stanisława Dubois). 6 lane_blind_end poza trasą przy 6580588993, 6580463051, 1792230632 i 11299146799. Ciągłość wszystkich dojazdów niepotwierdzona.
- Obejrzano cztery mapy PNG w zestawieniu contact.jpg i oba rzuty junctions. Przy cmentarzu widoczny wlot 183344296 obok torów. Na skrzyżowaniu 211939448 / 49337591 zgadza się układ ramion, w rzucie siatki nie widać wysepek i malowania z orto. Sprawdzić w playerze także wjazd gruntowy naprzeciw cmentarza. Źródła GUGiK i © OpenStreetMap contributors.

## Dla lidera

Rozstrzygnąć obsługę przygranicznego pierścienia PRG, powtórzyć build_world pod heavy i sprawdzić pełny manifest. Dołączyć kartę 435 i pozostałe szwy, zweryfikować naciski oraz dojazdy. Import Win64 po uzgodnieniu i sprawdzeniu PHONE_RUN. Brak bazy, importu, High clear/overcast, porównania przystanków i dominant z kabiny oraz pomiarów przejazdu i pamięci (High 5 GB VRAM i 256 MB tekstur WORKING_VALUE). Odbiór playera oczekuje.
