# KTL Q6 · NIE · 21.12.2026

Nie aktywować KTL. Integracja na codex-ktl-q6-odbior-s25 po 7/7 exit=0. Baza c63c51a559 zawiera Q5-20. Sześć gałęzi i tip Q6-10 z drugiego rodzica 887cd1748c, bo gałąź usunięto w trakcie odbioru. Merge --no-ff wyłącznie lokalnie. Konflikty rozwiązano zachowując pomiary, jazdę mimo błędu styku, geometrię Knyszyna i obie grupy kamer. Historia STATUS kart w rodzicach. [Pliki integracji](files.txt).

## Porównanie Win64

GTX 1070, D3D11, High 1280×720, import High z materialTier Medium. Lab jak Q5-20, bez osobnego visual-qa.ps1. Po lewej Q5-20, po prawej Q6. Obejrzano 58 par i dwa dodatkowe kadry.

|Widok|Clear|Overcast|
|---|---|---|
|Teren|[12 par](photos-clear.png)|[12 par](photos-overcast.png)|
|Szwy|[12 par](seams-clear.png)|[12 par](seams-overcast.png)|
|Droga|[5 par](road-clear.png)|[5 par](road-overcast.png)|

Oryginały photos, seams i fixed/photos. Pierwsze ustawienie drogi według najbliższych ścian zmieniło 4 z 5 kamer. Po powtórce 10/10 wpisów road.txt zgodnych do 0,01 m. Wszystkie 24 bazowe wpisy photos zgodne. W seams 6/24 różnic lokalnych, detail-3 o 1 cm w pionie, edge-6 i detail-6 o 2048 m przy zmianie początku układu. [Miedza](margin.png) bez bazy. Szare tło poza izolowanym kaflem.

|Karta|Ocena|Wynik|
|---|---|---|
|08|NIE|Publikacja maks. 100,9478 → 78,115 ms, klatki publikacji >4 ms 110 → 134, >100 ms 1 → 0. Pełne klatki >100 ms 1 → 1.|
|09|NIE|Knyszyn ukończone 0/4 → 4/4 bez strat, nadal 10 przekroczeń 2 cm. DW678 straty koło × krok +/− 505/375 → 394/290, bez obciążenia 731/498 → 538/428.|
|10|WARUNKOWO|GroundProfilesSurviveLodAndReload przeszedł. Detail-1 ma po obu stronach teksturę gruntu, pozostała cienka ciemna linia. Na 090-108-seam widać różnicę pokrycia. Pełna ciągłość UV w każdym punkcie UNVERIFIED.|
|13|TAK|W obu pogodach znikły regularne pasy i krata na 080-080, 082-085, 087-063 i 109-078. Nadal mało detali.|
|14|WARUNKOWO|Testy przerwania i deduplikacji zielone. Audyt karty 34 → 34 rzeczywiste segmenty, powtórzony bok 2 → 1. Na 109-078-margin brak widocznej pary, sama granica mało czytelna. Nie potwierdzono wizualnie wszystkich segmentów.|
|16|WARUNKOWO|Na 080-080 i 082-085 widoczne wnęki, piętra i cokoły. 087-063 bardziej zróżnicowane, ale bryły nadal proste. W 109-078-road zabudowa nieczytelna. Odtworzenie siatek OK.|
|18|NIE|Zniknęły klin 080-080 i przerwa detail-3. Oba testy poboczy OK, 4 przejazdy i 802 kroki. Szczelina przez asfalt i pobocze 109-078-margin. Regresja zgodności profili na 092-091, różnice 1–2 cm na zewnętrznych punktach przy E=761616,12. Nie przyjmować nakładki.|

## Pomiary i odtworzenie

[Roslyn](roslyn.txt) player/editor i KtlFactory OK z CS0649, [GIS](budgets.txt) 77/77. [Migawka](input.txt) Q5-03+07+17 i trzy kafle final Q6-18, 4036/4036. [EditMode](EditMode.xml) 27/27 → 27/28, nowy błąd ReviewRouteSharesAllTwentyContactRowsAndMunicipalBends. [PlayMode](PlayMode.xml) 12/14 → 12/15, TwentyProfileJoinsMatchAcrossTiles, Dw678 i Knyszyn czerwone. Importy, drzewa, build, drive i seams kod 0. Obie próby photos kod 2 po zapisaniu zdjęć przez Knyszyn.

Jedna próba 12 288 m kamerą, 6 Ready, 5 zwolnień. [Klatki](drive/frames.csv) p50/p95/p99/maks. ms 0,721/2,268/7,446/101,526 → 1,010/2,504/5,491/133,637. Szczyt próbek alokowanej pamięci 358,02 → 472,79 MiB. Postój 6232 → 12216 klatek, 6572,87 → 15757,54 ms. GC0 121, licznik alokacji głównego wątku 0 nieweryfikowalny. [Bramka](drive/gate.txt), [publikacje](drive/publication.csv), [Ready](drive/ready.csv), [statystyki](stats.txt).

Seams 6 × 1024 bez MISS, maks. różnice 1,3/4,5/2,9/3,0/4,3/2,0 cm jak Q5. [DW678](photos/092-092-wheel.csv) 1024, maks. 1,288 cm. [Knyszyn](photos/090-108-wheel.csv) 1024+20, przekroczenia 5+5, maks. 47,655 cm przy 45 m i 13,608 cm w dodatkowych. [Jazda solo](PlayMode.log) na candidate Q5-07 jak w bazie. Bez produkcyjnego zestawu.

Skrypty w artifacts/codex-ktl-q6-odbior-s25. compile.ps1, stage.py przez wgpy.cmd z lz4, pwsh lab.ps1 ze ścieżką od katalogu repo, report.py z Pillow. FixedPhotos służy powtórce samych photos od etapu 5. Slot zwolniony, śledzone skutki Unity cofnięte, 26 nowych .meta pozostawiono. Bez zmian archiwum, main i push. [Karty Q7](q7.txt) dopisane do lead-s25/queue.txt z task.md. Lider powinien po poprawkach 08, 09 i 18 powtórzyć pełny odbiór z nową nakładką i sprawdzić linię detail-1.
