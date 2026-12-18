# podlaskie-089-153 · karta 510 · ADR 0896

18.12.2026. Wynik warunkowy. Odbiór playera oczekuje. Baza 5084f5f0ae, git merge main bez zmian. Produkty regionu 2d807d584a, 27cf5e8b3e i 677ce53ff2. Fizyczny katalog tej samej gałęzi na D, wejście przez dowiązanie na C odrzucone przez staging. Wszystkie ścieżki dowodów są względne do katalogu raportu w worktree. SHA256.csv zawiera rozmiary i skróty produktów oraz dowodów lokalnych. Pliki binarne i logi pozostają lokalne.

## Dane i pomiary

- CheckOnly i DetachDerived z prep6 zakończone kodem 0, 15 plików po SHA, BDOT10k i LoD 2012/2063. check.log, stage.log (pierwsza próba), stage2.log. Prywatne katalogi raw/derived i generated. Ingest rc=1 z komunikatem accepted offline index, zgodnie z nim build_region --offline-index rc=0. Bez fallbacku. OSM 261108 SHA256 0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d. Zakres ekstraktu w sources.authored.json. Czasy i kody w times.txt, drive2 zastępuje nieudaną próbę drive.
- EPSG:2180 [754443,703743,756491,705791], kotwica [755467,704767,187.01]. NMT 2025 2049², 171,83–220,70 m, brak pustych próbek. Orto 2024 8192² po 0,25 m, brak pustych pikseli. Plan 16 109,2 m → graf 16 046,614 m, 145 węzłów i 144 krawędzie. S61 1657,4 → 1657,366 m. Budynki OSM 161 WORKING_VALUE → 195 obiektów generatora z innym zestawem źródeł.
- Brak bazowego świata. build_region 85,67 s, build_world --context --refresh-restrictions 722,04 s, eksport 12,99 s. Derived 739 515 087 B. GLB High 64 / 467 844 920 B, Low 64 / 190 626 048 B. Ściany terenu powyżej 0,15 m 0, violations_after 0. Dziewięć lane_blind_end poza trasą. Plik nawigacji z automatycznego eksportu przeniesiony z game do dowodów. Slot heavy zwolniony w finally.
- tests.log, wymagane cztery moduły pytest przez wgpy.cmd, 75 zaliczonych, 2 pominięte w 106,27 s.

## Drogi i wyjątki

- boundary.csv zawiera wszystkie 24 przecięcia osi grafu. S61 374586854 S (755951,490 / 703743) → E (756491 / 703751,342). 538053324 E (756491 / 703764,228) → S (755373,426 / 703743). SE i ES JSON oraz logi, --check-route po 4 węzły. Obie czynne wg OSM motorway, oneway=yes, maxaxleload 11,5 t, opłata HGV, brak jawnego zakazu HGV na osiach, maxheight=default. Brak relacji restriction w eksporcie. Faktyczne znaki i bieżące roboty UNVERIFIED. Cztery krawędzie PA 24 access=no. Brak dostępnego węzła S/DK w polu.
- route_start E→S 1117,8 m, 559 punktów. route_obstacles.json High 0 kolizji, 0 wizualnych, ostatnia próbka bez powierzchni (755373,325 / 703745,248), locate.log. Nie skracano trasy. edges.log rc=1 przed ResolveClosures, W i N przecięcia zamknięć, E odstęp 0,24 m między zamknięciami S61. Sprawdzić w playerze.
- seam.md S 089-152 cztery drogi, east.md E 090-153 osiem, 0 FAIL i UWAGA, NMT 2025 po obu stronach. E w1466305498 przejście osi 0,25 m na 9,4 m. Brak pełnego porównania GLB sąsiadów. W 088-153 i N 089-154 bez grafów w tej rewizji.
- Obejrzano view.png, zestawienia junctions i drive.png. Lokalny krzyż dróg na S odpowiada orto. W modelu na S61 widoczne otwarcia w pasie rozdziału przy PA 24, sprawdzić blokadę nawigacji. Niektóre krótkie zjazdy polne przy drodze równoległej niewidoczne w GLB. Wyniki automatycznego dopasowania w podlaskie-089-153_qa.json, bez przesuwania osi na podstawie samego kontrastu pikseli.
- drive.py i drive2.log, po wyłączeniu access=no 38 z 40 krawędzi driveway w największej składowej, dwie w osobnych składowych dochodzących do szwu. Test nieskierowany. BDOT wskazuje 3 m drogi w164014956. Prześwity bram UNVERIFIED. Brak indywidualnego potwierdzenia funkcji i obrysów zagród, bez autorskich podmian typologii.

## Odbiór lidera

Po uzgodnieniu importu sprawdzić PHONE_RUN i slot heavy, połączyć S i E, sprawdzić ostatnią próbkę i zamknięcia, uzupełnić W/N. Brak uzgodnienia Win64 i bazy przed. High clear/overcast, porównanie przystanków, bram i dominant z kabiny oraz pomiar szwu VRAM i tekstur oczekują. 5 GB i 256 MB to WORKING_VALUE. PNG GIS nie dokumentują renderingu Unity.
