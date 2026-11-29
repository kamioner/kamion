# Audyt pętli jazdy PC #11

Baza kodu `bb9ac9469`. Przegląd obejmuje `Update`, `LateUpdate`, `FixedUpdate` oraz wywołania z tych metod, w tym harmonogram lusterek, callbacki URP i odświeżanie HUD. Lokalizacje poniżej odnoszą się do bazy. Koszt CPU przypisany pojedynczym metodom pozostaje `UNVERIFIED`.

| Lokalizacja w `game/Assets/_Project/` | Znalezisko i szacowany wpływ | Decyzja |
| --- | --- | --- |
| `Vehicle/Runtime/RenderTextureMirror.cs:415,437,472` | Każda lustrzana kamera zakwalifikowana w tej klatce wyszukuje dane kamery URP, także podczas aktualizacji przed wyborem kamer do renderowania. Nieudane `GetComponent` może alokować w edytorze. Niski koszt pojedynczego wyszukania, powtarzany dla każdej kamery. | Zachowaj znaleziony komponent, przy braku użyj `TryGetComponent`. Zapisuj `renderShadows` po zmianie wartości. |
| `Vehicle/Runtime/RenderTextureMirror.cs:353,381,504` | Callback renderowania sprawdza typ kamery i przełącza `forceRenderingOff` na rendererach wnętrza. Tablice alokowane przy pierwszym renderze lustra. Czas rośnie z liczbą renderowanych luster i rendererów wnętrza. | Zachowaj ukrywanie wnętrza i harmonogram. |
| `Rendering/Runtime/Truck/ContactShadowCaster.cs:114,166,199,309,327` | Co klatkę kasowanie siatki i wysłanie indeksów mimo stałej topologii. Koszt natywny na aktywny caster. Do tego promienie do gruntu, aktualizacja pozycji/UV i cztery globalne tablice shaderów na caster. | Zachowaj indeksy między klatkami. Raycasty i aktualizacje buforów zależnych od pozy pozostają częścią obliczenia cienia. |
| `Rendering/Runtime/Truck/VehicleReflectionCapture.cs:192,224,248` i `CabInteriorLighting.cs:225,257,348` | Render dodatkowej powierzchni odbicia w zaplanowanych klatkach, publikacja parametrów światła kabiny i awaryjne wyszukiwanie środowiska ograniczone przez ADR 0244. Potencjalnie wysoki koszt klatki z renderem, zależny od sceny. | Bez zmian. |
| `Gameplay/DrivingLabBootstrap.cs:763,795,891` i `Vehicle/Runtime/VehicleBody.cs:185` | Próbkowanie wejścia, kroki modelu, wheel probes i siły. Pętla nie tworzy tablic kolizji potrzebnych przy sprzęganiu. Brak światła w grayboksie obsługuje już `TryGetComponent`. Fizyka jest stałym kosztem kroku, zależnym od liczby kół i substepów. | Bez zmian. |
| `Gameplay/DrivingLabBootstrap.cs:824,826` i `Input/ControlInputLogger.cs:113,122` | Zwykłe wejście kierowcy trafia do pierścienia. Zapis paczki przy bezczynności lub niemal pełnym buforze formatuje i zapisuje log. Może dać pojedynczy skok w ruchu, gdy bufor wymusza flush. Profil autopilota nie ćwiczy ręcznego wejścia. | Zachowaj moment zapisu i format danych. |
| `UI/Driving/DrivingHud.cs:976,1028,1042,1088,1147` i `Gameplay/DrivingLabBootstrap.cs:964` | Zwykły HUD stosuje gotowe stringi i delegaty utworzone przy konfiguracji. Telemetria developerska formatuje liczby, boksuje stan skrzyni przez `StringBuilder.Append(object)` i tworzy string dla tekstu przy odświeżeniu do 5 Hz. Tekst sprzęgu powstaje pod osobną bramką. Niski wpływ na domyślną jazdę, regularne alokacje z panelem diagnostycznym. | Zachowaj format diagnostyki. |
| `UI/CabDisplays/CabScreens.cs:198` i `UI/Navigation/MiniMapView.cs:114` | Aktualizacja wyświetlaczy w zadanym rytmie, inicjalizacja siatki i atlasu przy zmianie rozmiaru/zasobów. `GetComponentsInChildren` przy powiązaniu renderera. Koszt zależy od liczby odświeżonych ekranów. | Bez zmian. |
| `Gameplay/TruckAudioController.cs:339,364` i `Audio/PcAudioRuntime.cs:159,186` | Miks ustawia źródła co klatkę. Wyszukiwanie `AudioListener` po utracie referencji do busa co najwyżej 2 Hz. Narzędzie rejestracji PC ma osobny polling 2 Hz. Niski w ustalonym miksie, koszt dodatkowy przy starcie lub zmianie słuchacza. | Zachowaj ponowne wiązanie. |
| `World/Runtime/Streaming/WorldStreamer.cs:439,455,491,716,772,828,906` | W typowej klatce trzy przebiegi po tablicy kafli oraz trzy odczyty liczników GC do logu przerw między aktualizacjami. Decyzje kafli są okresowe. Ładowanie, aktywacja, logi z boxingiem i rebase mogą skokowo podbić czas klatki. | Pomiar skoków dostępny na przejeździe z aktywnym streamingiem. |
| `Camera/CameraRig.cs:126,143,170,188` | Główna kamera liczy pozę na strukturach. Z opcjonalnym `camlog=1` co 200 próbek powstają stringi i synchroniczny zapis CSV, potencjalny skok. | Zachowaj format i zachowanie trybu diagnostycznego. |
| `Telemetry/DiagnosticsSampler.cs:259,265,286,296` | Buforowany zapis klatek oraz okresowe podsumowanie z pobraniem tablicy nazw tierów, serializacją i zapisem. Koszt skupiony w klatce raportowania. | Zachowaj kontrakt plików diagnostycznych. |

W przejrzanych ustalonych ścieżkach jazdy nie znaleziono LINQ ani nowych domknięć tworzonych co klatkę. Wywołania `FindAnyObjectByType` w konfiguracji, rejestracji i awaryjnym ponownym wiązaniu zachowują istniejące bramki.

## Wprowadzone zmiany i regresje

- `Vehicle/Runtime/RenderTextureMirror.cs:302,439` przechowuje powiązane dane URP i ponawia bezalokacyjne wyszukanie, gdy komponentu brakuje. Ustawienia cieni i postprocessingu działają także po dołączeniu komponentu w trakcie pracy.
- `Rendering/Runtime/Truck/ContactShadowCaster.cs:192,310` utrzymuje bufor indeksów. Dwa wywołania `Mesh.Clear` i `Mesh.SetTriangles` na odświeżenie spadają do zera przy stałej liczbie wierzchołków. Odtworzenie siatki lub zmiana rozmiaru odświeża indeksy. Wierzchołki, UV i bounds są aktualizowane dla bieżącej pozy.
- `Tests/PlayMode/DriveHotPathGcTests.cs` i `.meta` dodają regresje wzorowane na `PcHudGc0244Tests`. `GcAllocCounter` mierzy synchronicznie rzeczywiste wywołania po rozgrzewce w PlayMode, z dodatnią próbą kontrolną 64 B. Izolacja pomiaru wyklucza alokacje samego runnera i pozostałych systemów Unity.

| Próba | Przed | Po |
| --- | ---: | ---: |
| 500 aktualizacji lustra bez danych URP | 500 `GC.Alloc` | 0 `GC.Alloc` |
| 500 aktualizacji lustra po dołączeniu danych URP | asercja bazowa zatrzymała test na pierwszej próbie | 0 `GC.Alloc` |
| 500 aktualizacji cienia przy stałej topologii | 0 `GC.Alloc` | 0 `GC.Alloc` |

Win64 EditMode **78 PASS, 3 pominięte, 0 niepowodzeń**. Pominęły się trzy testy `VehicleContactImportTests`, które wymagają zaimportowanego `Instances.asset` regionu `bialystok-industrial-c`.
Win64 PlayMode **21 PASS w dwóch przebiegach, 0 niepowodzeń**. Test łączony dał 19 PASS, w tym obie nowe regresje, HUD PC, audio, fizykę i test instancji świata. Dwie próby `CabEnvironmentThrottleTests` zostały w nim pominięte przy aktywnym `EnvironmentLighting`, a w osobnym przebiegu obie przeszły. Otwartą próbą PlayMode jest przejazd DK65, który wymaga zaimportowanych kafli `dk65-03` i `dk65-04`.

## Profil playera Windows x64

DrivingLab, High, 1920×1080 borderless, limit 60 FPS, VSync 0, D3D11. Kabina, `circle50`, 40 km/h, zestaw 40 t. Każdy przebieg trwał 25 s, z rozgrzewką 8 s. Maszyna pomiarowa to i5-10400F i GTX 1070. Buildy release oznaczono `4ef89714b1` i `6a791f6426`.

| Metryka | Przed | Po |
| --- | ---: | ---: |
| Klatki po rozgrzewce | 1020 | 1021 |
| CPU main thread p50 / p95 / p99, ms | 3,20 / 4,37 / 6,24 | 2,93 / 3,47 / 3,84 |
| Frame time p50 / p95 / p99, ms | 16,67 / 16,67 / 16,96 | 16,67 / 16,67 / 16,69 |
| Średni FPS | 60,0 | 60,0 |
| Klatki > 33,3 ms | 0 | 0 |
| Kolekcje GC w oknie | 0 | 0 |

Obie próby ukończyły zapis bez utraty fokusu i przepełnienia bufora. Parser oznaczył pomiar jako `NO_BUDGET` i `informational`. Wszystkie próbki obciążenia systemu oznaczono jako współdzielone (24/24 s i 28/28 s). Różnica czasu CPU jest obserwacją z pojedynczej pary, a udział samych zmian i wynik wydajności pełnego buildu #11 pozostają `UNVERIFIED`. Liczba kolekcji GC w playerze i próbki `GC.Alloc` z testu mierzą różne zjawiska. Dane wejściowe i raporty są w `before/metrics/` i `after/metrics/`.

## Visual QA

**PASS** w czterech parach z DrivingLab High PC, 960×540. Kabina z HUD i chase w clear i overcast. Obejrzano osiem PNG oraz cztery plansze przed/po. Niezależny `visual-critic` potwierdził ten sam kadr i ekspozycję odbicia, porównywalny obrys i gęstość cienia pod podwoziem i kołami oraz pozycję i czytelność HUD.

Średni bezwzględny błąd kanału RGB wyniósł 0,0018–0,0049/255, a różnica większa niż 5/255 w co najmniej jednym kanale objęła 28–55 z 518 400 pikseli na parę. Każdy kadr miał 2 rendery, 2 kamery i 2 tekstury klasy IV. Log cienia ciągnika podaje 37 wierzchołków i 25 trafień przed i po. Statystyki trójkątów z Visual QA, przed batchingiem, to 175 359 w kabinie i 147 153 w chase w każdej fazie.

Dowody są w `before/{clear,overcast}/`, `after/{clear,overcast}/`, `visual-pairs/`, `visual-diff.txt`, `tests/`, `before/tests/` i `logs/`. Bazowy player oraz player po zmianie zostały zbudowane w worktree. Raporty, surowe CSV i zrzuty są w podkatalogach `metrics/`.

## Bramki i przekazanie

Cztery bramki GIS (`test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`) przeszły **62/62 w 67,71 s** przez `wgpy.cmd`. Dowód w `pytest-budgets.log`.

Gałąź `codex-gc-hotpath-s25`. Zmiana runtime i regresje odpowiadają rewizji `6a791f642`. Dowody są również w `C:/Users/matma/Documents/Claude/kamion/artifacts/codex-gc-hotpath-s25/`.

Do odbioru na zintegrowanym #11 pozostają cztery próby wymagające importu regionów, pomiar skoków streamingu i potwierdzenie stabilności FPS na trasach regionalnych. Zmiany w diagnostycznym HUD, zapisie wejścia, audio i polityce streamingu pozostają poza zakresem tego patcha. Następny krok lidera to `pwsh artifacts/build11-s25/measure.ps1 -WhatIf`, a po integracji i imporcie przejazdy z `-Steps Measure,Summary -Exe <ścieżka-do-playera-#11>`.
