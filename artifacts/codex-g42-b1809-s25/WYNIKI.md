# B-1809 · Dobór tary

Odbiór offline PASS. Gałąź codex-g42-b1809-s25 startowała z 460f6d435, potomka 36f0a0379.

## Wyniki WORKING_VALUE

Brutto Z/K w 100 s, 20 000 kg, limit 10 s. W e185e9b58 model bazowy CargoFit sprawdzał deklarację i nie obliczał netto. Pełne wejścia i wyniki zapisano w przed.log i po.log. Zapis Z/K@95=8000 oznacza zestaw, kurs, sekundę i kg.

| Próba | Przed | Po |
|---|---|---|
| Różne kursy, zestawy i chwile | Compatible | 95 s, tara 8000 kg, netto 12 000 kg |
| Obcy kurs | Compatible | NoTare |
| Wiek 10 s | Compatible | 90 s, tara 8500 kg, netto 11 500 kg |
| Wiek 11 s | Compatible | NoTare |
| Dwie najnowsze tary w 99 s | Compatible | Ambiguous |
| Tara 20 001 kg | Compatible | NegativeNet, zachowana tara, brak netto |
| null | Unknown | Unknown |
| None | Incompatible | Incompatible |

8/8 w obu kolejnościach, bez zmian danych. Dodatkowe asercje PASS dla błędów wejścia, pierwszeństwa CargoFit, starszego remisu, zera i long.MaxValue. Przyjęto okno [brutto − limit, brutto), pusty zakres przy zerowym limicie, dodatnie masy biletów i nieujemne czasy. Wadliwy bilet unieważnia cały zestaw danych po uzyskaniu Compatible. Odejmowanie uporządkowanych nieujemnych wartości long mieści się w long.

## Pliki i odtworzenie

- game/Assets/_Project/Gameplay/BulkScalePair.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1809Tests.cs i .meta
- W katalogu raportu znajdują się STATUS.md, WYNIKI.md, przed.log, po.log, gis.log i proba/ (proba.csproj, Program.cs, BulkScalePair.cs, CargoFit.cs).

Kopie obu klas mają identyczne SHA-256 z odpowiednimi źródłami w Assets. SDK 10.0.404, kontrola przepełnień włączona. Bez atrap silnika, obie klasy korzystają wyłącznie z bibliotek .NET.

~~~powershell
dotnet run --project artifacts/codex-g42-b1809-s25/proba
$env:PYTHONDONTWRITEBYTECODE='1'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py --basetemp=artifacts/codex-g42-b1809-s25/pytest-tmp
~~~

GIS 77/77 PASS w 73,56 s. Unity i visual-qa UNVERIFIED zgodnie z D107. Bez zmian UI, scen, profilu i CargoFit. Lider uruchamia Game.Tests.EditMode.B1809Tests przy odbiorze fali 42.
