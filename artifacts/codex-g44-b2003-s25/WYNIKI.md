# B-2003 — odbiór kartonów

Gałąź codex-g44-b2003-s25, baza e2bbd0c2d4 bez BACKLOG-S39. Zakres według karty. Wynik offline PASS.

## Porównanie

Wszystkie numery i liczby prób to WORKING_VALUE. Plan [10,20], odbiór [15,19], [8,12], [12,14], [22,23]. Końce włącznie.

| Deklaracja | Przed, CargoFit | Po, ReceiptCartonRange |
|---|---|---|
| null | Unknown | Unknown, bez obliczeń |
| None | Incompatible, brak Pallets | Incompatible, bez obliczeń |
| Pallets | Compatible, brak informacji o numerach | Compatible, brak [20,20], poza planem [8,9] i [22,23] |

Oczekiwane wyniki potwierdzone asercjami. Baza nie wyznaczała luk, więc brak pomiaru liczby luk przed zmianą. Logi przed.log i po.log. Bazę odtwarza wersja próby z 4ff9c21de.

## Weryfikacja

`dotnet run --project artifacts/codex-g44-b2003-s25/proba` — PASS, SDK 10.0.404. Projekt kopiuje CargoFit.cs oraz ReceiptCartonRange.cs do obj i kompiluje z kontrolą przepełnień. Bez atrap silnika i bez zależności Unity. Próba obejmuje także pusty odbiór, kilka luk, niezmienność wejścia, oba brzegi planu, long.MaxValue i błędne dane.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g44-b2003-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — 77 passed in 112.71s (gis.log, PYTHONDONTWRITEBYTECODE=1).

## Pliki i ograniczenia

- game/Assets/_Project/Gameplay/ReceiptCartonRange.cs i .meta
- game/Assets/_Project/Tests/EditMode/B2003Tests.cs i .meta
- artifacts/codex-g44-b2003-s25/ zawiera STATUS.md, WYNIKI.md, przed.log, po.log, gis.log i proba/{Program.cs,proba.csproj}.

Założenie numeracji od zera do long.MaxValue. Po Compatible odwrócone lub ujemne zakresy powodują ArgumentOutOfRangeException, brak listy ArgumentNullException. Pusta lista oznacza brak całego planu. Kopia przedziałów sortowana i scalana w czasie O(n log n), pamięć O(n) względem liczby przedziałów. Wynik do odczytu dla obu skórek. Bez zmian UI, profilu, ekonomii lub źródła CargoFit.

Unity i NUnit EditMode UNVERIFIED (D107). Bez builda i visual-qa. Lider przy odbiorze fali powinien uwzględnić Game.Tests.EditMode.B2003Tests w zbiorczym przebiegu EditMode.
