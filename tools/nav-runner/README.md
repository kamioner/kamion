# Raport nav-runnera

Z katalogu głównego repozytorium:

```powershell
dotnet run -c Release --project tools/nav-runner/Runner -- --report raport.json
```

Opcjonalny argument pozycyjny wskazuje plik wzorców tras. Domyślnie runner
używa `tools/nav-runner/Golden/golden_routes.json`. Opcja `--krtg` wskazuje
migawkę grafu regionu `bialystok-industrial-c`. Domyślnie graf pochodzi
z zasobów aktualnego checkoutu. Katalog raportu musi istnieć, a sama nazwa
pliku musi być wolna. Bez `--report` wyniki są dostępne w konsoli.

Do porównania przed i po publikacji uruchom ten sam runner na dwóch
migawkach KRTG i tej samej kopii wzorców:

```powershell
dotnet run -c Release --project tools/nav-runner/Runner -- golden.json --krtg przed.bytes --report przed.json
dotnet run -c Release --project tools/nav-runner/Runner -- golden.json --krtg po.bytes --report po.json
```

Sprawdź zgodność `golden.sha256`. Sekcja `graph` zawiera wersję i skrót
SHA-256 bajtów odczytanych z KRTG. Zestaw trasy po `id` i porównaj
`golden.mismatches`, statusy planowania, długości, koszty, manewry
i wyniki sprawdzeń. Pomiar `timing.msPerPlan` może się różnić przy dwóch
przebiegach na identycznych plikach. Kąt i pozycja manewru są zapisywane
do porównania. Runner sprawdza tolerancję długości oraz liczbę, typ,
numer zjazdu, ulicę i kąt manewrów. Runner i xUnit używają tej samej
reguły `abs(actual - expected) <= turnTolDeg`. Raport trasy zawiera
`turnToleranceDeg` oraz `turnMismatchIndices`, czyli indeksy manewrów
liczone od zera, których kąt przekroczył tolerancję.

Runner i xUnit sprawdzają też koszt planera. Wzorzec `costS` jest
wymaganą, skończoną i nieujemną liczbą sekund. Porównanie korzysta
z niezaokrąglonego kosztu planera i przechodzi przy różnicy bezwzględnej
do 1,1 s włącznie (`WORKING_VALUE`). To najmniejsza wielokrotność 0,1 s
(rozdzielczość zapisu wzorca), która obejmuje zastany dryf wszystkich
36 tras na KRTG v2 o SHA-256
`00234fd8bb08de2c63585e744809c3fd5b5fd08016ad989b4cc617a6019a6c0e`.
Różnica wyniosła 0,46703 s na G01 i maksymalnie 1,06705 s na G22.
Raport podaje `costSeconds`, `expectedCostSeconds`, `costToleranceSeconds`
i `costMatches`. Odchylenie ponad próg powoduje `COST-MISMATCH`, zalicza
trasę do rozbieżności i daje kod 2. Brak lub nieprawidłowa wartość
`costS` daje `golden.error` z ID trasy i kod 2.

`maneuvers[].atM` to odległość wzdłuż wyznaczonej trasy od jej początku
do punktu manewru. `--write-golden` zapisuje ją z dokładnością do 0,01 m.
Runner i xUnit zaliczają pozycję, gdy `abs(actual - expected) <= maneuverPositionTolM`.
Domyślna tolerancja wynosi 2,0 m (`WORKING_VALUE`, przyjęta na wzór
istniejącej tolerancji długości trasy). Raport podaje
`maneuverPositionToleranceM` oraz `positionMismatchIndices` z indeksami
od zera. Konsola przy rozbieżności podaje ID trasy, indeks, obie
odległości i tolerancję.

Starsze wzorce bez `maneuverPositionTolM` i bez `atM` przechodzą
dotychczasowe kontrole. Konsola informuje o pominięciu kontroli pozycji,
a raport podaje `maneuverPositionToleranceM: null`. Wzorzec z tolerancją
musi mieć `atM` przy każdym manewrze. Tolerancja i pozycje muszą być
skończonymi, nieujemnymi liczbami w metrach. `--write-golden` uzupełnia
starszy wzorzec domyślną tolerancją i pozycjami.

Kod wyjścia 0 oznacza zaliczone sprawdzenia. Kod 2 oznacza problem ze
wzorcami tras lub niezaliczoną próbę czasu i alokacji. W obu przypadkach
`--report` zapisuje wynik. Kod 1 oznacza błąd użycia albo odczytu grafu
lub zapisu raportu.

Plik wzorców musi zawierać co najmniej jedną trasę w tablicy `routes`.
Każda trasa musi mieć tekstowe `id` zawierające co najmniej jeden znak
inny niż biały. Identyfikatory porównujemy dokładnie, z uwzględnieniem
wielkości liter. Runner sprawdza całą listę przed planowaniem. Przy
błędzie tablicy lub ID zwraca kod 2 i zapisuje `golden.error`,
`golden.planned: 0` oraz `passed: false` w raporcie JSON.

Po regeneracji grafu odśwież wzorce na kopii roboczej. Polecenie podmienia
cały plik po poprawnym zaplanowaniu wszystkich tras. Gdy planowanie dowolnej
trasy się nie powiedzie, zwraca kod 2 i zachowuje wejściowy plik bajt w bajt.
Przed zatwierdzeniem przejrzyj różnice i uruchom porównanie na zaktualizowanej
kopii.

```powershell
Copy-Item tools/nav-runner/Golden/golden_routes.json golden.json
dotnet run -c Release --project tools/nav-runner/Runner -- --write-golden golden.json
dotnet run -c Release --project tools/nav-runner/Runner -- golden.json
```
