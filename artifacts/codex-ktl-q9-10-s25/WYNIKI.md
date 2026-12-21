# KTL Q9-10 · wynik offline pozytywny, obraz UNVERIFIED

Gałąź codex-ktl-q9-10-s25. Kod proceduralny i shadery porównane z Q8 d54f9a66a8. Zmiany d5a66d31c2, 3e2ff39143 i 9af108355f. Tylko lab. Bez Unity, build_world, aktywacji KTL i zapisu do archiwum.

## Co się zmieniło

- KtlCover.cs pobiera kolor cięcia z przecięcia pierścieni sekcji 3, z fazą pola i koron w siatce świata. Skrajny teksel korzysta z klasy działki na cięciu, bez lokalnego cieniowania miedzy i brzegu wody obliczonego z jednostronnych danych. W rogach pierwszeństwo ma przekrój poziomy. Wnętrza i geometria granic pozostają bez zmian. Do kontroli wizualnej pozostaje ciągłość miedz przy samej krawędzi.
- Na styku ze sceną waga wygasa w pierwszej spójnej działce. Po przekroczeniu granicy nie wraca. Różne instancje materiału gruntu tego samego shadera dostają wspólny profil LOD2 i wracają do swoich oryginałów przy zwolnieniu. Zachowano obie tablice po 513 próbek.
- KtlRoot.cs, WorldSurface.shader i WorldPBR.shader współdzielą parametry istniejącej korekty przejazdu DW678. W detail-1 kolidery i KTL miały profil Q8, widoczna scena nie. Na stacji 302 m GLB LOD0/1 ma 115,56 m, profil 116,08 m. Różnica 0,52 m → 0 m w modelu korekty wierzchołka. Shader stosuje ją w forward, depth i shadow. Na styku normalna przechodzi w pion na odcinku jednej próbki profilu (4 m, WORKING_VALUE). Bez zmian danych wysokościowych i przebiegu korekty kolizji.
- KtlFactoryPlayTests.cs sprawdza publikację natychmiastową i KtlStages, cztery LOD, odtworzenie materiałów, odczyt GPU wagi obu scen i zgodność RGB pięciu szwów przejazdu. Testy skompilowane, wykonanie UNVERIFIED.

## Wyniki

|Pomiar|Q8|Q9 offline|
|---|---|---|
|Różne RGB przy kolejnych cięciach edge-2…6, po 1024 środki|30 / 7 / 24 / 63 / 50|0 / 0 / 0 / 0 / 0|
|Największa waga ostatniego teksela przed końcem działki, serie 2–15 na obu scenach|249/255|128/255|
|Maksymalny błąd materiału, maski i UV na styku|pełne porównanie UNVERIFIED|0 / 0 / 0|
|GIS budżety|77/77|77/77|
|GIS KTL eksport, luki, styk ze sceną|—|13/13|

Na 090-108 jest 145 serii 2–15 i 9 jednoelementowych, na 092-092 odpowiednio 25 i 6. Przy jednej próbce pozostaje 255 → 0 na rzeczywistej granicy. Wartość skrajna musi zachować profil sceny. Brak przenoszenia wagi na następną działkę.

[CSV](seams.csv) zawiera 52/52 poprawne wpisy, 14/14 nazw kamer i 7/7 fizycznych par. 86 068 porównań obejmuje powtórki kadrów, LOD i odczytu. edge-1, detail-1 oraz 092-092-seam dzielą styk DW678. Osobny styk 090-108-seam to knyszyn-w. Wejścia zgodnie z kolejnością nakładek Q8 z q5-07, q5-17 i q7-18. Ponowne wczytanie oznacza nowy odczyt pliku, Prepared i PrepareCover aż do bufora przed SetPixelData.

- Scena – 2049 stacji co metr na danych GLB LOD0–3. Interpolacja współrzędnych na segmentach danego LOD i profil odniesienia z GLB LOD2 przez bake.py Q5. Materiał oznacza odchylenie wagi od pełnego udziału sceny (0 tolerancji), maska to maksymalna różnica RGBA w jednostkach bajtu. Tolerancja 0,02 uwzględnia błąd float32 dla 513 × 255 × 2^-23. UV w metrach przed projekcją wymaga dokładnej zgodności obu osi po przesunięciu do układu sceny.
- KTL – 1024 środki tekseli oraz dokładne celowanie detail. Krawędź ma stały krok 2 m mimo zmiany rozdzielczości wnętrza, stąd fixed. Materiał to największa różnica RGB8, maska to niezgodność klasy, wariantu i ID źródła z niezależnego przecięcia sekcji 3 oraz ewentualna waga sceny na południu 092-092. Tolerancja 0 dla danych dyskretnych. UV modulo 1 z tolerancją dwóch ULP float32 przy 1. Tekstura używa Clamp, dlatego osobno sprawdzono rzeczywiste wartości dwóch końców. Bez opcjonalnego pliku RGBA koron, użyto ścieżki zastępczej generatora w obu pomiarach.
- Pomiar CPU modeluje projekcję i mieszanie. Odczyt GPU, mipy, kompilacja shaderów, koszt publikacji i efekt w obu pogodach są UNVERIFIED.

## Odtworzenie i odbiór

Z korzenia worktree uruchomić `pwsh tests/ktl/seams/run.ps1`. Testy offline to Probe.csproj, Program.cs, check.py i run.ps1. [Przed](before.txt) · [Po](offline.txt) · [Roslyn, 10 kompilacji OK, ostrzeżenia CS0649](compile.log) · [Budżety](budgets.txt) · [GIS KTL](gis-ktl.txt).

Lider Q9-odbior powinien uruchomić PlayMode z KTL_INPUT Q8, Win64 Probe High z materialTier Medium, clear i overcast, te same kamery photos i seams. Porównać przede wszystkim detail-1 i 090-108-seam z Q8, sprawdzić miedze, brzegi, koła oraz czas publikacji podczas jazdy. Ocena wizualna pozostaje otwarta.
