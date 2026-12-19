# B-6713 · Kule do regeneracji

SHA kodu 9fef6228fadfc60e7513ac67280b62ff57189d95. Przed zmianą (06b961b86f41112ee12bac9a09bed89ba794c942) brak modelu i klasy testowej, 0 przypadków B-6713. Po zmianie Game.Tests.EditMode.B6713Tests — 15/15 offline, 28 wywołań asercji po rozwinięciu parametrów (4+2+1+4+1+8+4+4). Budżety GIS 77/77 po zmianie, przed zmianą UNVERIFIED.

Pliki gry pod game/Assets/_Project — Gameplay/BowlingResurfaceLoad.cs i Tests/EditMode/B6713Tests.cs oraz oba .meta. Każdy nowy GUID znaleziony raz przez git grep w metadanych gry. Kopie modelu, CargoFit i testów w proba zgodne SHA-256 z oryginałami (Get-FileHash). Obok projektu SDK znajdują się STATUS.md, WYNIKI.md, offline.log i gis.log w katalogu zadania.

## Dane i wyniki WORKING_VALUE

Każdy wpis to zgłoszenie (ID, liczba zabiegów, minuty oczekiwania). Przed wyborem new/0/0, limit/3/100, middle/1/20, above/4/200, old/2/60. Przy limicie 3 i dwóch miejscach wynik old, middle. Wejście bez zmian, powtórzenie identyczne. Przy remisie a i Z po 5 minut jedno miejsce dostaje Z w obu kolejnościach. Zero miejsc, zerowy limit lub pusta lista dają pusty wybór. Unknown i Incompatible dają null przed walidacją. Dla Compatible błędne dane zgłaszają wyjątki argumentów. Sprawdzono też skrajne int i long.

## Odtworzenie z katalogu worktree (.NET SDK 10.0.404, lokalny cache NuGet)

```powershell
dotnet test artifacts/codex-g91-b6713-s25/proba --logger "console;verbosity=normal"
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

D107 — Unity UNVERIFIED. Lider uruchamia zbiorczy EditMode i potwierdza w XML 15 przypadków tej klasy. Bez Unity, visual-qa, build_world i integracji z grą.
