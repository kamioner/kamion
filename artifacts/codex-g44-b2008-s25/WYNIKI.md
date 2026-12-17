# B-2008 • Fala 44

Gałąź codex-g44-b2008-s25, start b887c95397 zawiera e2bbd0c2d4. Odbiór offline PASS. Unity UNVERIFIED (D107).

## Odtworzenie
```powershell
dotnet run --project artifacts/codex-g44-b2008-s25/proba
$env:PYTHONDONTWRITEBYTECODE='1'
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
SDK 10.0.404. proba/proba.csproj kopiuje CargoFit.cs i ReceiptRecountVote.cs do obj przed kompilacją. proba/Program.cs wykonuje asercje. Bez atrap silnika, oba źródła korzystają wyłącznie z bibliotek standardowych. Log GIS [gis.log](gis.log) potwierdza 77 zaliczonych testów. git diff --check bez błędów. Oba GUID występują pojedynczo w śledzonych metadanych Assets.

## Wyniki
[Wejścia i baza](base.log) oraz [wynik i asercje](after.log). Dane prób WORKING_VALUE, pozycja P, limit 10. Litery identyfikują kontrolerów. Baza to sam CargoFit.Check, bez rozstrzygania liczby. Po zmianie 8/8 wyników zgodnych z oczekiwaniami.

|Deklaracja i głosy|Przed|Po|
|---|---|---|
|null AB 7,7|Unknown|Unknown, brak pozycji|
|None AB 7,7|Incompatible|Incompatible, brak pozycji|
|Pallets AB 7,7|Compatible|Agreement 7|
|Pallets AB 7,9|Compatible|NeedThird|
|Pallets ABC 7,9,7|Compatible|Majority 7|
|Pallets ABC 7,9,9|Compatible|Majority 9|
|Pallets ABC 7,9,8|Compatible|Disputed|
|Pallets AA 7,7|Compatible|DuplicateController|

Głosy w kolejności liczeń. Jeden wymaga drugiego. Powtórzenie kontrolera odrzuca wynik danej pozycji. Przy zgodzie pierwszej pary trzeci poprawny głos nie zmienia decyzji. Pozycje sortowane Ordinal. Brak większości lub odrzucenie pozostawia AcceptedCount puste. Puste dostawy, błędne ID, powtórzone pozycje, liczba głosów poza 1–3 i ilości poza 0..maxCount powodują wyjątki argumentów. Bez sumowania, sprawdzono 0 i Int64.MaxValue. Brak operacji czasowych i pieniężnych.

## Pliki i odbiór
- game/Assets/_Project/Gameplay/ReceiptRecountVote.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B2008Tests.cs oraz .meta
- W tym katalogu STATUS.md, WYNIKI.md, trzy logi oraz źródła próby wymienione wyżej.

Bez zmian widoków, profilu i scen. Bez Unity, visual-qa i buildu. Lider uruchamia B2008Tests w zbiorczym EditMode fali 44.
