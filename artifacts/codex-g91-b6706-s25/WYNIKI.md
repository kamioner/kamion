# B-6706 · Dobór powrotnika

Gałąź codex-g91-b6706-s25. SHA kodu z testami db2182413281f28e9e60fb59c895ffed5adf7883.

Przed zmianą brak modelu i 0 przypadków B6706. Po zmianie dodano game/Assets/_Project/Gameplay/BowlingReturnUnit.cs i game/Assets/_Project/Tests/EditMode/B6706Tests.cs oraz oba .meta z nowymi GUID.

Dane WORKING_VALUE dla toru T, 200–220 mm, deklaracja Pallets | Refrigeration. Przed filtrowaniem 5 ofert, minimum 0 gr dla interfejsu t. Oferty za 1 i 2 gr pomijają odpowiednio 220 i 200 mm. Po filtrowaniu 2 pełne zakresy, 190–230 za 501 gr oraz 200–220 za 500 gr. Wybrano P za 500 gr (5 PLN). Sam styk na 200 i 220 mm dwóch różnych ofert daje NoMatch.

Przyjęto dodatnie średnice z domkniętymi granicami, cenę od zera, dokładne porównanie interfejsu i ID ordinal. Porównania bez odejmowania obsługują int.MaxValue mm i long.MaxValue gr. Pusty katalog daje NoMatch, błędna definicja lub powtórzone ID daje InvalidData. Unknown i Incompatible kończą dobór bez wyboru.

## Odtworzenie z katalogu worktree

~~~powershell
pwsh -File artifacts/codex-g91-b6706-s25/proba/run.ps1
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

.NET SDK 10.0.404, offline.log zawiera PASS cases=7 assertions=43. Skrypt kopiuje CargoFit i model, przepisuje asercje klasy Game.Tests.EditMode.B6706Tests na kontrole .NET bez NUnit i uruchamia 7 równoważnych przypadków. budget.log zawiera 77 passed in 132.46s. Brak pomiaru budżetów sprzed zmiany.

Unity UNVERIFIED zgodnie z D107. Bez build_world i visual-qa. Lider uruchamia zbiorczy EditMode i potwierdza w XML 7 przypadków Game.Tests.EditMode.B6706Tests.
