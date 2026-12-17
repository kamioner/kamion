# B-1610 · Wysokość stosów

Offline PASS. Gałąź codex-g40-b1610-s25 zaczynała pracę na d3589a9100, który zawiera bazę 56bd151e3. Bez zmiany gałęzi.

## Porównanie WORKING_VALUE w mm

Wnętrze 2100, luz górny 100, przekładka 20. Kolejność sztuk B 1000, A 2000, B 990. Bazowy CargoFit.Check przyjmuje tylko cechy. W przed.log zapisano kontekst i odpowiedzi null → Unknown, None → Incompatible, Pallets → Compatible. Brak bazowego pomiaru wysokości. Po zmianie te same werdykty, tylko Pallets daje pomiary (po.log).

| Stos | Wysokość | Zapas po luzie | Za wysoki |
|---|---:|---:|---|
| A | 2000 | 0 | nie |
| B | 2010 | -10 | tak |
| B w próbie kontrolnej bez przekładki | 1990 | 10 | nie |

Jedna sztuka oznacza jedną warstwę. Grubość przekładki jest wspólna dla planu. ID rozróżniają wielkość liter. Ujemny zapas oznacza przekroczenie, również gdy sam wymagany luz przewyższa wnętrze. Wymiary wejściowe int, sumy i różnice long w checked. Błędne dane po pozytywnej ocenie cech powodują ArgumentException lub wyjątek pochodny. Wynik wspólny dla obu skórek, bez podłączania widoków.

## Pliki i odtworzenie

- game/Assets/_Project/Gameplay/PalletStackHeight.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1610Tests.cs i .meta
- artifacts/codex-g40-b1610-s25/ zawiera STATUS.md, WYNIKI.md, przed.log, po.log, gis.log i proba/{Program.cs,proba.csproj}.

Z katalogu worktree w PowerShell, SDK 10.0.404. Projekt kopiuje CargoFit.cs i PalletStackHeight.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. Próba sprawdza też kolejność walidacji, brak mutacji, sumy ponad int i sześć błędnych wejść.

~~~powershell
dotnet run --project artifacts/codex-g40-b1610-s25/proba
$env:PYTHONDONTWRITEBYTECODE='1'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g40-b1610-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

GIS 77 passed w 144,76 s. Unity UNVERIFIED (D107). Lider uruchamia cztery testy Game.Tests.EditMode.B1610Tests w zbiorczym odbiorze fali. Bez build_world, renderów i zmian wizualnych.
