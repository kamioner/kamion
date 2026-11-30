# Przegląd scaleń z 30 listopada od 15:00

Stan 50adb16c4. Siedem scaleń pierwszego rodzica. Kod i definicje pochodzą z bffc4be0c, 50adb16c4, a2e6da249 i 9b044b132. Pozostałe trzy scalenia dostarczają raporty i materiały pomiarowe.

## P1 — fala 19 może wygenerować kafle z innych danych niż zatwierdzone

`artifacts/regen-wave-19-s25/chain.ps1:19` uruchamia zwykły ingest dla każdego nowego kafla. Plan w `Data/Plans/d67-etap1/PLAN.md:50` przewiduje regionalne manifesty ze zweryfikowanego cache. Ingest ponownie wybiera serie na podstawie WFS i szuka plików pod identyfikatorem regionu. Pliki z manifestu zbiorczego mają inne ścieżki, a ich SHA nie uczestniczy w tym wyborze (`tools/worldgen/ingest.py:54`, `tools/worldgen/sources.py:123`). Brak sieci zatrzyma pracę mimo lokalnego pokrycia. Nowsza seria spełniająca filtr może zmienić wejście względem odbioru.

Reprodukcja bez zapisu danych: załadować `. ./artifacts/regen-wave-19-s25/common.ps1`, wykonać `Assert-Inputs` i policzyć istniejące `Data/SourceManifests/<tile>.gugik-availability.json` dla `$newTiles`. Kontrola przeszła, obecnych indeksów 0/14. Dla dowolnego arkusza porównać pole local_path manifestu zbiorczego z katalogiem docelowym ingest. Przed startem fali sprawdzić, czy build_region odczyta dokładnie zaakceptowane pliki z regionalnych manifestów, po SHA.

## P2 — kolejka akceptuje częściowe NoData po build_region

`artifacts/regen-wave-19-s25/chain.ps1:24` przechodzi do budowy świata na podstawie kodu wyjścia. Przy pojedynczej luce poza kotwicą build_region zapisuje liczbę braków w terrain.json, a kodowanie R16 zastępuje NaN zerem (`tools/worldgen/build_region.py:85`, `tools/worldgen/terrain.py:80`). W tym miejscu powstaje wysokość offset_m. Pokrycie bbox arkuszami nie wykrywa dziury wewnątrz rastra. Scenariusz dotyczy wejścia z luką, obecność luki na planowanych kaflach pozostaje UNVERIFIED.

Reprodukcja w pamięci: przez wgpy.cmd wywołać `from tools.worldgen.terrain import encode_u16; import numpy as np; print(encode_u16(np.array([[120., np.nan], [121., 122.]])))`. Próbka braku ma kod 0 i dekoduje się do 119 m. Sprawdzić kolejność build_region → Invoke-WaveBuild oraz brak odczytu missing_samples między nimi.

## P2 — raport szwów z FAIL pozwala ukończyć final.ps1

`artifacts/regen-wave-19-s25/final.ps1:18` sprawdza kod wyjścia audytu. `tools/worldgen/qa/seams.py:749` zwraca 0 także przy dodatnim fail_rows. Kontrola korytarza sprawdza kolejność portali, stronę i odległość. Szew o poprawnym portalu i niezgodnym profilu jezdni może więc przejść końcową komendę. Reprodukcja statyczna: prześledzić wartość summary.fail_rows > 0 od wydruku w seams.py do Invoke-WaveStep. JSON trafia na dysk, a final.ps1 nie sprawdza tej wartości.

## P2 — derive pomija zakręty trasy

`tools/worldgen/regions.py:1108` oblicza zakres z punktów start/via/end dla każdego regionu z endpointami, także już wyeksportowanego. Na Krywlanach oba końce leżą na tej samej krawędzi. Polecenie `wgpy.cmd tools/worldgen/regions.py --derive bialystok-krywlany` podaje zerową szerokość trasy. W route_start.json po dodaniu origin.x droga sięga 438,6 m na zachód od raportowanego minimum. Skutkiem są błędne marginesy i sugerowany środek. Dokładne wartości zapisano w derive.txt i route-bounds.txt. Problem dotyczy diagnostyki, polecenie nie zapisuje bbox.

## P2 — standardowy import PowerShell nie przekazuje wariantu A

`scripts/import-region.ps1:79` buduje zamkniętą listę argumentów. Reprodukcja bez Unity: sprawdzić `(Get-Command ./scripts/import-region.ps1).Parameters.Keys` oraz tablicę unityArgs. Brak CityBudget, więc tą drogą nie można odtworzyć A. Bezpośrednie wywołanie importera Unity z dwoma argumentami `-cityBudget A` działa na etapie budowy sceny (EditorTools.cs:14, WorldSceneBuilder.cs:72). compare.ps1:21 używa właśnie tej ścieżki. W archiwalnym raporcie Bojary High, route-s0204, A → B to 2 463 067 → 2 312 654 trójkątów siatek i 1838 → 1807 estymowanych wywołań rysowania.

## P3 — raport importera omija kamery utworzone po pomiarze

`game/Assets/_Project/World/Import/WorldSceneBuilder.cs:195` zbiera kamery przed dodaniem cab-gate, truck-at-gate, kamer krawędzi i ciężarówki (wiersze 211–217). Macierz importu nie może wskazać którejkolwiek z nich jako najdroższej. Reprodukcja: wyszukać cab-driver w A/bojary/clear/stats.txt i A/bojary/bialystok-bojary-High.txt pod artifacts/codex-city-budget-b-s25. Kamera jest w pierwszym raporcie, w drugim jej brak. Dotyczy raportu importera, osobny przebieg playera mierzy własną kamerę.

## Kolizje, oznakowanie i audio

WorldSceneBuilder.cs:421 usuwa plots i furniture z listy rendererów jednego zakresu LOD. BuildChunkCollision działa oddzielnie (wiersz 437), podobnie jak BuildPropColliders i BuildBarriers (90–91). Znaki pionowe sign_post i plate_* trafiają do instancji (furniture.py:814,847), oznakowanie poziome i rail_crossing pozostają w tabelach obu tierów. Geometria liniowa barier w warstwie furniture znika wcześniej, więc dla tych barier zmienia się odległość widoczności. Ocena czytelności podczas jazdy wymaga playera.

VehicleAudioImporter porównuje zawartość WAV przez SHA-256, brak manifestu zgłasza wyjątkiem, a build-lab wymaga znacznika OK i kodu 0. Przegląd statyczny nie wykazał regresji tej ścieżki. Macierz playera oznacza brak pomiaru dla pary region/tier jako UNVERIFIED. Estymator chunków liczy geometrię w jednym przejściu, bez instancji znaków.
