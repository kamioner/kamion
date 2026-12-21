# Q7-08 | Publikacja KTL, Win64 Probe High

**Warunkowo.** Wszystkie trzy przejazdy z rozgrzewką spełniły bramkę. Przy zimnym starcie pozostało 7 przekroczeń 4 ms. Wszystkie cztery próby ukończyły 12 288 m kamerą Q6, 6 Ready, 5 zwolnień, current 6 i zero pełnych klatek powyżej 100 ms. Bez aktywacji produkcyjnej ani zapisu do archiwum.

|Próba|Maks. publikacja ms|Klatki >4 ms|Maks. pełna ms|Pełne >100 ms|Postój klatki / ms|Szczyt MiB|GC0|
|---|---:|---:|---:|---:|---:|---:|---:|
|[Q6](../codex-ktl-q6-odbior-s25/WYNIKI.md)|78,1150|134|133,637|1|12216 / 15757,54|472,79|121|
|[Zimny start](cold/gate.txt)|13,7815|7|14,737|0|18219 / 13184,88|476,09|102|
|[Rozgrzewka](drive/gate.txt)|3,0520|0|14,063|0|17880 / 12897,95|475,53|98|
|[Powtórka 1](repeat1/gate.txt)|2,9803|0|14,840|0|18160 / 13202,25|472,76|103|
|[Powtórka 2](repeat2/gate.txt)|2,9762|0|13,444|0|17629 / 12895,31|475,52|99|

Każda próba to nowy proces. Rozgrzewka -warmKtl przygotowuje metody Mono, synchronicznie buduje i usuwa osobny kafel 080-080 oraz ładuje KtlTrees przed trasą. Koszt poza pomiarem klatek jazdy wyniósł 1302,95 / 1294,88 / 1286,66 ms. Postój razem z rozgrzewką w pierwszej próbie to 14200,90 ms. Rozgrzewka może zatrzymać ekran startowy. Probe na czas trasy zmienia krok przyrostowego GC z 3 na 1 ms (WORKING_VALUE) i przywraca ustawienie. Dotyczy też zimnej próby. Przed ostatnimi zmianami dwie powtórki z rozgrzewką miały 3 i 2 przekroczenia. Nie izolowano wpływu samego GC.

[Statystyki](stats.txt) zawierają p50/p95/p99/maks. pełnych klatek, szczyt próbek GetTotalAllocatedMemoryLong i fazy. GC0 liczony podczas jazdy. main_alloc_bytes=0 oraz gc_bytes=-1 nie potwierdzają zerowych alokacji. Szczyt pamięci wzrósł do 476,09 MiB. Postój trwał krócej mimo większej liczby klatek. [Ready](drive/ready.csv) najdłużej 092-090, 5273,95 → 4349,66 ms. Po dojeździe Probe mierzy też oczekiwanie na piąte zwolnienie, do 600 klatek.

## Koszty i zmiany

[Sumy na klatkę](drive/publication.csv) obejmują streamer. [Kroki](drive/steps.csv) mierzą MoveNext fabryki na głównym wątku, w tym odpytywanie zadań. Nie mierzą czasu CPU pracowników. [Diagnostyka przed](before/drive/steps.csv) z ukrytym oknem dała 84 kroki wody >4 ms, 17 pokrycia, 11 dróg, 11 punktów i 3 budynków. Ta próba skończyła się z current 5, dlatego bazą jest odbiór Q6. Maksima kroków wody 78,390 → 1,675 ms, dróg 23,144 → 1,757 ms, budynków 18,390 → 1,835 ms w pierwszej próbie z rozgrzewką. [Na zimno](cold/steps.csv) przekroczyły raster ×1, drogi ×2, budynki ×3 i instancje ×1.

KtlRoot, KtlWater, KtlCover i KtlPoints zlecają obliczenia rastra, wody i drzew pracownikom. Unity tworzy obiekty na głównym wątku. Przy anulowaniu iterator czeka na zakończenie pracy przed zwrotem buforów, koszt tego czekania poza drive pozostaje UNVERIFIED. KtlSurfaces porcjuje drogi, skrzyżowania i budynki. WorldStreamer rozdziela tylko dla KTL rejestrację, aktywację korzenia, dzieci, kontrolę kolizji i Ready. KtlReview mierzy kroki i uruchamia warianty. Gałąź startowa 654716a5e4 nie zawierała wszystkich zmian odbioru 6d894950cb. Przeniesiono też kamery, porcje i deduplikację KtlMargins z tej bazy. Pozostałe pliki to STATUS.md oraz skrypty i raport w katalogu zadania.

## Obraz i testy

Win64 D3D11 1280×720. W każdej parze po lewej Q6, po prawej Q7. Obejrzano [zdjęcia clear](photos-clear.png), [overcast](photos-overcast.png), [szwy clear](seams-clear.png) i [overcast](seams-overcast.png). Bez widocznych nowych ubytków, nadal cienka linia detail-1, szczelina 109-078-margin i różnica pokrycia na 090-108. [Porównanie](visual.csv) 36/36 zdjęć oraz 20/24 szwów ma identyczny zapis kamery. Dla edge-6 i detail-6 w obu pogodach lokalne Z oka i celu różni się o 2048 m po zmianie początku układu. Największa średnia bezwzględna różnica RGB wyniosła 0,02113 na skali 0–255. [Photos](photos/player.log) kod 2 jak w Q6, Knyszyn 10 przekroczeń 2 cm na 1044 próby. Seams kod 0. Nie poprawiano profili.

[GIS](budgets.txt) 77/77. [PlayMode](PlayMode.xml) wybrane 5/5, w tym anulowanie, ponowny załadunek i zwolnienie. [Migawka](input.txt) 4036/4036, SHA-256 manifestu zgodny z Q6. Nie wykonywano pełnego odbioru fizyki. Slot zwolniony. Pozostawiono 26 nowych nieśledzonych .meta z Unity.

## Powtórzenie i decyzja

Z katalogu worktree w PowerShell, po udostępnieniu lz4 dla wgpy (lokalnie uv pip install --target artifacts/codex-ktl-q7-08-s25/deps lz4 --python 3.12). Przed ponowieniem zachować poprzednie wyniki.

~~~powershell
$d='artifacts/codex-ktl-q7-08-s25'
$env:PYTHONPATH=(Resolve-Path "$d/deps").Path
scripts/cli-jobs/wgpy.cmd $d/stage.py
pwsh $d/lab.ps1
pwsh $d/repeat.ps1
pwsh $d/lab.ps1 -from 4 -TestsOnly
scripts/cli-jobs/wgpy.cmd $d/report.py
~~~

Lider powinien powtórzyć serię na zintegrowanej gałęzi i zdecydować, czy koszt rozgrzewki na ekranie ładowania jest dopuszczalny. Dla odbioru bez rozgrzewki pozostawić 08 otwarte. Najpierw usunąć synchroniczne dekodowanie obrazu koron i ograniczyć koszt pierwszego wywołania generatorów dróg i budynków.
