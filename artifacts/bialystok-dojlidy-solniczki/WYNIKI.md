# Dojlidy / Solniczki — odbiór częściowy offline

Gałąź tile-bialystok-dojlidy-solniczki-s25, baza c6548797a, pomiary 488057fc2. Nie włączać jeszcze jako odebranego przejazdu. Zmiany obejmują 11 plików Data/Regions/bialystok-dojlidy-solniczki (region, manifest, graf, budynki, orto, teren, końce i eksport trasy, ograniczenia, punkty QA, overrides), ADR 0380, STATUS i dowody. Pin NMT 2025 oraz trzy manifesty z bazy pozostały identyczne.

## Lokalizacja i odtworzenie

Wszystkie ścieżki względne poniżej dotyczą artifacts/bialystok-dojlidy-solniczki w tym worktree, chyba że podano inaczej. CheckOnly przeszedł dla 15 plików, 594 199 436 B. stage-tile.ps1:19 odrzuca C: (stage.txt). Nie odpinano junctionów. Prywatna kopia w lab zawiera zweryfikowane wejścia, generator i dane testowe. W związku z zakazem zapisu do katalogów wynikowych repozytorium lider musi odebrać **lab/Data/Regions/bialystok-dojlidy-solniczki/generated** (10 JSON w Git) oraz **lab/Data/raw/derived/bialystok-dojlidy-solniczki** (247 plików, 1 001 504 265 B poza Git). Nie usuwać worktree przed odbiorem. Nie kopiować całego lab do repo.

Polecenia z katalogu worktree, na pierwszym planie. Staging i indeks wykonano przed build_region. Czasy region.log (24,64 s udany przebieg) i times.txt (ostatni świat 627,26 s). Skrypt world.ps1 rezerwuje i zwalnia heavy. Porównanie 27 testów wymaga kopii testowej z fixtures.py i zachowanego gis.log.

~~~powershell
$rid='bialystok-dojlidy-solniczki'
$ev="artifacts/$rid"
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$env:KAMION_OFFLINE='1'
pwsh -NoProfile -File artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region $rid -Root $PWD -CheckOnly
& $wg -B "$ev/offline.py" stage
& $wg -B "$ev/offline.py" tools/worldgen/wave_inputs.py "$PWD/artifacts/codex-bialystok-prep-s25/wejscia" --tiles $rid --write
& $wg -B "$ev/offline.py" tools/worldgen/build_region.py --region $rid --offline-index
& $wg -B "$ev/fixtures.py"
pwsh -File "$ev/world.ps1"
& $wg -B "$ev/verify.py"
pwsh -File "$ev/gis.ps1"
~~~

## Pomiary

- Początkowo tylko pin źródeł. Po budowie bbox [781067,584959,783115,587007], kotwica [782091,585983,155.29], orto 8192², NMT 2049² bez luk, 144,96–162,34 m. 639 budynków (53 z domyślną wysokością), 220 węzłów i 222 krawędzie. SHA wejść w sha.txt, produktów w products.sha256. verify.py sprawdza manifest, oba rastry i 64 pary GLB.
- High 607 414 140 B, Low 305 447 148 B. Maksima szacowane city_outer według test_city_budget_s25.py wynoszą 1 550 215 / 2 400 000 trójkątów na route_s1042 i 546 283 / 1 050 000 na route_s0447. Zero przekroczeń. FPS UNVERIFIED.
- Trasa N→S, 25 węzłów, 1043 punkty, 2084,5 m w route_obstacles.json. Kontakt z krawężnikiem s=1514 m 1→0, przeszkody wizualne 0, próbki bez nawierzchni 7→1. Ostatni punkt pasa [−21.127,−1024.081] wypada 8,1 cm poza S. Kontrola zapór 0 podejrzanych par przed ResolveClosures. Widoki before/junctions, pass2/post.jpg, junctions, final.jpg oraz grid.jpg obejrzane. Oś główna i pętla przy n7437678829 widoczne na orto i GLB. Na N brakuje odwzorowania zachodniego wjazdu polnego, na S wschodni wlot wymaga kontroli względem nowszych danych. Czarne połówki kadrów to obszar poza kaflem.
- road_consistency 13→12 lane_blind_end, w pasie QA 0→1. Przy n14130870258 dotyczy bocznego ruchu 462223342 → 1553164315, krawężnik 18,5 m od zatrzymania. Do sprawdzenia w grze. PBF Geofabrik 2026-11-08, © OpenStreetMap contributors ODbL, brak relacji zakazów skrętu, 6 krawędzi grafu z limitami. Brak potwierdzenia aktualnego oznakowania, mas, skrajni, promienia skrętu i wjazdu na działkę. HGV UNVERIFIED.
- Cztery budżety 77/77 przed i po (120,99 i 63,11 s). Pełny GIS w kopii 5001 passed, 168 skipped, 1 xfailed, 27 failed w 4444,86 s. Po poprawce dachów powtórzono te 27 przypadków, 1 passed i 26 failed. Bez katalogu kafla w tej samej kopii 21 z nich także zawodzi, w tym brak danych DK65 i testy wymagające Git. To wyjątki kopii kontrolnej, nie dowód wszystkich błędów na main. Pełne listy w gis.log, base.log, rerun.log. Pięć dodatkowych dotyczy city_budget (pokrycie katalogu), region_catalog (dwa testy), start_clear i aktualności tile_graph.

## Integracja lidera

W seams.csv zapisano 26 punktów granicznych, N 13, E 3, S 5, W 5. Na E dwie unclassified i jedna residential, na W trzy residential i dwie service. Białostocka 256316807 [781711.546,587007] Z terenu 155,95 m, S 1527541345 [782071.371,584959] Z 153,18 m. Obie osie dwukierunkowe, model po dwa pasy. Sąsiad bialystok-dojlidy-gorne ma w tej rewizji tylko sources.authored.json. Szew pary UNVERIFIED. Po umieszczeniu produktów obu kafli we właściwych ścieżkach lider uruchamia z worktree:

~~~powershell
& $wg -B tools/worldgen/qa/seams.py --tiles "$rid,bialystok-dojlidy-gorne" --json "$ev/north.json" --md "$ev/north.md"
~~~

Sprawdzić oba kierunki, oznakowanie, pasy, Z jezdni, pobocza oraz zapory. Uzupełnić region_menu, region_catalog, build_regions, route_links i tile_graph, powtórzyć GIS. Import Win64, PHONE_RUN, VQA High clear/overcast i przejazdy oczekują na lidera. Nowy kafel bez bazowej sceny. Nie zmieniano wspólnych rejestrów i nie publikowano nawigacji.
