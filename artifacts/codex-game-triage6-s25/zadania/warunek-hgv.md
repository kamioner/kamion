# B-101 · Ostrzeżenie GPS o ograniczeniu godzinowym

warunek-hgv · M (WORKING_VALUE) · UI · priorytet 1/15
Źródło w docs/owner/BACKLOG-S21.md, wiersz B-101. Przed zmianą porównaj z aktualną bazą lidera.

## Zakres

ADR 0164 i RouteGraph.FlagHgvTimed. Graf przenosi flagę bez godzin. Na pełnej mapie pokaż „Na trasie są ograniczenia godzinowe dla ciężarówek. Sprawdź oznakowanie.” Sprawdzaj krawędzie wybranych odcinków w ich własnych grafach przy zmianie trasy. Nie orzekaj o legalności i zachowaj koszty planera.

## Pliki do edycji

- `game/Assets/_Project/UI/Navigation/NavTrip.cs`
- `game/Assets/_Project/UI/Navigation/FullMapView.cs`
- `game/Assets/_Project/UI/Navigation/NavText.cs`
- `game/Assets/_Project/Tests/PlayMode/NavTripTests.cs`

## Odbiór

PlayMode na grafie syntetycznym. Flaga na drugim odcinku daje jeden komunikat, flaga na drodze obok żadnego. Zmiana celu i anulowanie usuwają tekst. Zachowaj ostrzeżenia o twardych limitach. To częściowa obsługa B-101, bez interpretacji zegara.

## Wykonanie

- Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i właściwe ADR. Tylko własny worktree i gałąź, bez push i merge. Po każdym kroku commit WIP oraz STATUS.md z następną komendą. Nie zmieniaj ProjectSettings, Packages ani asmdef. Zachowaj .meta.
- Pracuj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa-zadania>`. Po pracy użyj -Release z tym samym właścicielem. Jeden proces Unity na katalog. Bez zapisu do Data/raw/derived i Data/Regions/*/generated.
- Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Uruchom testy zakresu i cztery bramki przez `-m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Bez usług mapowych Google i cudzych marek. Zmiany ręczne tylko jako authored_overrides. Dla efektu w grze wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG z identycznych kamer i potwierdź w Win64. Regenerację chronionych danych przekaż liderowi.
- Złóż WYNIKI.md, logi i dowody w artifacts/<nazwa-zadania>/ oraz skopiuj do C:\Users\matma\Documents\Claude\kamion\artifacts\<nazwa-zadania>\. Podaj SHA, pliki, pomiary przed i po, braki i komendę dla lidera. Hipotezy oznacz WORKING_VALUE, niepotwierdzone wyniki UNVERIFIED.
