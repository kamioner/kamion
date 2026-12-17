# B-1906 · codex-g43-b1906-s25

Baza e2bbd0c2d4 bez S38. Zakres według karty. Wynik offline PASS.
W game/Assets/_Project dodano Gameplay/CratePickupCap.cs i Tests/EditMode/B1906Tests.cs z plikami .meta. Oba GUID unikalne w Assets.
W katalogu raportu są STATUS.md, logi oraz proba/{proba.csproj,Program.cs,CargoFit.cs,CratePickupCap.cs}.
Kopie źródeł zgodne według SHA-256. Brak atrap silnika, oba typy zależą tylko od .NET.

## Porównanie WORKING_VALUE

Tara każdej palety 200 g, skrzynka 50 g, 10 sztuk na palecie, razem 700 g.
Przed zmianą CargoFit.Check podawał tylko werdykt. Po zmianie werdykt zachowany. Kreska oznacza brak obliczeń.

|Deklaracja|Sztuki|Wolne g|Miejsca|Przed i po|Palety po|Pozostało szt.|Ograniczenia|
|---|---:|---:|---:|---|---:|---:|---|
|null|23|1400|2|Unknown|—|—|—|
|None|23|1400|2|Incompatible|—|—|—|
|Pallets|23|1400|2|Compatible|2|3|zapas, masa, miejsca|
|Pallets|9|1400|2|Compatible|0|9|zapas|
|Pallets|23|199|2|Compatible|0|23|masa|
|Pallets|33|2100|1|Compatible|1|23|miejsca|

Reszta obejmuje wszystkie nieodebrane sztuki. Flagi oznaczają każdy limit równy minimum po dzieleniu całkowitym. Tara może być zerowa, masa skrzynki i liczba sztuk na palecie muszą być dodatnie. Błędne zakresy powodują ArgumentOutOfRangeException, przepełnienie masy powoduje OverflowException. Brak ID, czasu i kwot w tym obliczeniu. Bez zmian UI i profilu.

## Odtworzenie

- dotnet run --project artifacts/codex-g43-b1906-s25/proba
- SDK 10.0.404. przed.log z 5c5e7f375, po.log z 2bcecffb9. PASS dla 11 wyników i 8 wyjątków.
- cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g43-b1906-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
- gis.log potwierdza 77 zaliczonych testów w 110,95 s.
- Unity UNVERIFIED według D107. Lider uruchamia B1906Tests w zbiorczym EditMode fali 43. Bez zmian wizualnych i bez renderów.
