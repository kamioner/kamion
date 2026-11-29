# Fala 16 — klin trawy w Mońkach i obrzeże ścieżki na S8

Gałąź `codex-w16-p1-monki-s25`. Poprawka generatora w `88672fa4f`.

## Mońki · P1

Próbka ze środka obszaru RGB `(1590, 973)` trafia w odchyloną na zewnątrz ściankę trawnika `plot_lawn` na warstwie `plot_ground`. W GLB pod próbką jedna krawędź łączy punkty `(-957,244; -884,151; 170,345)` oraz `(-957,649; -884,347; 170,045)` w lokalnych współrzędnych E, N i wysokości EVRF2007 w metrach. Rzut poziomy tej krawędzi wynosi 0,450 m. Unity odtwarza `TerrainBand` po węzłach regularnej siatki LOD0. Po pominięciu wstęgi pobocza poza tą siatką promień trafia przed poprawką w skarpę `plot_lawn` i po poprawce w `terrain_grass`. [Promienie po poprawce](ray-monki-po.txt)

`4fcd971b9` naprawił rozpoznanie zewnętrznego pierścienia w `paved._edges`. Od tej zmiany boczna skarpa trawnika o głębokości 0,30 m i nachyleniu 1:1,5 rozkłada się na zewnątrz obrysu, także przed płotem. Materiał `plot_lawn` ma jaśniejszy tint niż `terrain_grass`, zgodnie z ADR 0114. To tłumaczy kanciastą granicę zmiany w obu pogodach. Porównanie końców gałęzi fali 15 i 16 wskazało zmiany berberysu w katalogu `streetscape`. Poprawka strony pierścienia była już dostępna przed rozpoczęciem fali 16 i ujawniła się przy regeneracji. Log `monki-e` z fali 16 wykazuje 0 sekcji `verge_flora`. [Promienie Mońki](ray-monki-before.txt)

`tools/worldgen/streetscape/paved.py` daje trawnikom pionową ściankę w obrysie i zachowuje głębokość 0,30 m. `tests/gis/test_pavements_0237.py` sprawdza oba kierunki pierścienia. Obydwa warianty odtworzyły 0,45 m wysięgu na starym kodzie i przechodzą po poprawce z wysięgiem 0 m. Poprawka wykorzystuje istniejące części siatki i materiał.

| High PC, `route-s0146` | Przed falą 16 | Fala 16, przed poprawką | Po poprawce |
| --- | --- | --- | --- |
| Clear | (82, 91, 59) | (153, 162, 105) | (82, 91, 59) |
| Overcast | (49, 57, 33) | (106, 116, 64) | (50, 58, 33) |

Próbka to średnia 8-bitowego RGB z 20 × 20 px od `(1580, 963)` w klatce 1920 × 1080, jak w raporcie krytyka. Jako stan „przed poprawką” wykorzystano zapisane rendery Win64 fali 16. Kamery izolują kafel przez `-Neighbours none`. Przebudowa używała bieżącego kodu gałęzi, który obejmuje też zmiany scalone po fali 16. [Kadry fali 16](fala16/) · [Logi stanu przed poprawką](logi-fala16/)

W obu pogodach szeroki kanciasty klin zniknął. Trawa przy cokole jest tonalnie spójna z poboczem. W zbliżeniu nadal widać wąską linię wzdłuż podstawy cokołu. Na planszach stan wadliwy znajduje się po lewej stronie, a wynik poprawki po prawej. [Clear](porownanie/clear-detal.png) · [Overcast](porownanie/overcast-detal.png) · [Pełny kadr clear](porownanie/clear-kadr.png) · [Pełny kadr overcast](porownanie/overcast-kadr.png) · [Pomiary RGB](rgb.txt)

## S8 · P2

W `roundabout-01-above` promienie z ciemnego rantu trafiają w boczny pas `curb_concrete` przy `cycle_asphalt`. Cztery odcinki pomiarowe (po dziewięć próbek na odcinek) dały górę obrzeża 0,20–0,41 m ponad gruntem 1 m. Ścianka ma 0,33 m od góry do dołu, w tym 0,03 m ponad ścieżką. W modelu siatki 1 m pod jej stopą punktowo wychodzi do 0,084 m prześwitu. Pomiar obejmuje przekątne generatora i model TerrainBand bez prostowania granic bloków. Prześwit z kamery kierowcy pozostaje `UNVERIFIED`. P2 otwarte. [Trafienia promieni](ray-s8.txt) · [Przekroje](s8-profile.txt) · [Detal S8 clear](s8-edge-detail.png) · [Detal S8 overcast](s8-edge-overcast.png)

## Kafle do następnej fali

Audyt GLB i terenu objął 54/54 kafle z obu kolejek. Kryterium pomiaru to fragment skarpy z wysięgiem > 20 cm, którego górna krawędź jest równoległa do pobliskiego ogrodzenia kolizyjnego (maks. 10 cm w punkcie środkowym), a próbka poniżej tej krawędzi leży poza górną powierzchnią trawnika i > 3 cm ponad siatką 1 m. Dopasowanie stwierdzono na **27/27 kafli fali 16** oraz **20/27 fali 15**. To zakres regeneracji wynikający z geometrii. Obraz potwierdzono w Mońkach. [Lista 47 kafli](kafle-do-przebudowy.csv) · [Pełny audyt](audyt-kafli.csv)

## Weryfikacja

- Test nawierzchni i zjazdów 36/36. Cztery bramki GIS po przebudowie 62/62 w 86,40 s. [Log GIS](gis.log)
- Prywatny build `monki-e` w 1663,5 s, 64 chunki High i Low. Import Win64 High oraz oba rendery przeszły. Obejrzano pełne kadry i detale w obu pogodach. [Build](build-monki-e.log) · [Import i Visual QA](import-i-visual-qa.log) · [Oryginalne PNG po poprawce](po/monki-e/)
- `plot_ground` w kaflu 305 655 → 305 655 trójkątów. W kadrze estymata 359 → 359 draw calls i 897 439 → 897 437 trójkątów statycznych, przed SRP batchingiem. Raport pamięci importu High 316,1 → 316,1 MB.
- Niezależny odbiór wizualny przez lidera i sprawdzenie przejazdu w playerze pozostają otwarte. Przebudowano lokalnie wyłącznie `monki-e`. Manifest po przebudowie zachowano w dowodach. [Manifest](manifesty-po/world_manifest.json)

Lider może po integracji zmiany włączyć kafle z CSV do regeneracji High i Low i powtórzyć `route-s0146` w obu pogodach. Na S8 pozostaje zadanie dopasowania zewnętrznego obrzeża do wysokości gruntu.
