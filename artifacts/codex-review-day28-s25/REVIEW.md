# Przegląd scaleń main z 28–29.11, sesja 25

Sprawdzono 49 scaleń z pierwszego rodzica od `2df09cefd^1` do `c028de95931e65a1709cb6e4cadf547aa74ebac9`. W chwili ustalenia zakresu lokalny `main` wskazywał `e4b886f7`, jeden commit aktualizujący wyłącznie `HANDOVER.md` po ostatnim scaleniu. Numery linii odnoszą się do `c028de959`. [Lista scaleń](scope-merges.txt)

**Wynik: 4 × P2, 2 × P3, 0 × P0/P1.** Trzy zgłoszenia odtworzono lokalnie, trzy mają scenariusze testowe oparte na odczycie kodu.

## P2

### 1. Wznowienie buildu #11 może zaliczyć pomiar z innego buildu albo utrwalić `INVALID`

- **Miejsce** `artifacts/build11-s25/measure.ps1:279`, `:314`, `:339–348`. Tożsamość przebiegu jest już zapisywana w `scripts/pc-metrics.ps1:89–100`, `:157`.
- **Scenariusz** Po przerwaniu serii istnieje `pc-report.json` z werdyktem `INVALID`. Po usunięciu przyczyny lider uruchamia udokumentowane `-Resume` z tym samym EXE i przebieg zostaje pominięty. Przy wymianie buildu pod tą samą ścieżką skrypt również pomija dotychczasowy raport i `Summary` czyta go jako wynik bieżącej serii. Raport zbiorczy nie identyfikuje buildu poszczególnych przebiegów.
- **Reprodukcja wykonana** W katalogu `runs/ref-knyszyn-w-high60` zapisać `pc-report.json` z `{"verdict":"INVALID"}` i `pc-metrics-meta.json` ze starym `buildGitSha` i `contentHash`. Uruchomić `pwsh -NoProfile -File artifacts/build11-s25/measure.ps1 -DryRun -Steps Measure -Resume -Exe fixture-new-build/Kamion.exe -OutDir <katalog>`. Wynik to `SKIP (resume)` dla pierwszego przebiegu. Test regresyjny powinien zaplanować powtórkę dla nieważnej próby i odrzucić metryki o innym `contentHash` lub argumentach. [Log](repro-resume.txt)

### 2. Reimport fali 17 może potwierdzić sceny ze starych danych mimo naprawy wejścia

- **Miejsce** `artifacts/regen-wave-17-s25/reimport-all.ps1:27–37`, `:60`, `:121–135`, `reimport-worker.ps1:23–30`, `:36–52`, `reimport-files.ps1:15–22`.
- **Scenariusz** Po częściowym imporcie poprawiono lokalną teksturę albo bibliotekę w `Data/raw/derived/<kafel>` bez zmiany rewizji Git. Koordynator ponownie używa `library.ready` i markera `.seeded`. Worker dla kafla oznaczonego `done` sprawdza same nazwy plików i omija kontrolę świeżego logu, podstaw drzew i koliderów. Marker `published` pozwala też pominąć kopiowanie po podmianie pliku docelowego. Skrypt może zapisać `reimport.complete` i wypisać `54/54`, choć część scen reprezentuje wcześniejsze dane.
- **Test** W testowym katalogu przygotować pięć plików oczekiwanych przez `Assert-TileScenes` i ich `.meta`, zapisać markery importu i publikacji. Zmienić bajty tekstury wejściowej albo `Instances.asset` celu przy tym samym SHA. Wznowienie powinno rozpoznać zmianę i zaplanować ponowny import lub publikację. Pełny reimport jest `UNVERIFIED`.

### 3. B‑16 z przecinkiem w nawiasie wypada z generatora oznakowania

- **Miejsce** `tools/worldgen/streetscape/signs_route.py:51–64`, `:83–94`, `:120–132`.
- **Scenariusz** Parser dzieli cały `traffic_sign` po przecinku przed rozpoznaniem wartości w nawiasie. Dla `PL:B-16[3,7];PL:A-7` zostaje wyłącznie A-7. Ten sam limit z kropką albo z `maxheight=3,7 m` tworzy B‑16. Wspólny parser jednostek dodatkowo obrabia `3.7 t` jak `3.7 m` dla B‑16, a rozszerzenie o `m` zaczyna akceptować `PL:B-33[40 m]`. Odnalezienie takich wartości w przypiętym źródle OSM pozostaje `UNVERIFIED`.
- **Reprodukcja wykonana** `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-review-day28-s25/repro-gis.py`. Test regresyjny powinien oczekiwać obu znaków dla wariantu przecinkowego i odrzucić jednostki niepasujące do kodu. [Wynik](repro-gis.txt)

### 4. Visual QA klasy IV nadal renderuje szkła po wyłączeniu opcji w kamerze bez okienek

- **Miejsce** `game/Assets/_Project/Editor/VisualQA/VisualQaRunner.cs:79–86`, `:222–237`, `game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:864–868`, `game/Assets/_Project/Vehicle/Runtime/RenderTextureMirror.cs:311–327`, `:541–547`.
- **Scenariusz** Dla `-qaWideGlass off` i kadru kabinowego bez okienek `ForceRender` ma wartość `false`, więc `!ForceRender || wide` włącza obie kamery klasy IV. Następne `RenderNow()` przypisuje obraz do fizycznych szkieł. Player z tym samym ustawieniem wyłącza obie kamery niezależnie od HUD i przywraca materiał bazowy. Kadr może więc potwierdzić stan przeciwny do tego, który widzi gracz.
- **Test** Render tego samego kadru kabinowego z widocznym dolnym szkłem i `drivingHudMirrorInsets=false` w trybach `-WideGlass on` i `-WideGlass off`. Dla `off` oczekiwać 0 renderów klasy IV, pustej tekstury i materiału bazowego. Obraz po zmianie jest `UNVERIFIED`.

## P3

### 5. Przedłużony pień obniża koronę w wypieku widoczności nieba

- **Miejsce** `game/Assets/_Project/World/Import/InstanceImporter.cs:254–258`, `:571–588`, `game/Assets/_Project/World/Import/WorldSkyBake.cs:154`, `:181–187`.
- **Scenariusz** Import wydłuża część siatki poniżej podstawy, a wypiek wyprowadza wysokość przesłaniającej korony z pełnych granic wydłużonego LOD0. Dla pionowego drzewa o skali 1, granicach wysokości 0–10 m i wydłużeniu 1 m dół korony w obliczeniach przechodzi z **3,50 m do 2,85 m**, mimo że wierzchołki korony stoją w tych samych miejscach. Przy przechyle przesunięcie środka granic wpływa również na położenie dysku w poziomie. Wpływ na gotowy wypiek i obraz jest `UNVERIFIED`.
- **Test** Wypiec kontrolną parę identycznych drzew z `groundBaseDepth=0` oraz `1` przy tej samej macierzy. Pozycja i granice dysku korony powinny być równe. Przypadek testowy powinien objąć również przechyloną macierz.

### 6. Medale jednego ramienia latarni w Tykocinie mają odwrócone normalne

- **Miejsce** `tools/worldgen/streetscape/props.py:398–406`.
- **Scenariusz** Dla `sgn < 0` zmienia się położenie środka medalu w osi Y, ale nie orientacja jego pierścienia. Warunek XOR odwraca kolejność wierzchołków obu ścian tego ramienia, więc powierzchnie wskazują do wewnątrz. Przy odrzucaniu tylnych ścian od strony obserwatora widać dalszą płaszczyznę zamiast bliższej. Efekt w grze pozostaje `UNVERIFIED`.
- **Reprodukcja wykonana** `repro-gis.py` wywołuje produkcyjne `lamp_heritage()` i sprawdza iloczyn wektora normalnego z kierunkiem na zewnątrz. Wynik **12/12** poprawnych trójkątów ramienia `+Y` i **0/12** ramienia `−Y`. Test po korekcie powinien oczekiwać 12/12 po obu stronach. [Wynik](repro-gis.txt)

## Weryfikacja

- Cztery obowiązkowe bramki przez `wgpy.cmd`: **62/62 PASS**, 62,00 s, kod 0. Dodatkowe testy celowane osadzenia, propsów i jezdni, poboczy, szpalerów, kukurydzy, cieni, znaków, klepisk, mostu i zakazów skrętu: **92/92 PASS**, 66,26 s, kod 0. Testowano migawkę po scaleniach. Porównania całych bramek z bazą i pełnego pytest GIS nie wykonywano. [Bramki](pytest-gis.txt) · [Zestaw celowany](pytest-targeted.txt)
- Przejrzano też obsługę przycisków klaksonu i zapis przypisań w Boot, tryby odcięcia roślinności, limit mipów atlasów, rozdział asfaltu parkingowego, zwalnianie zasobów streamingu, szwy oraz przygotowanie kolejek fal 14–17. Wcześniejsze recenzje s25 i s25b posłużyły do sprawdzenia statusu zgłoszeń po kolejnych scaleniach. Testy C#/PlayMode, kompilacja shaderów, fizyka koliderów i odsłuch pozostają `UNVERIFIED`.
- Obejrzano archiwalne cztery PNG z fali 15 dla `look-tykocin-czarniecki` w High. Na arkuszu lewa kolumna to stan przed, prawa po, górny rząd clear, dolny overcast. W fazie po widać ozdobną latarnię w prawym górnym rogu. Kadr nie rozstrzyga normalnych medalu, zachowania po przełączeniu LOD ani odbioru bieżącej migawki. [Arkusz PNG](archiwum-tykocin-high.png)
- Zakres wykonania obejmował odczyt, próby w pamięci, suchy przebieg PowerShell i pytest. Unity, nowy visual QA, build #11 i regenerację pominięto na polecenie użytkownika. Kod produkcyjny i ustawienia projektu pozostały bez zmian.
