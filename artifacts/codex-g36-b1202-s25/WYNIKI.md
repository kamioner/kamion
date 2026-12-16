# B-1202 — wynik offline

Gałąź codex-g36-b1202-s25 od a0ccf72ae zawiera 630693abc. Brak S31, zakres według karty.

W game/Assets/_Project dodano Gameplay/BalanceDrawdown.cs i Tests/EditMode/B1202Tests.cs wraz z .meta. Oba GUID-y unikalne w Assets. W tym katalogu są STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj i trzy logi.

## Próba WORKING_VALUE

Uruchom z korzenia worktree `dotnet run --project artifacts/codex-g36-b1202-s25/proba`. SDK 10.0.404 kopiuje CompanyDaySeries, CashReconciliation i BalanceDrawdown do obj przed kompilacją. Brak atrap silnika i zależności Unity. Log bazowy przed.log (commit 088841328, przecinek dziesiętny), po zmianie po.log (kropka dziesiętna). 5/5 PASS.

Pierwsze otwarcie 10 PLN w dniu 4. Model bazowy zwracał serię bez miary spadku. Zamknięcia pozostały identyczne.

| Zamknięcia PLN | Spadek PLN | Od | Do |
|---|---:|---|---|
|20 → 8 → 30|12|zamknięcie 4|zamknięcie 5|
|11 → 13|0|—|—|
|−2,25 → 10 → −2,25|12,25|otwarcie 4|zamknięcie 4|
|10|0|—|—|
|brak dni|0|—|—|

Calculate zakłada chronologiczną serię Project jednej firmy. Jeden przebieg, stała pamięć dodatkowa. Przy remisie zostaje pierwsza para. Bez spadku obie daty są null. Dni to numery symulacji.

## Kontrola

budzet.log — 77 passed in 145.20s. Komenda przy PYTHONDONTWRITEBYTECODE=1

```
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Unity UNVERIFIED według D107. Bez zmian UI, profilu i scen, bez visual-qa. Lider uruchamia B1202Tests w zbiorczym EditMode.
