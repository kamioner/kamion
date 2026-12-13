# B-106 · Płynna zmiana kamery przy pracującym silniku

plynnosc-kabiny · M (WORKING_VALUE) · Warunkowe · priorytet 11/15
Źródło w docs/owner/BACKLOG-S21.md, wiersz B-106. Przed zmianą porównaj z aktualną bazą lidera.

## Zakres

ADR 0157. Wykorzystaj GcAllocCounter i wzorzec z VehicleLabTests.FixedStep_ZeroGcAllocation. Zmierz osobno fizykę, aktualizację audio oraz kamerę po rozgrzewce, także po powrocie do kabiny. Usuń potwierdzone alokacje w stałej pętli audio lub kamery.

## Pliki do edycji

- `game/Assets/_Project/Gameplay/TruckAudioController.cs`
- `game/Assets/_Project/Camera/CameraRig.cs`
- `game/Assets/_Project/Tests/PlayMode/DriveHotPathGcTests.cs`

## Odbiór

PlayMode z aktywnym zestawem. Kontrola dodatnia potwierdza działanie licznika. Podaj GC.Alloc dla każdej fazy przed i po, oddziel samo przełączenie od stałej jazdy. Cel w pętli to zero alokacji. Sprawdź ciągłość dźwięku i pozy kamery w Win64.

Najpierw odtwórz problem. Jeśli nie występuje, dostarcz test regresji i dowód bez zmiany zachowania gry.

## Wykonanie

- Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i właściwe ADR. Tylko własny worktree i gałąź, bez push i merge. Po każdym kroku commit WIP oraz STATUS.md z następną komendą. Nie zmieniaj ProjectSettings, Packages ani asmdef. Zachowaj .meta.
- Pracuj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa-zadania>`. Po pracy użyj -Release z tym samym właścicielem. Jeden proces Unity na katalog. Bez zapisu do Data/raw/derived i Data/Regions/*/generated.
- Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Uruchom testy zakresu i cztery bramki przez `-m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Bez usług mapowych Google i cudzych marek. Zmiany ręczne tylko jako authored_overrides. Dla efektu w grze wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG z identycznych kamer i potwierdź w Win64. Regenerację chronionych danych przekaż liderowi.
- Złóż WYNIKI.md, logi i dowody w artifacts/<nazwa-zadania>/ oraz skopiuj do C:\Users\matma\Documents\Claude\kamion\artifacts\<nazwa-zadania>\. Podaj SHA, pliki, pomiary przed i po, braki i komendę dla lidera. Hipotezy oznacz WORKING_VALUE, niepotwierdzone wyniki UNVERIFIED.
