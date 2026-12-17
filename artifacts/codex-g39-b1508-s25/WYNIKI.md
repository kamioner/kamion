# B-1508 — wspólny postój

Baza febbc8e81 nie zawiera BACKLOG-S34.md. Zakres według karty w zleceniu.

## Wynik

Dane prób WORKING_VALUE w metrach. Wolne zatoki L (17 × 3), S (13 × 3), zestawy (12 × 2), (16 × 2), łączny zapas 1 na każdej osi. Model porównawczy zachłannie wywołuje Fits i przydziela 1/2 miejsc (0, -1). BaySharedStop.Find przydziela 2/2 (1, 0), czyli S i L dokładnie na granicy. Przy zapasie 1,01 wynik NoFit.

Wynik dla obu widoków zawiera status i indeksy od zera. Błąd daje (-1, -1). Konflikt oznacza jedno wspólne miejsce przy braku innej możliwości. NoFit oznacza brak miejsca dla co najmniej jednego zestawu. Pusta lista daje NoFit. Null, pusty lub biały ID, wadliwe wymiary lub zapas dają InvalidInput. Przyjęto porównanie ID Ordinal i wykluczenie wszystkich kopii, także przy zajętym duplikacie. Wystarczą dwa najwcześniejsze dopasowania na zestaw, bo drugi zestaw blokuje najwyżej jeden indeks.

## Pliki i odtworzenie

- game/Assets/_Project/Gameplay/BaySharedStop.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1508Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.log, po.log, gis.log.

`dotnet run --project artifacts/codex-g39-b1508-s25/proba`

SDK 10.0.404 kopiuje TruckBayFit.cs i BaySharedStop.cs do obj przed kompilacją. Brak atrap i zależności silnika. Log bazowy w przed.log, pełny w po.log. Przeszło 625/625 układów czterech zatok względem przeglądu wszystkich par wraz z kontrolą niezmienności wejścia oraz osobne asercje błędów, konfliktu i duplikatów.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

gis.log potwierdza 77 zaliczonych w 133,83 s. git diff --check bez uwag.

## Odbiór

Unity UNVERIFIED (D107). Lider uruchamia B1508Tests w zbiorczym EditMode. Bez zmian UI, scen, danych i zapisu. Bez renderów i build_world.
