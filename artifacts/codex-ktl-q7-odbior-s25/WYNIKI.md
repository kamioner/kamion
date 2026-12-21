# KTL Q7 · NIE · 21.12.2026

Nie aktywować KTL. Po 3/3 exit=0 lokalna integracja --no-ff na codex-ktl-q7-odbior-s25. Baza 1b9bf128c4 zawiera odbiór Q6 i Q7-18, następnie 2abc779989 i 06cb1f712b. Konflikty rozwiązano z zachowaniem kamer, profilowania, etapowej publikacji wody i korekty terenu. Wpisy STATUS kart w rodzicach. [Pliki względem Q6](files.txt). Kod prób b8a081c6e9.

## Wynik kart

|Karta|Ocena|Q6 → Q7|
|---|---|---|
|08|NIE|134 przekroczenia 4 ms → 8 na zimno i 1/3/1 po rozgrzewce. Pełne klatki >100 ms 1 → 0 w każdej próbie.|
|09|TAK|Knyszyn 10 → 0 przekroczeń 2 cm, maks. 47,655 → 1,3619 cm dla 1024+20 par. DW678 1024 par, maks. 1,2878 cm bez zmian. Straty +/− 394/290 → 0/0, bez obciążenia 538/428 → 0/0. Wszystkie 4 przejazdy Knyszyn i 2 DW678 bez strat. [Jazda solo](PlayMode.log) jak Q6 na candidate Q5-07, bez produkcyjnego zestawu.|
|10|WARUNKOWO|GroundProfilesSurviveLodAndReload OK. W obu pogodach nadal cienka linia detail-1 i zmiana pokrycia 090-108-seam. Pełna zgodność UV UNVERIFIED.|
|13|TAK|Na 080-080, 082-085, 087-063 i 109-078 nie wróciła regularna krata. Pola nadal ubogie w detale.|
|14|WARUNKOWO|Testy miedz przeszły. Na 109-078-margin brak widocznego dubla, sama granica słabo czytelna. Bez ponownego audytu każdego segmentu.|
|16|WARUNKOWO|080-080 i 082-085 zachowały wnęki i cokoły. Proste bryły 087-063, brak czytelnej zabudowy 109-078-road.|
|18|TAK|Zniknęła szczelina 109-078-margin, detail-3 bez przerwy. Oba testy zgodności profili i próby poboczy zielone. Tylko nakładka laboratoryjna.|

## Win64 Probe High 1280×720 D3D11

Obejrzano 60 par. Z lewej Q6 1d2ddc5a35, z prawej Q7. Jak Q6 użyto kamer Probe zamiast osobnego visual-qa.ps1. Import High z materialTier Medium. Zgodne 26/26 wpisów photos i 10/10 road względem fixed/photos. Seams 22/24 identyczne, w detail-1 oko i cel niżej o 1 cm w obu pogodach.

|Widok|Clear|Overcast|
|---|---|---|
|Teren|[12 par](photos-clear.png)|[12 par](photos-overcast.png)|
|Szwy|[12 par](seams-clear.png)|[12 par](seams-overcast.png)|
|Droga i miedza|[6 par](road-clear.png)|[6 par](road-overcast.png)|

Szwy 6 × 1024 bez MISS, maks. różnice 1,3/4,5/2,9/3,0/4,3/2,0 cm jak Q6. [Statystyki](stats.txt), [Knyszyn](photos/090-108-wheel.csv), [DW678](photos/092-092-wheel.csv).

## Publikacja na trasie 12 288 m

Każda próba ukończona z 6 Ready. Czasy w ms.

|Próba|Maks. publikacja|>4|Maks. pełna|Postój klatki / ms|GC0|
|---|---:|---:|---:|---:|---:|
|Q6|78,115|134|133,637|12216 / 15757,54|121|
|[Zimna](cold/gate.txt)|11,6709|8|14,6088|18382 / 13435,91|104|
|[Ciepła 1](drive/gate.txt)|10,0237|1|14,9343|17090 / 14800,53|103|
|[Ciepła 2](repeat2/gate.txt)|10,2570|3|15,7573|16050 / 15916,31|102|
|[Ciepła 3](repeat3/gate.txt)|10,4358|1|16,2200|16104 / 15922,00|104|

[Seam na 092-092](drive/steps.csv) po rozgrzewce 10,0208–10,4325 ms w 3/3 próbach. [Points na 092-091](repeat2/steps.csv) 4,7947 ms. [Pełne klatki](drive/frames.csv) p50/p95/p99 Q6 → ciepła 1 wynoszą 1,010/2,504/5,491 → 0,774/1,747/2,755 ms. Szczyt próbek alokowanej pamięci 472,79 → 472,81 MiB. Licznik alokacji głównego wątku 0 nieweryfikowalny.

[Roslyn](roslyn.txt) player/editor i KtlFactory OK z CS0649. [GIS](budgets.txt) 77/77. [Migawka](input.txt) Q5-03/07/17 i 4 kafle Q7-18 final, 4036/4036. [EditMode](EditMode.xml) 27/28 → 28/28. [PlayMode](PlayMode.xml) 12/15 → 15/15. Slot zwolniony. Cofnięto śledzone skutki Unity, pozostawiono 26 nowych .meta. Bez pushowania, zmian main i archiwum.

Odtworzenie w katalogu repo przez compile.ps1, stage.py przez wgpy.cmd z lz4 i katalogiem repo w PYTHONPATH, lab.ps1 przez pwsh, report.py przez wgpy.cmd z Pillow. Skrypty w artifacts/codex-ktl-q7-odbior-s25. Lider powinien uruchomić [Q8-08](q8-08.md) z lead-s25/queue.txt i powtórzyć całą serię po poprawce.
