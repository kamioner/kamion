# Karta 336 · podlaskie-090-138 · ADR 0722

**Odbiór częściowy.** Świat offline gotowy. Połączenie 14 przerwane w zadanym zestawie tras. Lider powinien sprawdzić objazd albo zmienić trasę kontrolną sąsiada przed importem.

## Ślady i pomiary

Gałąź tile-podlaskie-090-138-r2-s25, aktualizacja do 34fe6afc2d, region c528c30f65, punkty e6eb6da245, świat dc93dee269, testy 78fad20781. Zakres zmian obejmuje Data/Regions/podlaskie-090-138, ADR 0722, STATUS.md i ten katalog. Plik nawigacji z generatora przeniesiony tutaj do integracji lidera. Bez zapisu w głównym katalogu artefaktów poza worktree.

- CheckOnly i DetachDerived po 12 plików, kod 0 (check.log, stage2.log). Pierwsza próba stage.log odrzucona przez alias C, użyto fizycznej ścieżki E tego samego worktree. Prywatne derived i generated. Gotowe manifesty prep6 zamiast sieciowego ingest i nowego WFS. NMT 2025, orto 2024 po 4 arkusze, powiat 2001. SHA wejść w manifestach, wyników w build_manifest.json i sha.csv (248 plików, 787469960 B).
- EPSG:2180 [756491,673023,758539,675071], kotwica [757515,674047,126], PL-EVRF2007-NH. NMT 2049² od 121,94 do 141,39 m, orto 8192², brak luk w obu. 64 GLB High i 64 Low. Plan 17192,1 m i 276 budynków WORKING_VALUE, graf 16791,653 m i 314 budynków, 140 węzłów i 144 krawędzie. Różnice względem planu −400,447 m i +38. Brak wcześniejszego świata do porównania.
- Czas w time.txt, region 71 s, world 1728 s, export 10 s. tests.log obejmuje cztery wymagane moduły, 75 zaliczonych, 2 pominięte. obstacles.json dla 517 punktów DK8 bez kolizji, przeszkód wizualnych i braków powierzchni. Poza trasą world.log podaje 4 lane_blind_end i 2 marking_off_carriageway.

## Drogi i ograniczenia

DK8 1032,871 m od S [757405.639,673023] do W [756491,673502.847]. Oba kierunki OK (dk8.log, reverse.log). OSM podlaskie-261108 trunk, dwa pasy, maxaxleload 11,5 t, brak oznaczenia budowy i jawnego zakazu HGV w grafie. Relacja 8691910 wymaga jazdy prosto z 262894486 na 308195760. Skrajnia 4,5 m domyślna. Aktualny stan robót, znaki i legalność w terenie UNVERIFIED.

Rajgrodzka E [758539,673072.855] do W [756491,674237.214] przechodzi przez 24 węzły (raj.log). Próba E do W DK8 kończy się brakiem ścieżki (link.log). Nie potwierdzono odwrotnej trasy Rajgrodzkiej. seams.md i seams.json po powtórzeniu w UTF-8 zastępują nieudane wydruki cp1250. W 6, E 1, S 6 przecięć, zero FAIL i UWAGA, cztery wiersze przejść ADR 0275. Na DK8 Z zgodne po obu stronach W 130,84 m i S 126,74 m. Na N w1161621617 [756695.793,675071], brak 090-139 do porównania. Bez potwierdzenia całego korytarza do 089-150 i pełnych profili NMT sąsiadów.

## Obraz i dalszy odbiór

Obejrzano zestawienie czterech map QA i dwóch rzutów (preview.jpg, junctions, PNG). Na DK8 oś na zdjęciu biegnie wzdłuż jezdni, detektor dla sześciu próbek wskazuje medianę −5,19 m, IQR 3,69 m przy odległości BDOT 0,13 m. Sprawdzić ręcznie przed zmianą osi. Przy Barwnej sprawdzić dojazd naprzeciw wlotu, widoczny na orto, niewidoczny na rzucie. Nie przypisano typologii ani szerokości bram bez potwierdzenia. Odbiór wjazdów, przystanków, dominant i skrzyżowań z kabiny oczekuje. Brak uzgodnienia importu Win64. Nie uruchamiano Unity, High clear/overcast, pomiaru VRAM, tekstur ani jazdy przez szwy.
