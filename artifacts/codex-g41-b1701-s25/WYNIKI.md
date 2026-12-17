# B-1701 · Czy partie mogą jechać razem?

Gałąź codex-g41-b1701-s25 startowała z 36f0a0379, potomka 56bd151e3. CargoFit.cs identyczny w obu rewizjach.

## Wynik offline

`dotnet run --project artifacts/codex-g41-b1701-s25/proba` — PASS, 18/18 scenariuszy WORKING_VALUE. SDK 10.0.404. MSBuild kopiuje rzeczywiste CargoFit.cs i ChillBandIntersection.cs do obj przed kompilacją z kontrolą przepełnień. Oba używają wyłącznie biblioteki standardowej, bez atrap silnika.

Pierwsze 9 wierszy [po.log](po.log) odpowiada [przed.log](przed.log) z próby af8abb89c. CargoFit otrzymuje jedynie deklarację i wymaganą cechę. Temperatury WORKING_VALUE w dziesiątych °C, A zawsze [-10,20].

| Deklaracja | B | Przed | Po |
|---|---|---|---|
| null | wszystkie trzy | Unknown | Unknown |
| None | wszystkie trzy | Incompatible | Incompatible |
| Refrigeration | [20,40] | Compatible | Compatible [20,20] |
| Refrigeration | [21,40] | Compatible | Conflict, dolna B, górna A |
| Refrigeration | [40,21] | Compatible | InvalidInput |

Dodatkowe 9 prób obejmuje remisy w obu kolejnościach, skrajne int, ujemne pasmo, kombinację cech, nieznaną flagę i błędne dane. Próba porównuje wejście z kopią. Granice są porównywane bez odejmowania. Przyjęto niepustą listę i unikalne, niepuste ID według porządku ordinal. Konflikt zwraca wszystkie remisy osobno dla obu granic. Model ocenia jednocześnie obecne partie w jednej komorze, bez harmonogramu.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py --basetemp=artifacts/codex-g41-b1701-s25/pytest-tmp` — [gis.log](gis.log), 77/77 PASS.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ChillBandIntersection.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1701Tests.cs i .meta
- W tym katalogu STATUS.md, WYNIKI.md, przed.log, po.log, gis.log, proba/Program.cs i proba/proba.csproj.

Unity, EditMode oraz visual-qa UNVERIFIED zgodnie z D107. Bez zmian widoków, profilu, scen i konfiguracji. Lider uruchamia zbiorczo `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` po zajęciu slotu.
