# Q8-08 · PASS w labie Win64

Kod pomiaru dfca7e9b7c. Na gałęzi startowej 602d8b45c1 odtworzono kod gry b8a081c6e9 bez merge. Migawka Q7 z Q7-18 final, 4036/4036, 0 błędów, zgodny SHA-256 w [input.txt](input.txt). Bez aktywacji KTL i zapisu do archiwum.

## Pełna trasa 12 288 m

Q7 → Q8, osobny proces Probe na próbę, High 1280×720 D3D11. Każda próba Q8 zakończona z 6 Ready, 5 unload, current=6, 0 klatek publikacji >4 ms i 0 pełnych klatek >100 ms. Zimna bez -warmKtl, pozostałe z rozgrzewką Q7 na 080-080. Zimna oznacza nowy proces bez wymuszania opróżnienia cache systemu.

|Próba|Maks. suma publikacji ms|Liczba >4 ms|Maks. klatka ms|Postój ms|Klatki postoju|GC0|Szczyt MiB|
|---|---:|---:|---:|---:|---:|---:|---:|
|[cold](cold/gate.txt)|11,6709 → 3,8886|8 → 0|14,61 → 24,19|13436 → 13649|18382 → 15407|104 → 109|473,34 → 445,54|
|[drive](drive/gate.txt)|10,0237 → 3,5316|1 → 0|14,93 → 19,64|14801 → 13412|17090 → 14985|103 → 99|472,81 → 445,15|
|[repeat2](repeat2/gate.txt)|10,2570 → 3,3325|3 → 0|15,76 → 18,75|15916 → 14877|16050 → 14044|102 → 102|472,82 → 447,94|
|[repeat3](repeat3/gate.txt)|10,4358 → 3,3373|1 → 0|16,22 → 17,99|15922 → 15027|16104 → 14464|104 → 104|472,81 → 445,25|

[Obliczenia](stats.txt) z katalogów prób oraz sąsiedniego codex-ktl-q7-odbior-s25. publication.csv ma jeden rekord na klatkę i obejmuje pracę streamera poza steps.csv. W drive maksimum w klatce 1758 przy Activating tuż przed Ready. Zimna klatka 1661 ma tylko 0,0056 ms Handoff w steps.csv przy sumie 3,8886 ms. Zapas 0,1114 ms. Pełne klatki w drive p50/p95/p99 0,7742/1,7469/2,7547 → 0,7915/1,8139/3,0680 ms. Maksima pełnych klatek wzrosły we wszystkich próbach. Zimny postój wzrósł o 213 ms i GC0 o 5. Pamięć to maksimum próbek Unity allocated_bytes, bez RSS. main_alloc_bytes=0 i gc_bytes=-1 nie potwierdzają zerowych alokacji, UNVERIFIED.

## Etapy i zakres

|Maksimum kroku ms|cold|drive|repeat2|repeat3|
|---|---:|---:|---:|---:|
|Seam* 092-092|10,7644 → 2,5317|10,0208 → 2,0564|10,2528 → 2,1832|10,4325 → 2,9020|
|Point* 092-091|2,5980 → 2,6366|2,6556 → 2,7117|4,7947 → 2,9783|2,7230 → 2,7469|

Względem b8a081c6e9 zmiany w World/Runtime/Procedural obejmują KtlCover.cs i KtlRoot.cs (osobne kopiowanie, korekta, BakeMesh, podpięcie i materiały, kompilacja iteratorów Mono podczas dekodowania), KtlPoints.cs (asynchroniczna biblioteka i porcje prototypów), LabBuild.cs (próbki koron z mip 4 podczas budowy), KtlSurfaces.cs i TileGeometry.cs (przygotowanie dróg, budynków i skrzyżowań na wątku roboczym, Execute bez planowania joba z puli). Późniejsze doładowanie sceny nadal obsługuje synchroniczny callback. KtlReview.cs, KtlWater.cs i Streaming/WorldStreamer.cs pochodzą z Q7. Nie zmieniano progów ani trasy. Wstępną serię z ukrytym oknem odrzucono przy current=5. Pierwsza wersja z oknem miała cztery przekroczenia na zimno w Roads i Buildings oraz ponad 21 s ciepłego postoju. Tabela dotyczy pełnej powtórki po zmianie przygotowania geometrii.

## Kontrole

[EditMode](EditMode.xml) 28/28, [PlayMode](PlayMode.xml) 15/15, [GIS](budgets.txt) 77/77. [PlayMode.log](PlayMode.log) pokazuje lost=0 i unloaded=0 dla 4 przejazdów Knyszyna i 2 DW678. Próba solo jak Q7. Knyszyn 1024+20 par, maksimum 1,3619 cm, DW678 1024 par, 1,2878 cm. Jak w Q7 zero >2 cm. Pięć kolejnych krawędzi KTL w seams/edge-*.csv bez MISS, maks. 4,5 cm na edge-2. To osobne próbki od styku z importowanymi scenami.

Obejrzano 60 par PNG z kamer Probe Q7, High z materialTier Medium, po lewej Q7. [Teren clear](photos-clear.png) i [overcast](photos-overcast.png), [szwy clear](seams-clear.png) i [overcast](seams-overcast.png), [drogi i pobocza clear](road-clear.png) i [overcast](road-overcast.png). Brak widocznej regresji poboczy, Knyszyna i DW678. Pozostały cienka linia detail-1, różnica pokrycia 090-108-seam i uproszczone elewacje. 30/60 identycznych RGB, największy średni bezwzględny błąd kanałów 0,0028 w skali 0–255. Ocena dotyczy zgodności z Q7. Bez osobnego visual-qa.ps1, telefonu i zestawu produkcyjnego.

## Odtworzenie dla lidera

W worktree z dostępem do tych samych wejść i narzędzi uruchomić poniższe polecenia. Skrypt lab zajmuje i zwalnia slot heavy. Po integracji powtórzyć zwłaszcza cold i sprawdzić sumę przy pierwszej aktywacji. Nie aktywować na podstawie samego labu.

~~~powershell
$env:PYTHONPATH="$PWD"
$w="artifacts/codex-ktl-q8-08-s25"
uv run --project tools/worldgen --with lz4 python "$w/stage.py"
pwsh "$w/lab.ps1"
uv run --no-project --with pillow python "$w/report.py"
uv run --project tools/worldgen --with pytest --with lz4 python -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
