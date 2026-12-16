# B-1212 — najbliższy próg klienta

Wynik offline pozytywny. Start gałęzi codex-g36-b1212-s25 na a0ccf72ae, potomku 630693abc. Obie zależności bez różnic względem bazy. S31 brak w worktree, zakres według karty.

## Odtworzenie
`dotnet run --project artifacts/codex-g36-b1212-s25/proba`

SDK 10.0.404, kod wyjścia 0. Projekt proba/proba.csproj kopiuje DeliveryLedger.cs, ClientUnlockEvidence.cs i NextClientMilestone.cs do obj przed kompilacją. Bez atrap silnika. Program.cs buduje rzeczywisty Snapshot w pamięci w tym samym zestawie, bez pliku profilu. NUnit używa publicznych metod księgi na pliku tymczasowym.

## Dane WORKING_VALUE
Każda litera w kolumnie płatności oznacza jedną opłaconą dostawę za 1 PLN. Kolumna przed obejmuje tylko klientów przekazanych do selekcji. Logi przed.log i po.log zawierają te same wartości Remaining.

| Próg | Płatności | Przed (Remaining) | Po (ID ordinal) |
|---|---|---|---|
|3|BBAACCCD|B=1,A=1,C=0,D=2|A,B|
|3|BBAACCCD|C=0|[]|
|5|aaZZb|b=4,a=3,Z=3|Z,a|
|0|A|A=0|[]|
|3|brak|pusta mapa|[]|

NextClientMilestone.Find czyta mapę jednego profilu, pomija brak dowodu i zakończonych klientów. Próg uwzględnia wyłącznie model. Bez zmian zapisu, UI i scen.

## Pliki i odbiór
- game/Assets/_Project/Gameplay/NextClientMilestone.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1212Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.log, po.log, budzety.log.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

77 passed in 163.44s. Unity, EditMode i obraz UNVERIFIED zgodnie z D107. Lider uruchamia Game.Tests.EditMode.B1212Tests podczas odbioru fali 36.
