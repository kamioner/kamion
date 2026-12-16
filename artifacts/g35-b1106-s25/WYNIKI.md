# B-1106 · codex-g35-b1106-s25

Offline PASS. Start 630693abc zawiera bazę c250c424d. Kontrakt GateWaypoint bez zmian.

GateVisitOrder.At przyjmuje uporządkowane trójki (RegionId, CompanyId, Point) i indeks od zera. Wywołujący odpowiada za zgodność kontekstu z punktem. Z punktu odczytywane jest wyłącznie GateId. Identyfikatory są porównywane dokładnie. Wynik (Number, Total) jest wspólny dla obu skórek. Błędny indeks, brak punktu lub pusty kontekst w trasie daje null.

## Próba WORKING_VALUE

`dotnet run --project artifacts/g35-b1106-s25/proba` (SDK 10.0.404). Projekt kopiuje do obj źródła GateVisitOrder, GateWaypoint, CompanyDirectory, DeliveryReceipt i DeliveryLedger. Bez atrap silnika. Punkty powstają przez TryCreate w fikcyjnych katalogach. Ostatnie A ma inną współrzędną niż pierwsze. Model bazowy to porównanie po samym GateId przygotowane do próby.

| Wejście w kolejności postojów | Przed | Po |
|---|---|---|
| r/c/A, r/c/B, r/c/A | 1/2, 1/1, 2/2 | 1/2, 1/1, 2/2 |
| r/c/A, r/d/A, s/c/A, r/c/A | 1/4, 2/4, 3/4, 4/4 | 1/2, 1/1, 1/1, 2/2 |
| -1 i długość każdej trasy | brak | brak |

Logi [przed](przed.log) i [po](po.log) zawierają wyniki według indeksu. PASS obejmuje też asercje braku kontekstu.

[Budżety](budget.log) przeszły 77/77 w 119,99 s.

```powershell
$env:PYTHONDONTWRITEBYTECODE='1'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/g35-b1106-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

## Pliki i odbiór

- game/Assets/_Project/Gameplay/GateVisitOrder.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1106Tests.cs i .meta
- W tym katalogu STATUS.md, WYNIKI.md, trzy logi oraz proba/Program.cs i proba/proba.csproj.

GUID sprawdzone w Assets. Bez zmian UI, scen i profilu. Unity UNVERIFIED zgodnie z D107. Bez visual-qa. Lider uruchamia Game.Tests.EditMode.B1106Tests przy odbiorze fali 35.
