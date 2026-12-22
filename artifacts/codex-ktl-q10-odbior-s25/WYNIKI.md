# KTL Q10 • odbiór Win64 • 22.12.2026

**Technika FAIL. Obraz FAIL. Decyzja całości FAIL. Nie scalać ani nie aktywować KTL.**

Porównanie Q9 f62c02ff142f3d8bdfce1138c86ce20f3c9ca146 → Q10 ee07708208f91ddde7e4917fff934c00e15dfc28. Pliki z prefiksami q9- i final- zawierają pomiary porównawcze w izolacji. Katalog dowodów na maszynie lidera to C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q10-odbior-s25. Kopia raportu w Git wymaga otwarcia załączników w tym katalogu.

## Pochodzenie, dane i procedura

[gate.csv](gate.csv) zawiera końcowe SHA i kody kontroli przodków (0 oznacza sukces). Wszystkie 15 końcowych exit=0 i raporty obecne na starcie, także zastępstwa 05 i 06 oraz poprawki lidera. Q9 wznowione 03:31, werdykt NIE. 01 pochodzi od Q9, 02–06 od 420d0223d0 z zamrożonym c4187a228c. Końce usuniętych gałęzi odtworzone z rodziców merge w historii main. Siedem kolejnych git merge --no-ff SHA w tym worktree zwróciło Already up to date. Wszystkie poprawki były już w abcb74a0ab. STATUS zachowany. Bez push, zmian main i aktywacji produkcyjnej.

[stage.log](stage.log) i [manifest](input-manifest.json) obejmują 4036/4036 ID Q9 z 4136 w F:, 0 błędów, wszystkie 67 ponownych eksportów. SHA256 7d7503023fe50fd3f9054bd6d7823ca35db3098daf12d6cdc180623496f607f5. Pierwszą próbę na samym F: zachowano w archive-only. Tam DW678 ma 500/1024 ponad 2 cm i photos exit 2. Zgodnie z Q9 przywrócono nakładki Q5/Q7 dla ośmiu zmienionych kafli poza zbiorem 67 ([różnice](delta.txt)). Wyniki na migawce nie dają zgody na bezpośrednie użycie F:.

Unity 6000.3.28f1, GTX 1070, D3D11, High, 1280×720. [DW678](dw678-11.log) i [Knyszyn](knyszyn-w.log) import High materialTier Medium. Wspólne importy i ten sam katalog wejść dla obu wersji. Osobny projekt w artifacts/iso tego worktree z plikami Git danego SHA, wspólnymi wygenerowanymi zasobami, własną kopią narzędzi i wspólną instrumentacją Probe. Projekt generowany, nie dodatkowy worktree. Przed Unity kontrola PHONE_RUN, heavy w try/finally, przebiegi kolejno na pierwszym planie. [Log końcowy](final-lab.txt), [kod procedury](procedure/), [zmiany](files.txt), [pozostawione pliki](untracked.txt). D73 odracza telefon. Pierwszy visual-qa.ps1 -Pc wybrał target Android. Decyzję oparto na powtórzeniu VisualQaRunner w Win64 dla Q9 i Q10.

## Ocena techniczna • FAIL

[Roslyn](final-roslyn.txt) player i editor OK z ostrzeżeniami CS0649. [GIS i GUID](final-budgets.txt) 77 + 1 przeszło, [4624 GUID](final-guid-log.txt) bez konfliktów. Naprawiono składnię testu sąsiadów wody i System.Math w teście dróg. Q10Water.cs przeniesiony razem z meta do Game.World, aby obie istniejące biblioteki testowe widziały typ bez zmiany asmdef. Dostosowano test offline. [Build](final-isolated-build.log) OK. [Logi playerów](final-players.csv) bez Exception ani Shader error. [Kabina](final-cab/player.log) potwierdza w działającym playerze Asphalt i Gravel, Universal Render Pipeline/Lit, supported=True, 5 passów, _NORMALMAP i _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A. Brak osobnego śladu GPU rozstrzygającego wybór binarnego wariantu dla każdego draw call.

### Cztery procesy po 12 288 m

Każdy ukończony z 6 Ready. Zimny bez -warmKtl, bez czyszczenia systemowego cache. Trzy następne z -warmKtl. P99 metodą najbliższej rangi z całych CSV. Pola czasów w ms, kolejno p99 / max. [Obliczenia](final-timing.csv), pliki publication.csv, frames.csv, steps.csv, ready.csv, gate.txt i stream.txt w q9- oraz final-cold, drive, repeat2 i repeat3. Wiersze bez prefiksu dokumentują wcześniejszą próbę.

|Proces|Publikacja Q9 → Q10|>4 Q9 → Q10|Klatka Q9 → Q10|>100 Q9 → Q10|
|---|---|---|---|---|
|cold|0,8767 / 4,5658 → 0,8691 / 27,3472|3 → 9|3,3449 / 22,3939 → 3,1844 / 29,5230|0 → 0|
|drive|0,9884 / 5,7962 → 0,8200 / 25,4616|2 → 7|4,0922 / 34,3588 → 3,3537 / 27,4433|0 → 0|
|repeat2|1,0925 / 5,9939 → 0,8269 / 24,5351|2 → 7|4,6214 / 25,2678 → 3,1336 / 27,0910|0 → 0|
|repeat3|1,0492 / 5,0135 → 0,8902 / 25,4003|1 → 11|4,1275 / 24,9428 → 3,5218 / 27,3732|0 → 0|

8 → **34** przekroczenia publikacji przy wymaganym zerze. W 27 z 34 najdłuższy krok to ForestHlod, wszystkie cztery maksima na 092-089 lub 092-092. Pozostałe najdłuższe kroki to SeamLayers ×2, CoverApply ×2, Handoff i Water oraz jedna klatka bez wpisu kroku. Wcześniejsza izolowana wersja 9e4b5acf66 miała 25 przekroczeń, maksimum 19,3218 ms. Różnice obciążenia maszyny nie pozwalają przypisać zmiany jednej poprawce.

### Pamięć w MiB • FAIL

[Pełne przejazdy](final-memory-peaks.csv), [różnice](final-cost.csv), [punkty nawrotów](final-memory-points.csv). Osobne procesy -drive -warmKtl z próbkowaniem PID. Szczyt sumy w tej samej próbce to PrivateMemorySize64 + DedicatedUsage GPU Windows. SharedUsage i working set podane osobno, bez podwójnego doliczania. Q9 → Q10 maksimum prywatne 1528,793 → 1557,184, dedykowane GPU 611,133 → 613,805, suma jednoczesna 2131,957 → 2147,004. Unity allocated 454,485 → 456,178. Próbek 148 → 138, największy odstęp 392,0 → 262,2 ms. Możliwe krótsze skoki. Wcześniejsza próba ec5927d4fe miała +6,816 MiB.

|Karta|Rodzic → karta|Δ szczytu|Limit WORKING_VALUE|Po nawrotach 1 / 2 / 3|
|---|---|---:|---:|---|
|01|e3d5de7b13 → 420d0223d0|+1,219|4|1034,56 / 1038,16 / 1068,68|
|02|bd9d38dba0 → 316d25106a|−25,480|8|1030,83 / 1057,48 / 1073,53|
|03|bd9d38dba0 → 577192a18d|−15,848|12|1066,98 / 1051,27 / 1054,82|
|04|0133029006 → 9871d57650|**+17,074**|12|1036,96 / 1075,42 / 1097,44|
|05|6b7771401a → a98cc78d52|+3,652|4|1047,38 / 1072,92 / 1049,12|
|06|03e697ee4a → 152e448beb|**+33,906**|8|1135,61 / 1120,73 / 1130,08|
|Razem|Q9 → Q10|+15,047|48|1026,75 / 1082,96 / 1096,77|

Bazy 05 i 06 mają identyczne game/ i wspólny pomiar p56. Osobne buildy kart bez bibliotek testowych. Surowe dane w full-p1, p23, p4, p56, c1…c6 z sufiksem -memory oraz final-memory. Jedna seria na parę, wahania alokatora i środowiska. Ujemne różnice nie dowodzą oszczędności.

Osobny test -returns wczytuje i zwalnia pojedynczo 092-092…087…092 trzy razy, z UnloadUnusedAssets i GC na końcu każdego cyklu. To kontrola cyklu życia fabryki, nie ciągła jazda WorldStreamer. Po powrotach Q9 CPU 908,04 / 943,71 / 949,59 i GPU 121,01 / 121,04 / 121,02. Q10 CPU 905,64 / 961,81 / 975,61 i GPU 121,12 / 121,14 / 121,15. Unity Q10 79,128 / 79,184 / 79,188. Brak narastania niepotwierdzony. Same prywatne bajty nie dowodzą wycieku. Test wsi wykrywa nadal żywe obiekty.

### Testy i kontakt

[EditMode](final-EditMode.xml) **60/71**, [PlayMode](final-PlayMode.xml) **17/23**, bez pominięć. [Każdy test z komunikatem i stosem](final-tests.csv). Q9 historycznie 28/28 i 17/17 przy węższym filtrze. Końcowy filtr Ktl oraz Q10.

- EditMode FAIL w profilach trasy, klasyfikacji Barn → Other, obu wariantach ReplaceLostAtlas, dwóch odtworzeniach lasu (NullReferenceException), czterech wyładowaniach wsi (17/18/13/12 żywych) i LakeShoreMask (204 zamiast <204).
- PlayMode FAIL w wysokości pnia (130,21735 vs 130,36499), MunicipalBend (0/16), liczniku StageThree (29865 vs 21682), styku E=761616,12, masce 109-078 po reloadzie i Q10RoadJourney (MISS 092-091 przy −536,07 / −1024,68). Poprzednio na tej ścieżce pojawiło się też 3,45 cm. Nie osłabiano asercji.
- [01](final-Q10FixOffline.txt) 40/40 i FixJourney OK. [02](final-Q10Field.txt) RGB zgodne, po 0/1024 różnic tagów na dwóch stykach. [03](final-Q10RoadOffline.txt) emisja OK, [sondy](final-roadprobe.txt) FAIL. [Diagnostyka](final-roads-all.txt) z odłożeniem przerwania do końca zachowuje próg i wynik FAIL. 0 przecięć ponad 0,2 mm, 267 MISS na 392940 sond, największa odległość od trójkąta 0,0124 mm po zaokrągleniu w górę. Nie utożsamiać tych drobnych braków z wykrytą w Unity utratą kontaktu. Detail-4 wskaźnik stromości 0,1472 m przy progu 0,02. Dodatkowe 60 par drogi na pięciu szwach bez MISS, max 0,3763 cm.
- [04](final-Q10VillageOffline.txt) odtworzenie i testy uszkodzonych danych OK. [05](final-Q10WaterOffline.txt) i oba testy WaterJourney OK. [06](final-Q10ForestOffline.txt) i ForestJourney OK. To nie usuwa niepowodzeń wymienionych wyżej.
- [Pary](final-contacts.csv) Knyszyn 1024 + 20, maks. 1,3619 i 0,7538 cm. DW678 1024, maks. 1,2878 cm. Wyniki jak Q9, 0/2068 >2 cm. [Jazdy 4+2](final-rides.txt) lost=0 i unloaded=0 na wejściu Q5-07 według procedury Q9. [Pobocza](shoulders.txt) 092-091/090 obie strony i kierunki, 200/201/201/200 kroków z kontaktem, test profilu też OK.
- Sześć przekrojów po 1024 bez MISS. Maksima 1,3 / 4,5 / 2,9 / 202,6 / 4,3 / 2,0 cm jak Q9. Edge-4 E761468 N574719 to NMT_992 ↔ Masonry. Promień dotyka budynku, wysokość samego gruntu w tym punkcie UNVERIFIED.

### Q9-10, 14 i 16

[10](card10/seams.csv) 52/52, 86068 porównań profilu, materiałów, masek i UV po ponownym odczycie, maksymalne różnice maski i UV 0. GroundProfilesSurviveLodAndReload i DrivePublishesMatchingCoverRows OK, TerrainPublishesSameMaskAfterReload FAIL. [14](card14/replay.txt) dwa odczyty po 4036, 1574443 wejścia, 1574451 części, 15497 właścicieli, 34 emisje 109-078. [Bilans](card14/check.txt) zamknięty. Ciągłość miedzy w obrazie niepotwierdzona. [16](card16/records.csv) 133 wejścia Q9, 130 wyemitowanych identyfikatorów zgodnych 1:1, 77 deska / 39 tynk / 14 cegła. Dojścia 8/5/0/0. FarmWindowsReachReadyDrivingTiles OK. Widoczność każdego ID w GPU UNVERIFIED, wyładowanie FAIL.

### Przegląd N1–N9

[Weryfikacja](review.txt) i [testy](final-tests.csv). Zmiany tylko w zakresie odbioru.

|Uwaga|Rozstrzygnięcie i dowód|
|---|---|
|N1|Potwierdzona. Kopia materiału na odrębne źródło, przywracanie oryginału, test różnych renderQueue na czterech LOD po reloadzie OK.|
|N2|Potwierdzona. Pochodna profilu w WorldPBR i WorldSurface dla oświetlenia i cieni. 5408 porównań różnic skończonych poza niedyferencjowalnymi przekątnymi, błąd maks. 1,97×10⁻⁷. To kontrola wzoru, bez odczytu normalnych GPU.|
|N3|Potwierdzona dla brakującej próbki poziomej. Pion uzupełnia tylko pusty narożnik. VerticalCornerFillsOnlyMissingHorizontalSamples OK.|
|N4|Potwierdzona możliwość nagłego obcięcia. Wygaszenie na dwóch tekselach WORKING_VALUE, MarginFadesSymmetricallyIntoAllCuts OK. Obraz miedzy nadal FAIL.|
|N5|Potwierdzona praca na głównym wątku. Wypieczone RGBA w etapowym playerze czyta zadanie dekodujące. Późne sceneLoaded rozkłada BindCollision na kolejne Update i zamyka iterator przed zwolnieniem siatek. Starsza ścieżka PNG oraz fabryka synchroniczna pozostają synchroniczne. Osobne okno między załadowaniem sąsiada a końcem korekty kolizji UNVERIFIED. SeamLayers nadal przekracza budżet.|
|N6|Potwierdzona. Dekodowanie wymusza alfa 255, test z zerowym alfa i uciętym buforem OK.|
|N7|Odrzucona dla obu importów High. W każdej scenie 256 terrain i 512 sprawdzeń transformacji w łańcuchu do korzenia, wyłącznie zerowa translacja, identycznościowa rotacja i skala 1. Inne importy nieobjęte.|
|N8|Potwierdzona. WorldSurface sprawdza _GroundMasks i używa jednej lokalnej pozycji. Kontrola kodu i build obu shaderów OK.|
|N9|Potwierdzona. Wspólne sprzątanie czytników przy błędzie konstruktora, anulowaniu i po pracy. PartiallyDecodedTileClosesOnlyOpenedReaders OK.|

## Niezależna ocena obrazu • FAIL

Według docs/06 §2 i §5 wystarczą widoczne pasy na terenie i prostopadłościany zamiast lasu, by zablokować odbiór. Oba problemy widać w obu pogodach. Do decyzji nie używam wyników wydajności.

[Indeks i SHA PNG](png.csv) obejmuje 168 par. Obejrzałem wszystkie na planszach, wybrane miejsca także w 1280×720. W parach po lewej Q9, po prawej Q10. Pozycje i cele z plików cameras.txt i road.txt zgodne z Q8 w 26/26 photos, 24/24 seams i 10/10 road. Porównanie kabiny 10/10, FOV 70°, pochylenie 6°, dla wody obrót głowy w lewo o 82° WORKING_VALUE. Użyto geometrii i materiałów wygenerowanego ciągnika oraz punktu oczu QA cab-driver na drogach GRF1, wysokości z trafień Q9. To statyczne widoki z kabiny Probe. Lusterka w tym narzędziu nie mają aktywnych kamer odbić, odczyt licznika nie jest prędkością przejazdu. Widoki wody i lasu dzielą punkt na 121-090. Pole 109-078, wieś 080-080, skrzyżowanie 092-090.

|Próba|Clear|Overcast|
|---|---|---|
|Probe, krajobrazy i droga|[18 par](final-player-clear.png)|[18 par](final-player-overcast.png)|
|Probe, przekroje i detale|[12 par](final-edges-clear.png)|[12 par](final-edges-overcast.png)|
|Probe, kabina|[5 par](final-cab-clear.png)|[5 par](final-cab-overcast.png)|
|Win64 VisualQaRunner, DW678|[49 par](final-editor-clear.png)|[49 par](final-editor-overcast.png)|

Edytor pokazuje import DW678 i kontrolne kamery pojazdu. O wyglądzie KTL rozstrzygają obrazy Probe. Referencje fotograficzne są porównaniem materiałów i form, bez założenia identycznej lokalizacji, światła czy FOV. [Autorzy, licencje, adresy i SHA](final-refs.json). Reprodukcje pomniejszone na planszach, poza grą. [Ściernisko Aw58](final-ref-field.png), [DW671 Athantor](final-ref-road.png), [posesja Rakoon](final-ref-village.png), [Puszcza Knyszyńska Krzysztofa Kundzicza](final-ref-forest.png) z lokalnej biblioteki. [Woda](final-ref-water.png) z fotografią [Biebrza pod Rusią, Jerzy Strzelecki](https://commons.wikimedia.org/wiki/File%3ABiebrza_River_at_Ru%C5%9B_01%28js%29%2C_Poland.jpg), [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/). Świt służy wyłącznie ocenie linii brzegu i kierunku odbicia.

### TOP 12 i kryteria kart

Wszystkie wiersze dotyczą **clear i overcast**. Nazwa pliku składa się z katalogu i identyfikatora w tabeli oraz końcówki -High-clear.png lub -High-overcast.png. P0 blokuje jazdę albo odbiór całej sceny, P1 blokuje wizualny PASS danej karty. Obserwacje bez dowodu geometrii opisuję jako obraz, bez przypisywania przyczyny.

|TOP / karta|Plik i miejsce w kadrze|Priorytet, wada i zalecana poprawka|
|---|---|---|
|1 / 02|final-photos/109-078-road, dół i środek. final-seams/detail-5 po obu stronach jezdni. final-cab/field po prawej|P1. Widać kierunek upraw, ale równe szerokie pasy dominują nad gruntem. Na road nie da się pewnie wskazać dwóch sąsiednich działek o naturalnie różnej fakturze. Związać fazę i amplitudę z działką, ograniczyć kontrast z odległością, zachować ściernisko i łąkę.|
|2 / 03|final-photos/080-080-road i 109-078-margin, dolny pas. final-seams/detail-2 i detail-6, środek|P1. Kruszywo, ślady i rozróżnienie żwiru od asfaltu poprawione. Pozostały powtarzalny nadruk i bardzo jasna równa wstęga żwiru. Różnicować zużycie zgodnie z ruchem i krawędzią, skalibrować jasność poboczy.|
|3 / 03|final-seams/detail-4 dół po lewej i wlot po prawej, detail-3 góra po lewej, edge-2 środek u dołu. final-cab/junction prawy wlot|P0. Szeroki klin Q9 zniknął. Pozostała cienka zielona rysa na asfalcie, ostre schodki i przerwanie żwiru przy słupku. Detail-3 ma ucięte lewe odgałęzienie przy granicy widoku. Edge-2 droga urywa się przed lasem. Sprawdzić ciągłość grafu, dociąć wspólne wierzchołki i wyrównać wysokości na jednej powierzchni. Nie dodawać mostu bez danych.|
|4 / 03|final-photos/090-108 prawa górna ćwiartka i 090-108-seam prawa połowa, 092-092-seam lewy dół|P0. Długie ciemne skośne pasy nadal przecinają powierzchnię. Wyodrębnić siatki po ID, sprawdzić indeksy, bounding box, głębokość i współrzędne po przesunięciu początku świata.|
|5 / 04|final-photos/080-080-road po prawej, 082-085-road centralne drzwi, 087-063-road lewa część horyzontu. final-cab/village po prawej|P1. Dwa bliskie domy mają fakturę, wnęki, cokół i krótki chodnik od progu. Płytki urywają się na płaskiej trawie, ciemne otwory i puste obejścia utrzymują efekt makiety. Na 087-063 znikają sylwetki drzew za stodołą. Powiązać dojście z potwierdzonym wejściem na posesję, dodać kontakt z gruntem i naprawić zwalnianie materiałów.|
|6 / 06|final-photos/109-078-road lewy horyzont i 109-078-margin na prawo od środka, final-seams/edge-2 prawa część|P0. Skraj ma pionowe ściany, za bliskimi drzewami pojawiają się poziome zielone pasy. Brakuje dwóch warstw w każdym widocznym skraju. Przejść od podszytu przez rzadsze pnie do koron, zsynchronizować zakresy LOD.|
|7 / 06 i dalszy las|final-photos/095-140, 096-142, 101-139 niemal cały teren. final-cab/forest na prawo od łuku, final-cab/village po lewej|P0. Półkole z Q9 zastąpiła ciemna siatka płyt. Na wysokości wzroku las wygląda jak prostokątna bryła. Sprawdzić alfa, atlas, UV ścian i dachów HLOD oraz przejście przy zmianie dystansu. Zmierzyć osobno ForestHlod po podziale publikacji.|
|8 / 03|final-photos/090-108-seam i 092-092-seam pionowa granica w środku, final-seams/edge-1 środek|P0. Ostra różnica koloru i szczegółowości sceny oraz KTL. Na 109-078-margin dół i detail-3 środek nie widzę otwartego prześwitu w jezdni, ale ciągłość całej trasy nie jest potwierdzona. Sprawdzić oba materiały w tym samym świetle, mipy i wspólne próbki po obu stronach.|
|9 / 02|final-photos/087-063 dół i prawa strona, 092-092 przy jasnych polach. final-seams/edge-4 prawa połowa, edge-5 środek|P1. Prostokątne uskoki pokrycia i twarde krawędzie działek. Interpolować odległość do rzeczywistej granicy bez mieszania kategorii, ustalić fazę w metrach świata.|
|10 / 05|final-photos/121-090 lewa dolna połowa, 121-090-road po lewej między pniami. final-seams/edge-2 górna połowa i final-cab/water środek po lewej|P1. Między pniami widać falowanie, ale jezioro i rzeka z góry są niemal jednolicie grafitowe. Nie potwierdzam czytelnej fali i zmiany odbicia na obu akwenach. Skalibrować odbicie nieba i mipy normalnych, sprawdzić w ruchu brzeg i migotanie.|
|11 / 02|final-photos/109-078-margin zielona plama w środku, final-seams/edge-5 poniżej środka i edge-6 ukośna linia w trawie|P1. Brak ciągłej czytelnej miedzy. Rzędy załamują się w dole po lewej. Skontrolować maskę po malowaniu, wspólną wysokość i pochodne UV na granicach trójkątów.|
|12 / 06|final-photos/121-090-road dolna połowa, final-seams/detail-2 prawa góra i edge-1 prawa połowa|P1. Dodane niskie rośliny są miejscami czarne, jasne pnie stoją na jednolitej powierzchni, widoczne drobne punkty w oddali. Test pni ma odchylenie ok. 14,76 cm. Próbkować wysokość z finalnej siatki, zweryfikować alfa, cienie kontaktowe i odległość wyłączenia instancji.|

[Histogramy](final-histogram.csv) rozdzielają źródłowe mapy i gotowe obrazy po tonemappingu. Wartości kodowe RGB p01 / p50 / p99 asfaltu 103,101,99 / 128,124,121 / 157,152,148 i żwiru 131,128,119 / 170,166,155 / 215,210,196. Przy okresach z KtlSurfaces.cs wzdłuż drogi asfalt ma 512/4,04 ≈ 126,7 teksela/m, żwir 256/2 = 128. Q10RoadCut interpoluje UV na cięciach. Kanał B mediany map normalnych 254 i 250. Nie jest to pomiar liniowego albedo z GPU. Kierunek śladów i różnicę materiałów widać, ale na wlocie detail-4 występuje poprzeczny szew. Gęstość ekranowa każdego LOD i kierunek normalnych każdego trójkąta pozostają UNVERIFIED.

## Decyzja dla lidera

Wstrzymać integrację. Najpierw odtworzyć ForestHlod na 092-089 i 092-092 oraz MISS w Q10RoadJourney i na wlotach. Rozdzielić koszty publikacji i usunąć ciemne ściany dalekiego lasu. Potem ponowić próby 04/06 i rodziców na spokojnej maszynie, zbadać pozostałe żywe obiekty i przeliczyć pełną serię. Zachować migawkę oraz nieudane próby. Oddzielnie uzgodnić eksport F: z nakładkami, bo wynik kontaktu zależy od danych.

Bez push, bez zmian main, bez aktywacji KTL, bez telefonu i bez modyfikacji źródłowego archiwum. Nie naprawiałem poza zakresem N1–N9 wszystkich wykrytych wad kart. Narzędzia robocze i logi są w katalogu dowodów. Po Unity przywrócono śledzone efekty uboczne, 15 nowych nieśledzonych .meta nawigacji pozostawiono na dysku bez commitu.
