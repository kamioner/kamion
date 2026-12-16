# D104 · knyszyn-w · codex-ktl-jakosc3-s25

**Warunkowo.** Po jednorazowej inicjalizacji biblioteki każdy z trzech pomiarów generowania mieści się w 3 ms. Cały zimny start nadal przekracza 3 ms. Bez inicjalizacji [próba 2](second/cold.txt) osiągnęła 6,827 ms. W ostatnim buildzie inicjalizacja na danych testowych przed otwarciem kafla kosztowała osobno 7,496 ms R8, 10,2573 ms granice i 3,7921 ms droga. Ta zmiana jest tylko w laboratorium. [Log etapów](after.log).

Win64 High 1920×1080 GTX 1070, bez VSync, po 180 klatek na kamerę i pogodę. Archiwum scen z codex-swiat-runtime-s25. Baza z kodu rundy 2 po KTLQ, końcowe trzy ładowania jednego KTLR w nowym procesie. Pomiar generowania po odczycie pliku obejmuje oczekiwanie między klatkami, wycinek mierzy pracę głównego wątku wewnątrz generatora. Przygotowanie biblioteki i nieba poza generowaniem.

|Przebieg|p50 / p95 / p99 klatki ms|Generowanie ms|Maks. wycinek ms|Oddania|
|---|---|---:|---:|---:|
|[Sceny archiwalne](archive/before.csv)|3,858 / 6,8993 / 7,2267|—|—|—|
|[KTLR przed](before.txt)|1,4258 / 2,1573 / 2,7118|175,792|13,075 instancje|279|
|[Po 1](cold.txt)|1,5342 / 2,269 / 2,5379|236,824|2,218 teren|318|
|[Po 2](warm.txt)|1,6318 / 2,3063 / 2,6427|221,000|1,561 droga|314|
|[Po 3](after.txt)|1,5946 / 2,325 / 4,3711|210,422|1,575 droga|268|

Próg scen 4,2438 ms spełniony w laboratorium. Względem KTLR wzrosły mediana i czas generowania, w ostatnim przebiegu również p99. [Statystyki per kamera](frame-stats.txt). Porównanie archiwalne nie daje odbioru pełnego playera URP ani trasy. Wycinki granic po zmianie do 1,1137 ms. Podział na partie z zachowaniem kolejności, bez zmiany streamingu. Teren nadal używa Jobs.

## Obrazy i dane

[Clear](clear.png) i [overcast](overcast.png) obejrzane. Kolumny od lewej scena, KTLR przed, KTLR po. Wiersze dk65_polna, dk65_fields_nw, goniadzka_above. Oryginały before-*.png i after-*.png. Te same 72 bajty kamer. Na Polnej wróciły słupy i pylon. Brakuje przewodów, cieni drzew i szczegółów pobocza. Działki mają dokładniejszy obrys, nadal widać pasy upraw i faliste rowy. Wyspa ma ciemniejszy krawężnik ze ściankami, geometria wlotów uproszczona. Jedna wyspa 143,17 m² z reguły grafu WORKING_VALUE, 23 węzły. Bez kontroli fizycznej kół.

11 271 → 12 345 instancji, pominięte 1074 → 0. Dodano 50 prototypów z lokalnych GLB, LOD1 lub siatka bazowa. Uproszczone barwy WORKING_VALUE bez tekstur nowych modeli, bez pełnego odwzorowania znaków. Tylko lokalne testy, bez dystrybucji. R8 było już w rundzie 2, brak dekodowania PNG maski w generatorze. Raster BDOT filtrowany przed próbkowaniem, R8 513² → 897². Kafel bez biblioteki 1 398 679 → 1 940 119 B, zapas 59 881 B. [Kontrola](check.txt) potwierdziła deterministyczność i 24 767 wspólnych próbek. [77 testów GIS](tests.log) zielone. [Build](editor.log).

## Zmiany i odtworzenie

Kod do 505843143. STATUS.md, game/Assets/_Project/World/Runtime/Procedural/{PointRenderer,TileGeometry,TileProbe}.cs, tools/worldgen/ktl/lab_profile.py, tools/tilelab/quality/{Adapter.txt,Build.txt,Ground.txt,Props.shader,Run.txt,check.py,quality.ps1,summary.py}. Bez zmian scen gry, streamingu, ustawień, pakietów i asmdef.

Z zachowanymi base.ktl, before.*, before-*.png i archive/ w katalogu dowodów oraz lokalnymi bibliotekami regionu uruchomić w worktree
~~~powershell
$d='artifacts/codex-ktl-jakosc3-s25'
$py='C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
cmd /c $py tools/worldgen/ktl/lab_profile.py "$d/base.ktl" Data/Regions/knyszyn-w/roads.graph.json "$d/detail.ktl" --detailed
cmd /c $py tools/tilelab/quality/check.py $d
pwsh tools/tilelab/quality/quality.ps1
cmd /c $py tools/tilelab/quality/summary.py $d
~~~
Lider powinien zweryfikować osobno koszt startu biblioteki i skok p99 w pełnym playerze High na trasie, zanim dopuści integrację.
