# Q6-08 · DW678 · otwarte

Potrzebna integracja Q5-20 przez lidera. Baza gałęzi 3e33bf7237 nie zawiera SceneContact.cs w Procedural, zmian PointRenderer z odbioru ani artifacts/q520/lab.ps1. Sam q509.patch nie odtwarza zmian wymienionych w raporcie Q5-20. Worktree bez plików .ktl. W artefaktach Q5-17 dostępne jest sześć kafli trasy. Pełna migawka z input.txt Q5-20 miała 4036 kafli.

## Pomiar

Ponowne obliczenie z CSV Q5-20 w baseline.txt. Polecenie z katalogu worktree
`uv run --no-project python artifacts/codex-ktl-q6-08-s25/summary.py ../../../artifacts/codex-ktl-q5-20-s25/drive`

|Miara|Q5-20|Q6-08|
|---|---:|---|
|Ready / zwolnienia do 092-087|6 / 5|UNVERIFIED|
|Najdłuższy krok 092-091|100,946 ms|UNVERIFIED|
|Maks. suma publikacji w klatce|100,9478 ms|UNVERIFIED|
|Klatki z publikacją >4 ms|110|UNVERIFIED|
|Maks. czas klatki jazdy|101,526 ms|UNVERIFIED|
|Klatki jazdy >100 ms|1|UNVERIFIED|
|Postój|6232 klatki, 6572,8719 ms|UNVERIFIED|
|GC|0 dostępnych próbek|UNVERIFIED|

## Zakres i ryzyko

KtlRoot.cs rozdziela publikację NMT, wodę, gotowanie i montaż. W streamingu 16 zamiast 64 płatów na siatkę. KtlSurfaces.cs dzieli budynki według materiału co 1024 trójkąty, drogi co 128 stacji i skrzyżowania co 16 fartuchów (WORKING_VALUE). Podział zwiększa liczbę obiektów i może wydłużyć postój lub aktywację. Siatka kontaktu drogi pozostaje pojedyncza. CSV Q5-20 nie identyfikuje operacji wewnątrz kroku 100,946 ms.

KtlReview.cs zapisuje w gate.txt przekroczenia sumy publikacji, czas pełnych klatek jazdy powyżej progu jako licznik, ukończenie trasy, liczbę kolekcji generacji 0 i sumę alokacji głównego wątku od startu jazdy do końca oczekiwania na ostatni kafel. Limit jazdy 120 s WORKING_VALUE. Alokacje obejmują sondę. Zachowany licznik GC całej klatki w frames.csv może zwrócić -1.

GIS 77/77 (gis.txt). Roslyn player i editor oraz kompilacja KtlFactory PlayMode i EditMode OK z CS0649 (roslyn.txt, compile.ps1). Obejrzano before.png z Q5-20 High 092-092 clear i overcast. Na obu widać ostre granice pól i regularne pasy. Bez uruchomienia Unity, slotu, testów silnika, drive i PNG po zmianach. Bez aktywacji w zwykłym playerze.

Lider powinien zintegrować Q5-20, zachować zmiany sondy i SceneContact przy rozstrzyganiu konfliktów w KtlReview i KtlSurfaces, odtworzyć migawkę według input.txt i po zajęciu heavy uruchomić `pwsh artifacts/q520/lab.ps1` z wyjściem Q6-08. Po próbie zwolnić slot. Sprawdzić 6 Ready, 5 zwolnień, sumę ≤4 ms, zero klatek >100 ms, postój, GC i oba warianty High.
