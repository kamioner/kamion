# B-1707 · Kiedy brakuje zapisu temperatury?

Odbiór offline PASS. Start gałęzi 36f0a0379 zawiera bazę 56bd151e3.
Wspólny wynik dla obu skórek zawiera werdykt CargoFit i uporządkowane maksymalne luki.

## Odtworzenie

Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g41-b1707-s25/proba`.
SDK 10.0.404. Projekt kopiuje CargoFit.cs i ChillTraceGaps.cs do obj przed kompilacją.
Brak atrap silnika i zależności Unity. Program.cs porównuje werdykty i sprawdza luki,
niezmienność próbek, błędne dane i przycięcie ważności przy long.MaxValue.

## Przed i po

Dane prób WORKING_VALUE. Okno [10,40) s, ważność 5 s, temperatura −1,5 °C.
W przed.log bazowy CargoFit podawał tylko werdykt. W po.log te same 12 werdyktów.
Dla null wynik Unknown, dla None Incompatible, w obu przypadkach bez obliczeń.
Dla Refrigeration wynik Compatible i następujące luki w sekundach.

| Odczyty | Luki po zmianie |
|---|---|
| 30, 8, 12, 17, 12, 40 | [22,30), [35,40) |
| brak | [10,40) |
| 10, 15, 20, 25, 30, 35 | brak |
| 5, 39 | [10,39) |

Przyjęto nieujemny czas symulacji, niepuste okno i dodatnią wspólną ważność.
Każdy zapis liczy się do pokrycia niezależnie od temperatury. Duplikaty są dozwolone.
Dla Compatible brak kolekcji i błędne zakresy powodują wyjątki argumentów.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ChillTraceGaps.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1707Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.log, po.log i budget.log.

Budżety GIS przez wgpy.cmd, 77 zaliczonych w 77,45 s (budget.log).

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g41-b1707-s25/pytest-tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Unity UNVERIFIED (D107). Lider uruchamia B1707Tests w zbiorczym EditMode fali 41.
Bez zmian widoków, profilu i scen. Bez visual-qa, PNG i buildu.
