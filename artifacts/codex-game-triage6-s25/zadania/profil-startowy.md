# B-214 · Właściwe ustawienia po zmianie paczki gry

profil-startowy · S (WORKING_VALUE) · Warunkowe · priorytet 4/15
Źródło w docs/owner/BACKLOG-S21.md, wiersz B-214. Przed zmianą porównaj z aktualną bazą lidera.

## Zakres

Według docs/owner/ODBIOR-12-PROFILE.md odtwórz trzy starty na izolowanych profilach testowych. Dodaj regresję odczytu menu po ponownym otwarciu. Jeśli menu pokazuje nieaktualny tier, limit FPS lub pogodę, popraw odczyt zgodnie z kolejnością źródeł z arkusza. Bez resetowania profilu użytkownika.

## Pliki do edycji

- `game/Assets/_Project/UI/StartMenuOptions.cs`
- `game/Assets/_Project/Tests/PlayMode/StartMenuFlowTests.cs`

## Odbiór

Czysty profil, profil po #11 i ten sam profil z flagami. Dla każdego porównaj menu, log i kolejny start bez flag w Win64 #12. Test przywraca wartości początkowe nawet po błędzie. Nie zapisuj opcji przez samo otwarcie menu.

Najpierw odtwórz problem. Jeśli nie występuje, dostarcz test regresji i dowód bez zmiany zachowania gry.

## Wykonanie

- Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i właściwe ADR. Tylko własny worktree i gałąź, bez push i merge. Po każdym kroku commit WIP oraz STATUS.md z następną komendą. Nie zmieniaj ProjectSettings, Packages ani asmdef. Zachowaj .meta.
- Pracuj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner <nazwa-zadania>`. Po pracy użyj -Release z tym samym właścicielem. Jeden proces Unity na katalog. Bez zapisu do Data/raw/derived i Data/Regions/*/generated.
- Generator i pytest wyłącznie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Uruchom testy zakresu i cztery bramki przez `-m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`.
- Bez usług mapowych Google i cudzych marek. Zmiany ręczne tylko jako authored_overrides. Dla efektu w grze wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG z identycznych kamer i potwierdź w Win64. Regenerację chronionych danych przekaż liderowi.
- Złóż WYNIKI.md, logi i dowody w artifacts/<nazwa-zadania>/ oraz skopiuj do C:\Users\matma\Documents\Claude\kamion\artifacts\<nazwa-zadania>\. Podaj SHA, pliki, pomiary przed i po, braki i komendę dla lidera. Hipotezy oznacz WORKING_VALUE, niepotwierdzone wyniki UNVERIFIED.
