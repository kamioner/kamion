# B-247 · Droga drugiego hamowania w tym samym przejeździe

drugie-hamowanie · S (WORKING_VALUE) · Pomiar · priorytet 12/15
Źródło w docs/owner/BACKLOG-S21.md, wiersz B-247. Przed zmianą porównaj z aktualną bazą lidera.

## Zakres

docs/PHYSICS_VALIDATION.md §3 i §6. W Compute ogranicz wybór zdarzenia oraz próbek odległości i MFDD do okna obu metryk. FirstBrake jest współdzielone, więc zachowaj pozostałe wywołania. Określ zachowanie dla niepełnego zdarzenia zgodnie z konwencją runnera.

## Pliki do edycji

- `tools/physics-runner/Sim/Metrics.cs`
- `tools/physics-runner/Tests/BrakeWindowTests.cs` (nowy)

## Odbiór

Test .NET z dwoma zatrzymaniami o różnych prędkościach i drogach. Każde okno daje wynik jak osobny przejazd. Okno puste lub ucięte nie pożycza próbek. Porównaj wynik pełnego pojedynczego hamowania z bazą.

## Wykonanie

- Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i właściwe ADR. Tylko własny worktree i gałąź, bez push i merge. Po każdym kroku commit WIP oraz STATUS.md z następną komendą. Nie zmieniaj ProjectSettings, Packages ani asmdef. Zachowaj .meta.
- Pracuj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa-zadania>`. Po pracy użyj -Release z tym samym właścicielem. Jeden proces Unity na katalog. Bez zapisu do Data/raw/derived i Data/Regions/*/generated.
- Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Uruchom testy zakresu i cztery bramki przez `-m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Bez usług mapowych Google i cudzych marek. Zmiany ręczne tylko jako authored_overrides. Dla efektu w grze wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG z identycznych kamer i potwierdź w Win64. Regenerację chronionych danych przekaż liderowi.
- Złóż WYNIKI.md, logi i dowody w artifacts/<nazwa-zadania>/ oraz skopiuj do C:\Users\matma\Documents\Claude\kamion\artifacts\<nazwa-zadania>\. Podaj SHA, pliki, pomiary przed i po, braki i komendę dla lidera. Hipotezy oznacz WORKING_VALUE, niepotwierdzone wyniki UNVERIFIED.
