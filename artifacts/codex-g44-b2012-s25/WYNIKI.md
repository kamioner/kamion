# B-2012 · codex-g44-b2012-s25

Odbiór offline PASS. Start gałęzi b887c95397. CargoFit.cs bez różnic względem e2bbd0c2d4.

## Porównanie

Dane WORKING_VALUE. Limit 1000 kg i 8 miejsc. Odrzucono całe palety A (60 kg, 1 miejsce) i a (40 kg, 1 miejsce). Przy Pallets baza sprawdzała tylko wyposażenie. Oczekiwane salda i decyzje potwierdzono asercjami.

| Przed, kg / miejsca | CargoFit | Po, kg / miejsca | Saldo kg / miejsca | Decyzja |
|---|---|---|---|---|
|950 / 4|Compatible|1050 / 6|−50 / +2|ExceedsLimits|
|900 / 6|Compatible|1000 / 8|0 / 0|Fits|
|800 / 7|Compatible|900 / 9|+100 / −1|ExceedsLimits|

W każdym wierszu null daje Unknown, a None daje Incompatible przed i po zmianie. Oba salda pozostają wtedy null. Próba obejmuje też odwrócenie kolejności, błędne dane, duplikaty ID, nieznane flagi i przepełnienie obu sum.

Przyjęto całkowite kg, dodatnią masę i liczbę miejsc każdej palety oraz nieujemne limity. Pusta lista ocenia bieżący ładunek. ID są unikalne w dostawie według StringComparer.Ordinal. Wynik jest jeden dla całej grupy i obu skórek. Bez księgowania, zmian stanu, UI i scen.

## Pliki i odtworzenie

- game/Assets/_Project/Gameplay/ReceiptReturnLoad.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B2012Tests.cs oraz .meta
- W katalogu raportu STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, baza.log, po.log i budzety.log.

`dotnet run --project artifacts/codex-g44-b2012-s25/proba` — SDK 10.0.404, C# 9. Projekt kopiuje rzeczywiste CargoFit.cs i ReceiptReturnLoad.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. baza.log zawiera 9 wyników sprzed implementacji. po.log powtarza bazę i dodaje decyzje oraz PASS.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — 77 passed in 77.82s, budzety.log.

Unity UNVERIFIED (D107). Lider uruchamia B2012Tests w zbiorczym odbiorze EditMode. Bez build_world, buildu i visual-qa.
