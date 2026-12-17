# B-1811 · codex-g42-b1811-s25
Start e2bbd0c2d zawiera 36f0a0379. Odbiór offline PASS. Unity UNVERIFIED (D107).

## Próba WORKING_VALUE
`dotnet run --project artifacts/codex-g42-b1811-s25/proba` — SDK 10.0.404, 18/18 PASS.
Projekt kopiuje rzeczywiste CargoFit.cs i BulkRouteCap.cs do obj przed kompilacją. Bez atrap silnika.
Przed zmianą sam CargoFit.Check zwracał dla null, None i LooseBulk odpowiednio Unknown, Incompatible i Compatible. Nie wyznaczał przekroczeń ani maksimum (przed.log).
Po zmianie dwa pierwsze wyniki pozostają bez mas i przekroczeń. Dla LooseBulk przy tarze 10 000 i ładunku 6000 kg uzyskano poniższy przebieg (po.log zawiera wejście i wynik zbiorczy).

|Odcinek|Zmiana kg|Limit kg|Brutto kg|
|---|---:|---:|---:|
|A|0|16000|16000|
|B|-4000|12000|12000|
|b|+3000|14000|15000|
|C|+2000|16000|17000|

Pierwsze przekroczenie na b (indeks 2) o 1000 kg. Maksimum 17 000 kg liczone po zmianach na wjazdach.
Kolejność z wejścia, powtórzenia ID dozwolone. Dodatnia tara i limity, nieujemny ładunek, całe kg typu long.
Pusta trasa, błędne dane, przepełnienie lub rozładunek ponad stan unieważniają cały wynik.
GIS 77/77 PASS (gis.log). Komenda w PowerShell przy PYTHONDONTWRITEBYTECODE=1
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_hero_bridge.py tests/gis/test_world_v31.py tests/gis/test_typology_0238.py`

## Pliki i odbiór
- game/Assets/_Project/Gameplay/BulkRouteCap.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1811Tests.cs i .meta
- artifacts/codex-g42-b1811-s25/ — STATUS.md, WYNIKI.md, przed.log, po.log, gis.log, proba/Program.cs i proba/proba.csproj

Bez zmian UI, profilu i scen. Bez Unity i visual-qa. Lider uruchamia B1811Tests w zbiorczym EditMode fali 42.
