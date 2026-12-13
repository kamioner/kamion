# Białystok – Antoniuk, 12.12.2026

**Świat wygenerowany offline. Odbiór warunkowy.** Wymagana integracja katalogów, optymalizacja Low i kontrola przejazdu. Baza 9eadcb402 po fast-forward main na gałęzi zadania. Bez push. Lista zmian w files.txt.

## Dane i odtworzenie

Wcześniej tylko pin i manifesty wejść. CheckOnly i prywatny staging zweryfikowały 15 plików (614 182 637 B). Pole EPSG:2180 [774923,593151,776971,595199], kotwica [775947,594175,123.72], NMT 2025 PL-EVRF2007-NH 2049² bez braków, orto 8192². Graf 1307 węzłów i 1558 krawędzi. Budynki źródłowe 2464. KRTG 50 relacji OSM, 39 odwzorowanych i 11 bez mapowania. Kontrola SHA 194/194 (128 GLB, 64 pliki instancji, orto i wysokości). High 64 chunki 1 048 979 172 B, Low 64 chunki 379 645 492 B. Prywatne produkty pozostają w E:/kamion-wt/tile-bialystok-antoniuk-s25/Data/raw/derived/bialystok-antoniuk. Zachować przed usunięciem worktree.

~~~powershell
$rid='bialystok-antoniuk'
$p='artifacts/codex-bialystok-prep-s25'
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
pwsh -NoProfile -File "$p/stage-tile.ps1" -Region $rid -Root (Get-Location).Path -CheckOnly
pwsh -NoProfile -File "$p/stage-tile.ps1" -Region $rid -Root (Get-Location).Path
$env:KAMION_OFFLINE='1'
& $wg tools/worldgen/wave_inputs.py "$p/wejscia" --tiles $rid --write
& $wg tools/worldgen/build_region.py --region $rid --offline-index
~~~

Region 99,59 s. Polecenia i czasy dalszych przebiegów w runs.txt, pod blokadą heavy dla build_world i testów. Świat 8547,03 s → 7945,14 s. Logi końcowe world2.log, finalaudit.log, budget.log i route_obstacles.json. Pierwsze junction zakończyło się brakiem punktów QA, powtórzenie po ich dodaniu w views.log. Widoki junctions z pierwszej generacji, przed korektą trasy. GIS po przebudowie w gis2.jpg. Skan i kontrolę sum wykonano po przebudowie.

## Trasa i porównanie obrazów

- Wariant v1 miał 38 węzłów, 989 punktów i 1976,9 m. Skrót przez Promienną i Konduktorską. Pierwsza próbka poza powierzchnią. Po korekcie według ADR 0363 jest 27 węzłów, 1034 punkty i 2067,3 m po pasie. Hetmańska → Zwycięstwa → Solidarności → Dąbrowskiego. Skan High ±1,2 m od linii, wysokość 0,35–3,8 m. Kolizje 0 → 0, wizualne 0 → 0, braki nawierzchni 1 → 0.
- Osobny road_consistency_qa.json ma 145 wskazań. Na odcinkach trasy 7 arrow_no_exit, 3 lane_blind_end, 1 obstacle_in_lane na w623784294, pas 0, lokalnie [1023.98,-516.2], what=none. Skontrolować przy szwie E. Ściany terenu powyżej 0,15 m w 22 miejscach, maks. 0,37 m.
- Obejrzano mapy GIS i pięć par orto–GLB. Wyspa węzła Hetmańskiej ma bardziej kanciasty obrys, wloty i rozdzielenie jezdni widoczne. Na N i W widoczne obie jezdnie. Przy wschodnim wiadukcie widać różnicę między parkingiem w geometrii a korytarzem torów na orto. Sprawdzić warstwy w 3D i drogi serwisowe 274294111/274294098. Po stronie SW odwzorowanie placów jest niepełne.
- Dla punktu way 226926361 najbliższa serwisówka 279615323 leży 41,05 m od punktu, bez potwierdzenia wjazdu. Przy 226927104 najbliższe 211188742 i 591635106 mają access=private. Nie otwierać zlecenia. Odległości dotyczą punktów z karty, nie bram. Promienie skrętu, legalność HGV, aktualne ograniczenia i znaki UNVERIFIED. Użyto przypiętego PBF podlaskie-261108 i orto GUGiK, bez niezależnej aktualizacji terenowej.

## Szwy, testy i decyzje lidera

24/24 przecięcia z karty odpowiadają końcom krawędzi (do 0,005 m po zaokrągleniu). Raporty seam-*.md z pierwszego buildu. Maczka 23 drogi, 0 FAIL, 2 UWAGA na w25899430 (0,101 i 0,144 m na łańcuchu 5,1 m). Bacieczki 15 dróg, 0 FAIL i 0 UWAGA. Po 6 PRZEJŚĆ. Brak grafów Bema i Sienkiewicza w bazie. Po integracji powtórzyć dla czterech sąsiadów polecenie & $wg tools/worldgen/qa/seams.py --tiles "$rid,$neighbour" --json "artifacts/$rid/seam-$neighbour.json" --md "artifacts/$rid/seam-$neighbour.md".

- Cztery wymagane pliki testowe 75 OK, 2 pominięte z powodu braku bazowych instancji i chunków. Dodatkowe GIS 40 OK, 3 pominięte. Pełny GIS w prywatnym archiwum kodu bez surowych danych bazowych po uzupełnieniu zależności kolekcji (gis-all.log) 4999 OK, 168 pominiętych, 1 xfail, 24 błędy. Spośród nich 19 powtarza się na bazie w takim samym archiwum (base-failed.txt, baseline.log). Pięć nowych w new-failed.txt dotyczy katalogu i tile_graph.
- Po dodaniu do katalogu uwzględnić dodatkową bramkę test_city_budget_s25.py. Profil city_dense (2433 budynki wg subtypes). Szczyt High 3 281 689 / 3 600 000, Low 1 583 421 / 1 550 000. Jedna z 17 kamer Low, route_s0148, przekracza limit o 33 421. Drogi kosztują tam 1 026 430 trójkątów. Potrzebna optymalizacja geometrii Low w generatorze i ponowny pomiar. Dla wcześniejszych hipotez docs/06 (2 mln i 600 tys.) przekroczenia po 6/17, bez pomiaru FPS.
- Lider dodaje ID bialystok-antoniuk i etykietę Białystok – Antoniuk do region_catalog, region_menu oraz build_regions, odświeża tile_graph i route_links, łączy osobno obie jezdnie. Rejestr regions.py już zawiera kafel. Powtórzyć testy integracji. Brak importu Unity, KNAV i VQA Win64. KRTG bez nowego .meta do zaimportowania. Po PHONE_RUN i zajęciu slotu wykonać import, High clear/overcast przed i po u sąsiadów oraz po na nowym kaflu, sprawdzić streaming, zapory, przejazd zestawem i znaki. Nie zatwierdzać grywalności przed tym odbiorem.
