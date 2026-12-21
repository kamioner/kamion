# Q7-09 · PASS w labie High

Baza pomiaru Q6 fixed/photos, kod odbioru 6d894950cb na gałęzi codex-ktl-q7-09-s25. Migawka 4036/4036, SHA256 manifestu c6adf8716d651c5b61c0d089e9c911373b0498e40dcba328668e3d0a2beb6b14. Bez aktywacji produkcyjnej i bez zapisu do archiwum.

|Win64 Probe|Pary|Ponad 2 cm Q6 → Q7|Maks. teren lub najwyższy kontakt w cm|
|---|---:|---:|---:|
|[Knyszyn](fixed/photos/090-108-wheel.csv)|1024+20|5+5 → 0+0|47,655 → 1,3619|
|[DW678](fixed/photos/092-092-wheel.csv)|1024|0 → 0|1,2878 → 1,2878|

Bez MISS. Próg i najwyższe trafienie jak w Q6. [PlayMode](PlayMode.xml) 2/2 na candidate Q5-07, [jazdy](fixed-PlayMode.log). Knyszyn 4/4 → 4/4, 441 i 394 kroki w kierunku +, 431 i 389 w kierunku −, bez strat i bez odciążenia. DW678 przy 301 m poza jezdnią 394/396 kroków (+/−), straty koło × krok 394/290 → 0/0, bez dodatniego Fz 538/428 → 0/0. [EditMode](EditMode.xml) 2/2 KtlWheelSeam, [budżety GIS](budgets.txt) 77/77.

KtlRoot.cs i KtlCover.cs generują authored_overrides. Przekrój kolizji krawężnika (6 przekroczeń) i dachu (4 przy 1691–1697 m) przechodzi przez pas ±15 cm. Przy 45 m nadal trafia krawężnik, przy 1691 m beton. DW678 ma lokalne wyrównanie do 116,08 m z pary Q6, do 10 m od środka w każdej osi, przejście do 24 m. Wymiary WORKING_VALUE. Zmienia to profil poza drogą. Po stronie sceny poprawiane są kopie kolizji, po stronie KTL także siatka NMT. Zgodność z renderem z bliska UNVERIFIED. Zwolnienie kafla przywraca kolizje sceny.

[Clear](clear.png) i [overcast](overcast.png), Q6 po lewej. Obejrzano osiem par High 1280×720 D3D11, kolejno Knyszyn, jego szew, DW678 i jego szew. Pliki cameras.txt zgodne. Bez widocznej nowej szczeliny z tych kamer. Pozostały różnice pokrycia i ciemne kliny. Visual QA przez Win64 Probe jak w Q6.

Odbiór przywrócony w KtlWheelSeam.cs, KtlWheelSeamPlayTests.cs i KtlReview.cs. Odtworzenie z katalogu worktree w PowerShell z lz4 w PYTHONPATH

    scripts/cli-jobs/wgpy.cmd artifacts/codex-ktl-q7-09-s25/stage.py
    pwsh artifacts/codex-ktl-q7-09-s25/lab.ps1 -FixedPhotos

Slot zwolniony. Cofnięto śledzone skutki Unity, pozostawiono 26 nowych .meta poza commitem. Lider powinien przy integracji zachować wspólny kod odbioru Q6 i powtórzyć pełny zestaw Ktl z nakładką Q7, w tym kontrolę z bliska. Pełnego odbioru innych kart nie wykonywano.
