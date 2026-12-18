# B-5915 · Powrót z pustymi paletami

Gałąź codex-g83-b5915-s25. Baza 5084f5f0ae9275deed6c4e0baf3837c71c8ce7f5 nie zawierała modelu ani testów B-5915 (0 przypadków, brak wyniku). SHA kodu z testami 219dc7aab7e836aba0e43d353d28aec34cccd4fc.

Po zmianie Game.Gameplay.GlazeBackhaulChoice wybiera najwyższą dodatnią marżę, przy remisie najmniejsze ID ordinal. Rozliczenia pozostają w kolejności wejścia. Unknown i Incompatible kończą operację przed walidacją. Brak odbioru oznacza Selected == null w istniejącym wyniku. Wadliwe dane zgłaszają ArgumentException lub jej podtyp, przepełnienie OverflowException. Przyjęto dodatnią cenę, masę i miejsca odbioru, oczekiwanie do otwarcia, możliwość zerowej obsługi wewnątrz okna i powrót najpóźniej w minucie terminu.

## Przykład WORKING_VALUE

Dostępne 2 miejsca i 50000 g, termin 1450, paliwo 600 gr/l. Przyjazd 1430, okno [1435,1440), obsługa 5 min, powrót 10 min. Po oczekiwaniu koniec obsługi 1440, powrót 1450. Opłaty 100 gr na każdą alternatywę.

| ID | miejsca | wynagrodzenie gr | ml | paliwo gr | marża gr | decyzja |
|---|---:|---:|---:|---:|---:|---|
| B | 2 | 1100 | 1500 | 900 | 100 | niższa marża |
| A | 2 | 1000 | 1001 | 601 | 299 | wybrano |
| C | 3 | 5000 | 1001 | 601 | 4299 | brak miejsc |

Dla samego A przy 701 gr wynagrodzenia marża 0 gr i brak odbioru, przy 702 gr marża 1 gr i odbiór.

## Próby

.NET SDK 10.0.404, NUnit 3.14.0, Game.Tests.EditMode.B5915Tests 8/8, 61 asercji (po jednym wykonaniu każdej instrukcji Assert). Kopie trzech plików .cs zgodne według SHA-256. GIS 77/77 w 72,60 s. Logi restore.log, sdk.log, gis.log i guid.log. Oba GUID unikalne w śledzonych metadanych gry.

~~~powershell
$p='artifacts/codex-g83-b5915-s25/proba'
Copy-Item game/Assets/_Project/Gameplay/GlazeBackhaulChoice.cs,game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Tests/EditMode/B5915Tests.cs -Destination $p
dotnet restore $p --source "$HOME/.nuget/packages"
dotnet test $p --no-restore --logger 'console;verbosity=detailed'
(Select-String "$p/B5915Tests.cs" -Pattern 'Assert\.').Count
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Zmiany gry obejmują GlazeBackhaulChoice.cs i B5915Tests.cs z odpowiadającymi .meta. Poza nimi STATUS.md oraz dowody w katalogu zadania. Bez integracji, zmian D102, Unity, build_world i visual-qa. Unity UNVERIFIED. Lider po zbiorczym EditMode powinien potwierdzić w XML 8 udanych przypadków Game.Tests.EditMode.B5915Tests.
