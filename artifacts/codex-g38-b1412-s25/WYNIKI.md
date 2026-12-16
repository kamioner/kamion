# B-1412 · odbiór offline

Gałąź codex-g38-b1412-s25 startowała z febbc8e81, potomka a2b6e13f4. BackhaulIndex.cs identyczny w obu rewizjach.

## Próba

`dotnet run --project artifacts/codex-g38-b1412-s25/proba`

SDK 10.0.404, C# 9. Projekt kopiuje rzeczywiste pliki BackhaulIndex.cs i BackhaulPickupRadius.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Dane próbne WORKING_VALUE.

Przed ([log](przed.log), commit af4e62445) dla bazy B i limitu 8 km sam Find zwracał osobne listy. P3 (3 km) miał 0 ofert do B, bo jedna była zablokowana, a druga prowadziła do b. P9 (9 km) miał [far], P8 (8 km) miał [z,Z]. Indeks nie wybierał punktu.

Po ([log](po.log)) na tych samych wejściach wygrywa P8, 8 km, obie oferty [z,Z]. 10/10 sprawdzeń PASS. Brak dopasowania daje null. Przy remisie zostaje pierwszy punkt. Ujemne i nieliczbowe odległości są pomijane. Indeks zapewnia porównanie ordinal i listę tylko do odczytu. Wywołujący dostarcza aktualną migawkę. W próbie zmiana dostępności między 86399 a 86401 s pochodzi z danych testu. Selektor nie oblicza czasu ani odblokowań.

## Pliki i weryfikacja

- game/Assets/_Project/Gameplay/BackhaulPickupRadius.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1412Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.log, po.log i budzety.log.

[Budżety](budzety.log) 77 passed in 162.98s. Polecenie z katalogu worktree przy PYTHONDONTWRITEBYTECODE=1

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g38-b1412-s25/pytest-b1412 tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Unity UNVERIFIED zgodnie z D107. Bez visual-qa, budowy świata i zmian widoków, profilu lub ekonomii. Wspólny wynik dla obu skórek bez podłączania UI. Lider uruchamia sześć przypadków B1412Tests podczas zbiorczego odbioru EditMode.
