# Q7-18 Pobocza — TAK w labie

Gałąź codex-ktl-q7-18-s25. [Nakładka](final/manifest.json) zastępuje Q6-18 na pełnej Q5-20 z Q5-03, 07 i 17 w tej kolejności. [Przed](base.txt) i [po](input.txt) 4036/4036, zero błędów validate_export. Bez aktywacji KTL i zapisu do archiwum.

Generator tools/worldgen/ktl/review_shoulders.py odtwarza rzędy z delt Q5 zamiast ponownie wyliczać wysokości całej trasy i publikować tylko dwa z sześciu kafli. Koryguje lokalnie prześwit obu stron detail-3. Na 109-078 droga 26973304 dostaje przekrój na dwusiecznej jak 080-080. [Bajty Q5 → Q7](generation.txt) dla 092-090 1715466 → 1715431, 092-091 1546431 → 1546454, 080-080 671742 → 721382, 109-078 454013 → 471512.

## Odbiór względem Q6

[High clear](clear.png) i [High overcast](overcast.png) obejrzane, Win64 Probe 1280×720. Po lewej odbiór Q6 (photos, fixed/photos dla wsi, seams), po prawej Q7. Od góry 109-078-margin bez szczeliny przez asfalt i żwir, 080-080-road bez klina, detail-3 z ciągłym poboczem. Pozycje i cele zgodne 6/6 do 0,01 m. W lab.patch utrwalono kamerę margin i cel detail-3 z zapisu Q6. Pełne PNG i logi w photos oraz seams. Poza kadrami ciągłość wizualna UNVERIFIED.

[EditMode](EditMode.xml) 27/28 → 28/28, ReviewRouteSharesAllTwentyContactRowsAndMunicipalBends PASS. [PlayMode](PlayMode.xml) 12/15 → 13/15, TwentyProfileJoinsMatchAcrossTiles PASS. Bez zmiany tolerancji. ProfiledSeamSupportsBothShoulders i LoadedWheelCrossesBothShoulders PASS, [4 przejazdy i 802 kroki](PlayMode.log). Nadal FAIL Dw678 i Knyszyn jak w Q6. Nie przeprowadzano pełnego drive ani pomiarów wydajności. [GIS](gis.txt) 77/77.

Próbki detail-3 przed i po korekcie Q5 w generatorze, minimum względem zaokrąglonego NMT w cm. Pobocze −2,8 → +1,0 (1361 → 0 niedodatnich na 11880), asfalt −0,5 → +2,6 (7 → 0 na 10824). Dla 080-080 minimum żwir +6,5 i asfalt +4,6. Próbkowanie z powtórzeniami, bez gwarancji między próbkami.

## Odtworzenie w czystym worktree

Skrypty stage.py i lab.ps1 oraz lab.patch na podstawie 6d894950cb. Python wgpy.cmd wymaga lz4. Użyj świeżego katalogu final. Tylko lab.

~~~powershell
$w='artifacts/codex-ktl-q7-18-s25'
$env:PYTHONPATH="$pwd/$w/deps"
uv pip install --target $w/deps --python-version 3.12 lz4
scripts/cli-jobs/wgpy.cmd $w/stage.py
scripts/cli-jobs/wgpy.cmd -m tools.worldgen.ktl.review_shoulders $w/input $w/final
scripts/cli-jobs/wgpy.cmd $w/stage.py --final
git apply $w/lab.patch
pwsh $w/lab.ps1
git apply -R $w/lab.patch
~~~

Slot oddany, śledzone zmiany Unity cofnięte, 26 nowych .meta pozostawiono lokalnie. Lider powinien powtórzyć odbiór łączny z final zamiast Q6-18 i sprawdzić osobno Dw678 i Knyszyn.
