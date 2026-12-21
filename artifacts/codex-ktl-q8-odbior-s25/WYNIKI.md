# KTL Q8 · WARUNKOWO

Scalenie --no-ff d54f9a66a8 na e98f6b88ef, rodzic Q8-08 b833baae83. Procedural na bazie był identyczny z b8a081c6e9 Q7. Wynik sześciu plików C# zgodny z Q8-08, w tym etapowe przygotowanie kolizji, szwy i profile. [Zmiany względem bazy](files.txt).

|Karta|Ocena|Q7 → Q8|
|---|---|---|
|08|TAK|13 → 0 przekroczeń 4 ms łącznie. Pełne klatki >100 ms 0 → 0.|
|09|TAK|[Knyszyn](photos/090-108-wheel.csv) 1024 + 20 par, maksimum bez zmian 1,3619 cm. [DW678](photos/092-092-wheel.csv) 1024 pary, nadal 1,2878 cm. Zero ponad 2 cm. Jazda solo 4 + 2, lost i unloaded nadal 0.|
|10|WARUNKOWO|Profile po LOD i przeładowaniu OK. Pozostały linia detail-1 i zmiana pokrycia 090-108-seam. Pełna zgodność UV UNVERIFIED.|
|13|TAK|Brak powrotu kraty na 080-080, 082-085, 087-063 i 109-078. Nadal mało detali pól.|
|14|WARUNKOWO|Testy miedz OK, brak widocznego dubla 109-078-margin. Granica nadal słabo widoczna, bez audytu wszystkich segmentów.|
|16|WARUNKOWO|Wnęki i cokoły zachowane na 080-080 i 082-085. Prosta zabudowa 087-063, brak czytelnej zabudowy 109-078-road.|
|18|TAK|W obu pogodach nadal bez szczeliny 109-078-margin i detail-3. Na 092-091/090 oba testy poboczy OK, koło po obu stronach w obu kierunkach. 109-078 ocenione wizualnie. Nakładka Q7-18 final.|

## Win64 D3D11 High 1280×720, trasa 12 288 m

|Próba|Publikacja maks. ms Q7 → Q8|>4 ms|Pełna maks. ms Q7 → Q8|
|---|---|---|---|
|[Zimna](cold/gate.txt)|11,6709 → 3,2439|8 → 0|14,6088 → 18,6848|
|[Ciepła 1](drive/gate.txt)|10,0237 → 3,2839|1 → 0|14,9343 → 16,5894|
|[Ciepła 2](repeat2/gate.txt)|10,2570 → 3,4939|3 → 0|15,7573 → 20,4116|
|[Ciepła 3](repeat3/gate.txt)|10,4358 → 3,3200|1 → 0|16,2200 → 17,4938|

Każda ukończona z 6 Ready. Osobne procesy, zimna bez warmKtl i bez czyszczenia cache systemu. W pierwszej ciepłej p99 pełnej klatki wzrosło 2,7547 → 3,1266 ms. [Pomiary](stats.txt). Sześć dodatkowych przekrojów terenu po 1024 pary bez MISS, maksima nadal 1,3/4,5/2,9/3,0/4,3/2,0 cm. Limit 2 cm dotyczy szwów kół.

Obejrzano 60 par PNG z Probe jak Q7, po lewej Q7, po prawej Q8. Zgodne wpisy kamer photos 26/26, seams 24/24. Import High z materialTier Medium.
[Teren clear](photos-clear.png) · [overcast](photos-overcast.png) · [Szwy clear](seams-clear.png) · [overcast](seams-overcast.png) · [Droga clear](road-clear.png) · [overcast](road-overcast.png).

[Roslyn](roslyn.txt) OK, [GIS](budgets.txt) 77/77, [EditMode](EditMode.xml) 28/28, [PlayMode](PlayMode.xml) 15/15. [Migawka](input.txt) zgodna z Q7 4036/4036. W worktree uruchomiono compile.ps1, stage.py przez wgpy.cmd z deps/lz4 w PYTHONPATH, lab.ps1 przez pwsh i report.py przez wgpy.cmd. Slot zwolniony, śledzone skutki Unity cofnięte, pozostawiono 26 nowych .meta poza commitem.

Brak kart NIE, kolejka Q9 bez zmian. Lider może przyjąć integrację laboratoryjną. Przed aktywacją produkcyjną domknąć 10/14/16 i sprawdzić pełny zestaw pojazdów. Bez aktywacji, pushowania i zmian main.
