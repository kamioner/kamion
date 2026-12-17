# B-1804 · codex-g42-b1804-s25

Baza 36f0a0379 bez BACKLOG-S37. Zakres według karty. Wynik offline PASS.

## Próba WORKING_VALUE

Wejście w kolejności silosów (ID, gatunek, stan kg, rezerwa kg) to Z/w/70/20, A/W/90/0, B/w/5/10, a/w/80/20. Zamówiono gatunek w.

| Deklaracja | kg | Przed (CargoFit.Check) | Po (ten sam status i plan w kg) | Brak kg |
|---|---:|---|---|---:|
| null | 75 i 125 | Unknown | pusty | null |
| None | 75 i 125 | Incompatible | pusty | null |
| LooseBulk | 75 | Compatible | Z 50, a 25 | 0 |
| LooseBulk | 125 | Compatible | Z 50, a 60 | 15 |

Baza ocenia wyłącznie deklarację. Nie zwraca planu ani niedoboru. Logi przed.log i po.log. Przyjęto całe kg (long), zero jako poprawne zapotrzebowanie i null dla niewyliczonego niedoboru. Po zgodnej deklaracji błędne ID, powtórzony silos, ujemne masy lub brak listy powodują wyjątek z rodziny ArgumentException. Porównanie Ordinal. Ograniczanie pobrań pozostałym zapotrzebowaniem pozwala obsłużyć łączne zapasy większe niż long.MaxValue. Próba sprawdza też niezmienność wejścia.

## Odtworzenie z katalogu worktree

- `dotnet run --project artifacts/codex-g42-b1804-s25/proba` — PASS, SDK 10.0.404. Projekt proba/proba.csproj kopiuje rzeczywiste CargoFit.cs i BulkBinDraw.cs do obj przed kompilacją z proba/Program.cs. Bez atrap silnika i zależności Unity. Wersja bazowa próby w 03f0d4b92.
- `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g42-b1804-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — gis.log, 77 zaliczonych w 88,70 s (PYTHONDONTWRITEBYTECODE=1).

## Pliki i odbiór

W game/Assets/_Project dodano Gameplay/BulkBinDraw.cs i Tests/EditMode/B1804Tests.cs oraz oba .meta. Każdy GUID występuje raz w Assets. Pozostałe pliki to próba, logi, STATUS.md i WYNIKI.md w katalogu zadania. Bez zmian UI, stanu magazynowego i zapisu. Brak zmian wizualnych. Unity, NUnit EditMode i visual-qa UNVERIFIED zgodnie z D107. Lider uruchamia EditMode zbiorczo przy odbiorze fali.
