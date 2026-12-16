# codex-game-backlog28-s25 • raport dla lidera

Na gałęzi `codex-game-backlog28-s25` względem `e6bb7997a` przybyły wyłącznie dokumenty. Zmienione pliki to `docs/owner/BACKLOG-S28.md`, `STATUS.md`, ten raport i 15 kart w `artifacts/codex-game-backlog28-s25/zadania/*.md`.

| Zakres S28 | Przed | Po |
|---|---:|---:|
| Unikalne zadania | 0 | 42 |
| Bez nowej decyzji | 0 | 36 |
| Z pytaniem do właściciela | 0 | 6 |
| Karty fali 18 | 0 | 15 |

B-901–942 obejmują 5 S, 29 M i 8 L (szacunki WORKING_VALUE). Decyzji wymagają B-917–920, B-924 i B-935. Research Moniek i wsi służy do budowy fikcyjnych scenariuszy. Właściciel nie zatwierdził w tym zadaniu nowych zabudów, usług ani przewijania czasu.

## Dowody

- Kontrola PowerShell po kolumnach Markdown dała 42 unikalne ID, 68 istniejących ścieżek C# i 15 różnych ID kart ze zgodnym kryterium oraz polem decyzji „Nie”. Karty odpowiadają B-901, B-902 i B-904–916.
- Zestawienie warunków odbioru z S21 (253 ID), S22 (45), późniejszymi S23–27 i zakresem UI-01–18 opisuje tabela „Kontrola powtórzeń” w backlogu. Nie znaleziono identycznego zadania. Ocena podobieństwa zakresu jest redakcyjna. Przed implementacją trzeba sprawdzić również testy dodane po dacie migawki.
- Testy na pierwszym planie przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` zakończyły się kodem 0. Wynik `77 passed in 113.27s`. Bez pomiaru bazowego wydajności gry.
- Bez zmian kodu, importu, Unity i visual-qa. Nie powstały PNG. Czasy Maczki pochodzą z wcześniejszego raportu P1. Przejezdność rzeczywistej pętli w #12/#13 jest UNVERIFIED.

## Następny krok

Lider może wyświetlić paczkę poleceniem `Get-ChildItem artifacts/codex-game-backlog28-s25/zadania/*.md`. Najpierw potwierdzić dostępność kontraktu B-801 dla maczka.md i gps.md. Po zakup.md uruchomić kwit.md. Na końcu petla.md porównuje kurs ciągły i wznowiony po przerwanym zakupie. Odbiór w playerze pozostaje oddzielny.
