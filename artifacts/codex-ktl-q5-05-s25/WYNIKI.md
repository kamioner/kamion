# Q5-05 • pokrycie KTL2

Odbiór funkcjonalny sekcji 3 przeszedł w playerze Win64. Odbiór wizualny pozostaje otwarty. Kod do 88293eb77f na codex-ktl-q5-05-s25.

KtlRoot.cs przekazuje sekcję 3 do KtlCover.cs (+ meta). Wypełnienie pierścieni z otworami uwzględnia podział i priorytety rozstrzygnięte w parcels.py. Jedna mapa albedo URP Lit obejmuje wszystkie cztery pasy bez zmiany wysokości, indeksów i kolizji. LabBuild.cs dołącza własny forest_canopy_mixed.png (docs/LICENSES.md, world-forest-hlod). WORKING_VALUE obejmuje paletę, rozdzielczość 1024², próbki koron i domieszkę koloru gruntu.

## Próba

Punkt odniesienia pochodzi z codex-ktl-odbior-unity-s25/retest/final/photos. Player Probe.exe, High clear i overcast, 1280×720. Po zmianie 24 PNG, exit 0. Oba pliki cameras.txt mają SHA-256 A6F4D7B19CDF9E2BBFAD88F48BA026327907B8E26C61795345E317C991795032. Porównano wizualnie cztery wskazane miejsca i szew w obu pogodach. W before.jpg oraz after.jpg kolejno 090-108, 095-140, 109-078, 121-090. W seam.jpg góra przed, dół po. Pełne PNG w before/photos i final/photos. Trial2 pokazuje odrzucony regularny wzór koron.

|Kafel EPSG:2180|Dane i wynik oględzin|Czas fabryki przed → po, ms|
|---|---|---|
|121-090 SW 819979,574719|56,3477% powierzchni wody. Zamiast zieleni widać akwen i linię brzegową. Kolor na NMT bez osobnej tafli, odbić i fizyki wody.|1033,686 → 1060,972|
|109-078 SW 795403,550143|93,2468% upraw, 4 źródła pól. Widoczne granice pokrycia i różne odcienie, pierwszy plan pozostaje rozległą jednolitą uprawą. Nie dodano fikcyjnych miedz.|984,200 → 1023,955|
|095-140|100% lasu, 16 344 punkty drzew przed i po, 38,97/ha. Tekstura koron w oddali. Liczba punktów nie mierzy zwarcia widocznych koron. High treeCullM 600 przed skalą LOD, brak przestrzennego HLOD KTL.|899,598 → 936,548|
|090-108|40,65% pól i 31,15% lasu. Widać podział po stronie KTL. Przy knyszyn-w pozostaje skok barwy i szczegółowości, widoczne też wcześniejsze ciemne smugi.|1160,711 → 1218,512|

Czasy z pojedynczych przebiegów builds.csv na dwóch wersjach playera, bez izolacji kosztu sekcji 3. Bez wniosków o FPS. Audyt powierzchni liczy pola pierścieni w plikach KTL, nie piksele zdjęć. audit.py wymaga PYTHONPATH z tools/worldgen oraz lz4. Cztery wskazane pakiety pytest przez wgpy.cmd dały 77/77. Nie wykonano przejazdu, testów Unity EditMode/PlayMode ani niezależnego odbioru wizualnego. Po Unity pozostawiono 26 nieśledzonych .meta poza commitem.

## Integracja

Gałąź początkowa nie miała fabryki. Do lokalnej próby odtworzono zależności w 6f987661d5, e528ee8dea i 06ea774645, zachowując kontrole streamera tej gałęzi. Lider powinien włączyć fabrykę 36d11241af i odbiór z pasami oraz testem d354090d71, potem zastosować wyłącznie cover.patch z katalogu dowodów. Sprawdzono git apply --cached --check na indeksie d354090d71.

    git apply --check artifacts/codex-ktl-q5-05-s25/cover.patch
    git apply artifacts/codex-ktl-q5-05-s25/cover.patch

Po zajęciu heavy ponowić TileLab.LabBuild.Review i przejazd. Do dalszej pracy potrzebne spójne materiały sceny i KTL oraz geometria odległych koron. Drobniejszy podział upraw wymaga danych o granicach.
