# B-039 (P2) · determinizm streetscape

**Wynik PASS offline.** `bialystok-industrial-c` na NMT 2049², Python 3.12.16, baza `392369b26`. ADR 0096 miał porównanie seedów 4 i 9. Późniejsze K3b miało 0 i 31337 na płaskim NMT z pominięciem dalekiego planu. W tej próbie wybrano `PYTHONHASHSEED=1` i `42`, po dwa przebiegi na seed, z osobnymi fizycznymi kopiami wejść. [ADR 0096](../../docs/adr/0096-worldgen-determinism.md) · [K3b](../../docs/reports/WORLDGEN-K3B-2026-11-16.md)

| Konfiguracja | Zgodne ścieżki / sprawdzone | Pierwszy różniący się plik |
| --- | ---: | --- |
| 1/1 ↔ 1/2 | 1270 / 1270 | brak |
| 42/1 ↔ 42/2 | 1270 / 1270 | brak |
| 1 ↔ 42, wszystkie 4 pary | po 1270 / 1270 | brak |

**Przed i po.** W obu eksportach 64 chunki High, 64 Low, 64 pliki instancji, 151 899 instancji i 116 680 trójkątów dalekiego planu High. Porównanie objęło 197 plików świata, 94 pliki biblioteki obiektów, znaków i tekstur, 19 plików `generated`, manifest dalekiego planu, cache GIS i 958 plików `art-source/world`, w tym istniejące zasoby. Sumy wszystkich czterech list są identyczne (`4657685a5ba4a01a6825379b621857c60666683b9a4b7742f418bbc62e27d82e`). [Macierz](matrix/matrix.json) · [Wejścia SHA-256](matrix/inputs.sha256.json) · [Pierwsza lista](matrix/seed-1-run-1.sha256.json) · [Ostatnia lista](matrix/seed-42-run-2.sha256.json)

**Zakres i weryfikacja.** Pierwszy przebieg zatrzymał się po eksporcie bliskiego planu, ponieważ w kopii brakowało `Data/Admin/powiaty_prg.geojson`. Po uzupełnieniu wejścia wznowiono sam eksport dalekiego planu z tym samym seedem. Trzy pozostałe przebiegi przeszły od początku do końca. KRTG i odbiór Unity są poza pomiarem. Cztery bramki budżetowe wraz z regresjami deterministycznymi zaliczyły 88/88 prób w obu sesjach pytest. [Log wznowienia](matrix/seed-1-run-1-far-field.log) · [Log pytest](pytest.log)

**Dowód wizualny.** Obejrzano parę `stretch_05_docks` w Blenderze na geometrii High. Lewy obraz to 1/1, prawy 42/2. Położenie naczep, roślin i krawędzi bez widocznych różnic. Overcast różni się na 15 z 455 400 pikseli (maks. 1/255 w kanale RGB), bezchmurny `lowsun` na 18 (maks. 2/255). [Pomiar](pixels.json)
![Overcast — seed 1 po lewej, seed 42 po prawej](porownanie-overcast.png) ![Lowsun — seed 1 po lewej, seed 42 po prawej](porownanie-lowsun.png)

**Pliki.** `STATUS.md` oraz `artifacts/codex-b039-determinism-s25/{matrix.py,run.ps1,render.ps1,WYNIKI.md}`. Kafle do redo nie są wymagane. Wdrożenie ogranicza się do procedury i dowodów QA.

**Dla lidera.** Po fali 20 `git merge --no-ff codex-b039-determinism-s25`. Na aktualnym imporcie `WorldC` sprawdzić, czy brak `PHONE_RUN`, zająć `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b039-integracja` i wyrenderować `foreach ($pogoda in 'clear','overcast') { pwsh scripts/visual-qa.ps1 -Scene WorldC -BuildTarget Win64 -Pc -Tier High -Lighting $pogoda -Cameras 'stretch-05-docks' -Width 1920 -Height 1080 -OutputDir "artifacts/codex-b039-determinism-s25/Unity-High-$pogoda" }`. Obejrzeć PNG i zwolnić slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner b039-integracja`.
