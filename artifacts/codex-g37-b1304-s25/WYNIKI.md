# B-1304 — bieżąca seria strat firmy

Gałąź codex-g37-b1304-s25. Brak BACKLOG-S32 w tej bazie, zastosowano zakres ze zlecenia.
Wartości prób to WORKING_VALUE. Model bazowy CompanyDaySeries.Project zwracał salda, bez agregatu serii.
W przed.log zapisano różnice zamknięcie minus otwarcie. Każdy dzień próby pochodzi z osobnej projekcji od 100 PLN.
po.log zawiera identyczne wejścia i wyniki CompanyLossRun.Calculate. Wszystkie 8 prób zachowało referencje i kolejność.

| Start | Przed, dzień i zmiana PLN | Dni | Strata PLN | Koniec |
|---|---|---:|---:|---|
|3|0 −8, 1 zero, 2 −4, 3 −2|2|6|Zero|
|2|3 −8, 2 −0,01, 1 +2|1|0,01|Profit|
|3|1 −8, 3 −2|1|2|Gap|
|2|1 −8, 3 −2|0|0|MissingDay|
|0|puste|0|0|MissingDay|
|1|1 −0,1, 0 −0,2, 1 +1|2|0,30|StartOfHistory|
|1|0 −8, 1 zero|0|0|Zero|
|1|0 −8, 1 +1|0|0|Profit|

Pierwszy wpis dnia wygrywa. Gap oznacza brak poprzednika przy istniejącym starszym wpisie.
StartOfHistory oznacza wyczerpanie dostępnej historii. Kwoty decimal muszą mieścić się w zakresie typu.

## Odtworzenie

```powershell
dotnet run --project artifacts/codex-g37-b1304-s25/proba
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

SDK 10.0.404. proba/proba.csproj kopiuje CompanyLossRun, CompanyDaySeries i CashReconciliation do obj przed kompilacją. Brak atrap silnika. Asercje w proba/Program.cs. Baza do odtworzenia w commicie 212ce7698. GIS 77/77 PASS w gis.log.

Nowe pliki gry pod game/Assets/_Project to Gameplay/CompanyLossRun.cs i Tests/EditMode/B1304Tests.cs oraz oba .meta. GUID-y sprawdzone w Assets.
Dowody w tym katalogu obejmują STATUS.md, WYNIKI.md, proba i trzy logi.
Bez zmian widoków, zapisu i scen. Unity UNVERIFIED według D107. Lider uruchamia 8 testów NUnit podczas zbiorczego EditMode. Bez visual-qa.
