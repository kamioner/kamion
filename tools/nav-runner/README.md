# Raport nav-runnera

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

Kod wyjścia 0 oznacza zaliczone sprawdzenia. Kod 2 oznacza problem ze
wzorcami tras lub niezaliczoną próbę czasu i alokacji. W obu przypadkach
`--report` zapisuje wynik. Kod 1 oznacza błąd użycia albo odczytu grafu
lub zapisu raportu.

Plik wzorców musi zawierać co najmniej jedną trasę w tablicy `routes`
oraz tekstowe `region` identyczne z regionem grafu, z uwzględnieniem
wielkości liter. Gdy kontrakt wejścia nie jest spełniony, runner kończy
przed planowaniem z kodem 2. Raport zachowuje SHA grafu i zapisuje
`golden.region`, `golden.error` oraz `passed: false`.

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
