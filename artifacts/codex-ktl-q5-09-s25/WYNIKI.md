# Q5-09 · uskok pod kołami · NIE ODEBRANO

Gałąź codex-ktl-q5-09-s25, kod f6c9d6ee4a. D107 offline. Zmiany w grze obejmują KtlWheelSeam.cs i testy KtlWheelSeamEditTests.cs / KtlWheelSeamPlayTests.cs z metadanymi. Fabryki brakuje w bazie. Łatka tylko na kopii. Bez Unity, build_world, zmian scen, archiwum i danych wspólnych.

## Pomiary

Przed i po użyto jednakowych candidate Q5-07, generator cb766fa0ad, oraz ośmiu chunków low GLB na styk, z których RegionImporter buduje col_terrain (terrain_lod2) i road_collision także dla High. Przed oznacza GRF1 z fabryki, po oznacza próbę SceneContact. EPSG:2180, ±0,05 m w poprzek granicy, od 1 do 2047 m co 2 m. Zmierzono osobno teren i najwyższą powierzchnię pod kołem. Pary bez chybień.

| Styk | Pary przed → po | Max teren cm | Max kontakt cm przed → po | Ponad 2 cm |
|---|---:|---:|---:|---:|
| dw678-11 / 092-092 | 1024 → 1024 | 1,288 | 1,288 → 1,288 | 0 → 0 |
| knyszyn-w / 090-108 | 1024 → 1024 | 1,362 | 39,431 → 1,362 | 7 → 0 |
| Knyszyn osie i krawędzie | 14 → 20 | ≤0,512 | 39,829 → 0,754 | 12 → 0 |

Po zachowano poprzednie punkty i dodano sześć cięć dopasowanej jezdni. W DW678 (760888,580863) scena 116,086247 m, KTL 116,074750 m, różnica 1,150 cm. Brak przecięcia jezdni w GRF1 i asfalcie sceny na tym brzegu. Na Knyszynie dwa przecięcia, osie GRF1 98072355 i 98072121. Współrzędna along w CSV rośnie od zachodu na DW678 i od północy w Knyszynie.

## Kontakt dynamiczny

Drive.cs używa VehicleModel.Step, WheelGroup i RigidBody6Dof z repo na dwustronnych trójkątach, bez PhysX. WORKING_VALUE solo tractor_4x2_generic, 4 m/s, krok 5 ms, start tylnej osi 5,5 m przed granicą, koniec 1,5 m za nią w rzucie na normalną, limit 1000 kroków. Współczynniki tarcia i oporów 1 WORKING_VALUE. Liczby lost oznaczają sumę próbek koło × krok bez Contact, nie liczbę zdarzeń. Kierunki kolejno KTL → scena i scena → KTL.

- Knyszyn 49,44 m miał 372/289 strat, po 0/0. Pierwszy przejazd przed zatrzymał się przed szwem. Przy 1624,48 m było 126/121, po 0/0. Po wszystkie cztery przejazdy ukończone z dodatnim Fz.
- DW678 przy 301 m pozostaje 378/274 strat i 505/423 próbek bez dodatniego Fz, przed i po. Przejazd prostopadle przez teren, poza jezdnią. W odległości 6 m w głąb KTL wysokości dla along 300 i 302 m wynoszą 115,59 i 116,34 m. To ryzyko w całym odcinku próby, bez przypisania wszystkich strat samej granicy. Eksperymentalne wygaszenie nierówności KTL przez 16 m nadal dawało 58/40 strat, więc nie włączono go do łatki. Test pozostaje czerwony.

## Odtworzenie i integracja

Z katalogu worktree uruchomić poniższą komendę. Wynik drive after exit 1 potwierdzony na świeżej kopii. Przed i po, logi, CSV i źródła są obok raportu.

    pwsh -File artifacts/codex-ktl-q5-09-s25/offline.ps1

KtlReader .NET sprawdził oba KTL i odrzucił oba ucięte pliki. Sekcje 1 i 4 zgodne bajtowo z dekoderem Python. probe.py odwzorowuje TerrainJobs i ContactStrip w NumPy, Replay.cs wykonuje rzeczywistą funkcję Fit na próbkach zaokrąglonych do cm. Różnice względem float Unity, gotowania PhysX, materiałów i całego KtlRoot w playerze UNVERIFIED. Roslyn na kopii 6f987661d5 z pasami NMT, poprawkami i testami, z UNITY_EDITOR oraz bez symbolu, exit 0. Dwa CS0649 w WorldAtmosphere. Budżety 77 PASS.

Q5-04 i Q5-05 dotyczą grafiki. Q5-06 profiles.patch zmienia te same przekroje, jego próbki obejmują 092-092, brak 090-108. Nie nakładać automatycznie obu algorytmów. Q5-07 dostarcza tylko podmianę sekcji 4. Po włączeniu fabryki i KtlReview lider sprawdza na osobnej kopii poniższe polecenia. Obie łatki sprawdzone razem na 6f987661d5, KtlSurfaces zgodny z 36d11241af.

    $a='artifacts/codex-ktl-q5-09-s25'
    git apply --ignore-space-change --check "$a/contact.patch" "$a/review.patch"
    Copy-Item "$a/SceneContact.cs","$a/SceneContact.cs.meta" game/Assets/_Project/World/Runtime/Procedural
    git apply --ignore-space-change "$a/contact.patch" "$a/review.patch"

SceneContact zawiera jawne authored_overrides z wierzchołków sceny. WORKING_VALUE przejście 16 m i ok. 15 cm pobocza. Cztery kliny dochodzą do pierwszego wierzchołka w scenie, maks. 4,695 m za granicą. Sprawdzić własność przy unload, nakładanie i wygląd. Przed eksportem seryjnym przenieść przekroje do generatora Q5-06/07. Lider powinien rozstrzygnąć profil terenu DW678 na podstawie źródeł i zweryfikować ponownie przejazd.

Q5-19 ustawia KTL_Q509_DIR na katalog candidate Q5-07, zapewnia obie sceny High_Tile, fabrykę i VehicleData_Tractor4x2. Uruchamia EditMode i PlayMode, następnie KtlReview w trybie zdjęć z oboma kaflami i zgodnym manifestem, zbiera *-wheel.csv oraz log przejazdów. Bez zmiennej PlayMode zgłasza Inconclusive. Visual QA przed i po w Win64 D3D11 High 1280×720 clear i overcast na niezmienionych photos/cameras.txt i seams z codex-ktl-odbior-unity-s25/retest/final. Player, PNG, testy Unity i odbiór pozostają UNVERIFIED.
