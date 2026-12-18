# B-6314 · Zaległe skrzynki u odbiorcy

SHA kodu i testów 57f2ce5a15012f48094c5c203293283b4e61c718. Próba 88364374a2.
Przed zmianą na e578c46ac8799e7242e428e2ec0acaf1656a4dfd brak modelu i przypadków B6314, bez wyniku do porównania.
Po zmianie Game.Gameplay.FoldCrateAging.At zwraca grupy otwartych wypożyczeń. Jedno wydanie identyfikuje para ID skrzynki i minuta wydania. Termin oraz ewentualny zwrot muszą być późniejsze od wydania. Błędne dane zgłaszają ArgumentException lub wyjątek pochodny. CargoFit ma pierwszeństwo, Unknown i Incompatible zwracają null zamiast grup.

## Próba WORKING_VALUE

Dane w proba/Program.cs. W minucie 10 klient Z ma 3 otwarte, 2 przeterminowane, maksymalnie 6 minut, klient a ma 1 otwarte, 0 przeterminowanych i 0 minut. Powtórzenie i odwrócenie kolejności dały ten sam wynik.
W osobnej próbie X otrzymał A w minucie 2 z terminem 7. W minucie 7 zaległość wynosi 0, w 8 wynosi 1 minutę. W 9 zwrot i wydanie Y zostawiają tylko Y bez zaległości. W 11 brak grup.

## Weryfikacja z katalogu worktree

~~~powershell
dotnet run --project artifacts/codex-g87-b6314-s25/proba -c Release
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

SDK 10.0.404, niezależny program na kopiach modelu i CargoFit, 79/79 asercji ([log](offline.log)). Cztery zestawy GIS 77/77 w 128,75 s ([log](budget.log)). Oba GUID występują po jednym razie w śledzonych game/**/*.meta.

Zmiany gry obejmują Gameplay/FoldCrateAging.cs oraz Tests/EditMode/B6314Tests.cs pod game/Assets/_Project i oba pliki .meta. Poza grą STATUS.md i niniejsze artefakty.
Unity UNVERIFIED. Bez build_world, integracji ze stanem gry i zmian wizualnych. Lider uruchamia zbiorczy EditMode D107 i potwierdza w XML 5 przypadków Game.Tests.EditMode.B6314Tests.
