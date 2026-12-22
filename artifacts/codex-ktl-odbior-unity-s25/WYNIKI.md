# Odbiór KTL etapu 3 po integracji fabryki — NIE

Win64 ładuje 6/6 kafli. Każda publikacja powoduje przycięcie, w najgorszym przypadku prawie sekundę. Brakuje widocznej wody i podziału pól. Na styku z DW678 zmierzono różnicę wysokości 27,1 cm. Nie włączać etapu 3 w buildzie dla graczy.

## Próba

21.12.2026, Unity 6000.3.28f1, Win64 laboratoryjny, GTX 1070, D3D11, High 1280×720. Fabryka 36d11241af włączona lokalnie. Pomiary przed zmianą NMT i po niej dotyczą tej samej maszyny i oryginalnego archiwum F:. Wyniki pochodzą z pojedynczych przebiegów, bez wnioskowania o docelowym FPS.

[Przed](retest/before/contact.jpg) · [Po](retest/final/contact.jpg) · [24 oryginały High](retest/final/photos/) · [24 zdjęcia szwów](retest/final/seams/) · [Pozycje kamer](retest/final/photos/cameras.txt). Zgodność list kamer przed i po sprawdzona. Obejrzano zestawienia PNG clear i overcast. Pierwszą próbę z ukrytym oknem i czarnymi zdjęciami odrzucono.

![Kafle i porównania High, każda para clear i overcast](retest/final/contact.jpg)

ID poniżej mają przedrostek podlaskie-. Współrzędne w metrach EPSG:2180. Udziały według pól wielokątów sekcji 3 w [audycie](retest/audit.txt). Wybór spośród co dwunastego poprawnie odczytanego pliku. Wieś roboczo oznacza pola z 1–99 budynkami.

|Próba|ID|Obserwacja|
|---|---|---|
|Pola|109-078, 082-085, 087-063, 080-080|83–93% pól. Brak podziału gruntu, proste bryły. 109-078 SW 795403, 550143.|
|Las|095-140, 096-142, 101-139|100% lasu w danych, z wysokości kamery widać drobne punkty i zieloną płaszczyznę. 095-140 SW 766731, 677119.|
|Woda|121-090|56,35% w danych. Brak widocznej tafli, SW 819979, 574719.|
|Styk DW678|092-092 i dw678-11|Ostra zmiana koloru i szczegółowości, środek granicy 761611, 580863.|
|Styk Knyszyn|090-108 i knyszyn-w|Tekstury pól urywają się na granicy, środek 758539, 612607. Zastępuje dk65-grajewo-05 bez lokalnych chunków.|

Sceny High zaimportowano z istniejących danych. W teście zdjęć fabryka buduje pojedyncze kafle, dla dwóch styków doładowano prawdziwą scenę sąsiada. Szare tło poza pojedynczym kaflem wynika z izolacji. KtlRoot czyta NMT, drogi, budynki i punkty, pomija sekcję pokrycia. Oba warianty pogody pokazują tę samą wadę.

## Streaming

WorldStreamer, lokalny graf siedmiu regionów, start dw678-11, następnie 092-092, 091, 090, 089, 088, 087 w kolumnie 092. Przejazd kamery 12 288 m na południe przy E 761611, wysokość 245 m EVRF, clear. Przyspieszony krok 8 m na klatkę i oczekiwanie 80 m przed niegotową granicą to WORKING_VALUE. Brak fizycznej jazdy zestawem, weryfikacji pełnego grafu gry i pomiaru w produkcyjnym buildzie. Faza zdjęć oddzielona od próby czasowej.

|Pomiar|Przed|Po podziale NMT|
|---|---:|---:|
|Liczba klatek|2280|2431|
|p50 / p95 / p99 ms|1,203 / 1,981 / 2,960|0,831 / 1,386 / 2,042|
|Najdłuższa klatka ms|1108,87|991,53|
|Klatki powyżej 100 ms|7|6|
|Fabryka min–max ms|328,30–1103,00|245,06–985,30|
|Maks. próbkowana pamięć Unity MiB|319,98|320,99|
|Ostrzeżenia Fast Midphase w przejeździe|3|0|

[CSV przed](retest/before/drive/frames.csv) · [CSV po](retest/final/drive/frames.csv) · [Fabryka](retest/final/drive/builds.csv) · [Log](retest/final/drive/player.log) · [Statystyki](retest/summary.txt). Czas między wznowieniami coroutine, percentyle metodą najbliższej rangi w górę, bez rozgrzewki. GetTotalAllocatedMemoryLong próbkowane raz na klatkę nie obejmuje całego RSS, VRAM ani szczytów wewnątrz klatki. W końcowym przebiegu zapis tekstu CSV przeniesiono poza pomiar. Nie przypisuję całej różnicy podziałowi NMT.

Po zmianie sześć klatek trwało od 245,83 do 991,53 ms, stąd p99 nie pokazuje problemu. Fabryka kolejno 985, 677, 775, 684, 322, 245 ms. Od zlecenia do Ready według P1 odpowiednio 1018, 700, 800, 704, 336, 258 ms. [Stan końcowy](retest/final/drive/stream.txt) potwierdza 6 Ready, 5 zwolnień i current=6. Wstępny odczyt KtlReader w edytorze miał p50/95/99 8,45/13,42/24,69 ms, bez tworzenia geometrii.

## Kolizje i geometria

![Zbliżenia i granice clear i overcast](retest/final/seams.jpg)

- 5125 par próbek NMT na pięciu granicach KTL zgodnych co do centymetra. Zbiory pozycji końców dróg zgodne, kolejno 5, 11, 2, 1, 1. Nie dowodzi to ciągłości asfaltu.
- W playerze 6 × 1024 par promieni co 2 m, 5 cm po każdej stronie. 12 288 trafień, zero chybień w próbie. W parach NMT–NMT największa różnica 4,6 cm. Wynik nie wyklucza szczelin między próbkami.
- [DW678 / 092-092](retest/final/seams/detail-1-High-clear.png) przy 760888, 580863 daje 116,086 i 115,815 m. [15 par](retest/final/seams/edge-1.csv) przekroczyło roboczy próg 10 cm. Na 092-092 / 092-091 przy 761620, 578815 różnica kontaktu drogi i terenu 13,2 cm.
- [092-091 / 092-090](retest/final/seams/detail-3-High-clear.png) przy 760602,20, 576767 widoczne kliny gruntu i poszarpane pobocze. Ciągłość kontaktu kół pozostaje niezweryfikowana.

Poprawiono obsługę ukończonego odczytu w playerze, równolegle identyczną zmianę wniósł commit fabryki 1f9c4ea4f3. Wyłączenie Fast Midphase podniosło maksimum do 4629 ms, więc tę próbę odrzucono. Wersja końcowa dzieli NMT na cztery pasy po 512 m, zachowuje wspólną siatkę próbek i normalne. Test PlayMode sprawdza raycast przy obu krawędziach każdego pasa. Zero ostrzeżeń także w zdjęciach i próbie szwów.

## Kompletność i decyzja

[Archiwum](retest/read.csv) ma 4036 plików, 4034 wpisy manifestu i 4029 poprawnych odczytów Unity. Siedem plików ma wersje 2/1/1 zamiast 2/2/1. ID i SW w [audycie](retest/audit.txt). Poza manifestem 115-072 i 115-073. [Kopia z dziewięcioma plikami Q5-03](retest/candidate/read.csv) przeszła 4036/4036, archiwum bez zmian. Pełny odczyt wykonano przed integracją fabryki. Wpis factory=False w retest/activation.txt dotyczy tej wcześniejszej fazy. Fabrykę sprawdzono w playerze na próbie.

[Testy GIS 77/77](retest/final/budgets.txt), [EditMode 2/2](retest/EditMode.xml), [PlayMode 2/2](retest/PlayMode.xml). Zmiany własne względem fabryki obejmują KtlAcceptance.cs, KtlFactoryPlayTests.cs, KtlReview.cs z meta, LabBuild.cs, KtlRoot.cs, KtlLab.cs, STATUS.md oraz dowody. Unity utworzyło też 26 nieśledzonych .meta, pozostawionych poza commitem. Ustawienia projektu przywrócono.

Lider powinien zatwierdzić publikację zweryfikowanego zestawu Q5-03 z manifestem, zintegrować kod odbioru z fabryką i po kartach Q5-04–07 powtórzyć pomiar oraz przejazd ciężarówką. Laboratorium buduje TileLab.LabBuild.Review po imporcie obu scen High. Po zajęciu slotu heavy uruchomić Probe.exe w widocznym oknie z argumentami -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -ktl 1 -ktlDir F:\kamion-archiwum\ktl-podlasie -review <istniejący_katalog>. Zdjęcia bez dodatkowych flag, pomiar z -drive, szwy z -drive -seams. Każdy przebieg do osobnego katalogu.
