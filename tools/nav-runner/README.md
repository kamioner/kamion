# Raport nav-runnera

Pakiet `dotnet test tools/nav-runner/NavRunner.sln -c Release` wyłącza warstwową
kompilację JIT i współbieżny GC w hoście xUnit. Współbieżny GC może doliczyć
niewykorzystaną pamięć kontekstu alokacji do licznika bieżącego wątku.
Testy alokacji zachowują rozgrzewkę, alokację kontrolną i wymaganie 0 B.
Pomiar CLI oraz testy Recorder w Unity mają własne środowiska.
[Zgłoszenie CoreCLR](https://github.com/dotnet/runtime/issues/134724)

Z katalogu głównego repozytorium:

```powershell
dotnet run -c Release --project tools/nav-runner/Runner -- --report raport.json
```

Opcjonalny argument pozycyjny wskazuje plik wzorców tras. Domyślnie runner
używa `tools/nav-runner/Golden/golden_routes.json`. Domyślny graf regionu
`bialystok-industrial-c` pochodzi z zasobów aktualnego checkoutu. Dla
`--krtg` region wynika z nazwy `<region>_route.bytes`. Przy innej nazwie
podaj `--krtg-region <region>`. Podanie tej flagi razem z nazwą kanoniczną
wymaga zgodności obu identyfikatorów. Katalog raportu musi istnieć, a sama
nazwa pliku musi być wolna. Bez `--report` wyniki są dostępne w konsoli.

Do porównania przed i po publikacji uruchom ten sam runner na dwóch
migawkach KRTG i tej samej kopii wzorców:

```powershell
dotnet run -c Release --project tools/nav-runner/Runner -- golden.json --krtg przed.bytes --krtg-region bialystok-industrial-c --report przed.json
dotnet run -c Release --project tools/nav-runner/Runner -- golden.json --krtg po.bytes --krtg-region bialystok-industrial-c --report po.json
```

Sprawdź zgodność `golden.sha256`. Sekcja `graph` zawiera region, jego źródło
`regionSource` (`resource`, `filename` albo `argument`), ścieżkę wejścia
`input`, wersję i SHA-256 bajtów KRTG. Region jest metadaną wejścia.
KRTG nie przechowuje identyfikatora regionu w bajtach. Zestaw trasy po `id` i porównaj
`golden.mismatches`, statusy planowania, długości, koszty, manewry
i wyniki sprawdzeń. Pomiar `timing.msPerPlan` może się różnić przy dwóch
przebiegach na identycznych plikach. Dla C pomiar używa stałej pary punktów.
Dla pozostałych regionów mierzy pierwszą zaplanowaną parę ze wzorca,
która do zaliczenia próby musi być przejezdna w obie strony. Kąt i pozycja manewru są zapisywane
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

Plik wzorców musi zawierać co najmniej jedną trasę w tablicy `routes`
oraz tekstowe `region` identyczne z regionem grafu. Każda trasa musi mieć
tekstowe `id` zawierające co najmniej jeden znak inny niż biały.
Region i unikalne ID są sprawdzane przed planowaniem, z uwzględnieniem
wielkości liter. Przy błędzie runner zwraca kod 2. Raport zachowuje SHA
grafu i zapisuje `golden.region`, `golden.error`, `golden.planned: 0`
oraz `passed: false`.

Po regeneracji domyślnego grafu C odśwież wzorce na kopii roboczej. Polecenie podmienia
cały plik po poprawnym zaplanowaniu wszystkich tras. Gdy planowanie dowolnej
trasy się nie powiedzie, zwraca kod 2 i zachowuje wejściowy plik bajt w bajt.
Przed zatwierdzeniem przejrzyj różnice i uruchom porównanie na zaktualizowanej
kopii.

```powershell
Copy-Item tools/nav-runner/Golden/golden_routes.json golden.json
dotnet run -c Release --project tools/nav-runner/Runner -- --write-golden golden.json
dotnet run -c Release --project tools/nav-runner/Runner -- golden.json
```
