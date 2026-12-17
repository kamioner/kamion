# B-1911 · codex-g43-b1911-s25

Odbiór offline PASS na bazie e2bbd0c2d4. Brak BACKLOG-S38.md w bazie, zakres według karty.

## Odtworzenie

`dotnet run --project artifacts/codex-g43-b1911-s25/proba`

SDK 10.0.404. proba/proba.csproj kopiuje rzeczywiste CargoFit.cs i CrateReceiptReplay.cs do obj/copied przed kompilacją. Brak atrap silnika i zależności Unity. proba/Program.cs zawiera dane, model bazowy sumujący każdy wiersz oraz asercje. Log run.log kończy się PASS.

## Dane i wyniki WORKING_VALUE

Pallets, [0,10) sekund symulacji, X po 20 gr i Y po 30 gr. Limit 100 szt., dodatkowe sprawdzenie granicy 9 i 4 szt. oraz odrzucenia limitu 3. W sekundzie 0 A/7 X1 Y2 X2, w 1 A/7 Y2 X3, w 2 B/7 X4, w 9 A/7 X4 Y1.

| Próba | Model bazowy | Replay | Konflikty |
|---|---|---|---|
| Pierwsze trzy | X10 Y4, 320 gr | X7 Y2, 200 gr | brak |
| Wszystkie | X14 Y5, 430 gr | X4, 80 gr | A/7 |

Odwrócenie kolejności zachowało wynik. null daje Unknown, None daje Incompatible, obie bez naliczeń. Pallets daje Compatible. Sprawdzono też wielkość liter, koniec okna, błędne wiersze i przepełnienia. Przyjęto grupowanie w obrębie przekazanego okna, limit łączny po wyłączeniach i wyjątki dla błędów danych. Brak księgowania i pamięci między wywołaniami.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

budget.log potwierdza 77 passed. git diff --check bez błędów.

## Pliki i odbiór

W game/Assets/_Project dodano Gameplay/CrateReceiptReplay.cs i Tests/EditMode/B1911Tests.cs wraz z oboma .meta. Pozostałe pliki to wymieniony projekt próby, logi, STATUS.md i WYNIKI.md w katalogu zadania. Bez zmian UI, scen, źródła CargoFit i zapisu. Unity i visual-qa UNVERIFIED zgodnie z D107. Lider uruchamia B1911Tests podczas zbiorczego odbioru fali.
