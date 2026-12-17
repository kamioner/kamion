# B-2414 | Postój naczepy po zdjęciu z wagonu

Model w game/Assets/_Project/Gameplay/RailStorage.cs i testy w game/Assets/_Project/Tests/EditMode/B2414Tests.cs wraz z plikami .meta. Bez zmian D102, świata i UI.

## Wynik offline

.NET SDK 10.0.404, kontrola przepełnienia włączona. 14/14 prób sprawdza werdykt CargoFit przed wyceną oraz status, jednostki i grosze po wycenie. Puste pola oznaczają null. Przy odmowie obie liczby są null. Cztery zestawy GIS przez wgpy.cmd przeszły 77/77 (pytest.log).

WORKING_VALUE dla wszystkich prób. Kolejne kolumny logu to deklaracja, gotowość, odbiór, darmowe minuty, minuty jednostki, grosze za jednostkę, werdykt CargoFit, status RailStorage, jednostki i suma w groszach. Przy gotowości 100 darmowy przedział [100,130) daje 0 gr przy odbiorze 130. Odbiory 131 i 145 kosztują po 125 gr, a 146 kosztuje 250 gr.

~~~text
PASS Pallets 100 130 30 15 125 | Compatible -> Quoted 0 0
PASS Pallets 100 131 30 15 125 | Compatible -> Quoted 1 125
PASS Pallets 100 145 30 15 125 | Compatible -> Quoted 1 125
PASS Pallets 100 146 30 15 125 | Compatible -> Quoted 2 250
PASS Pallets 100 100 30 15 125 | Compatible -> Quoted 0 0
PASS null 100 146 30 15 125 | Unknown -> Unknown
PASS None 100 146 30 15 125 | Incompatible -> Incompatible
PASS Pallets 100  30 15 125 | Compatible -> NoSolution
PASS Pallets 100 99 30 15 125 | Compatible -> InvalidInput
PASS Pallets 0 1 0 0 125 | Compatible -> InvalidInput
PASS Pallets 0 1 0 1 -1 | Compatible -> InvalidInput
PASS Pallets 0 2 0 1 9223372036854775807 | Compatible -> Overflow
PASS Pallets 0 9223372036854775807 0 1 1 | Compatible -> Quoted 9223372036854775807 9223372036854775807
PASS Pallets 1 9223372036854775807 9223372036854775807 2 125 | Compatible -> Quoted 0 0
~~~

## Powtórzenie z katalogu worktree

~~~powershell
Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/RailStorage.cs artifacts/codex-g48-b2414-s25/proba/
dotnet run --project artifacts/codex-g48-b2414-s25/proba
~~~

## Ograniczenia

Wycena jednego terminu przekazanego przez wywołującego. Brak terminu oznacza NoSolution. Nie ma listy ofert ani remisów ID. Minuty od epoki są nieujemne, stawka może być zerowa. CargoFit ma pierwszeństwo przed walidacją taryfy. BACKLOG-S43.md niedostępny w worktree.

Unity UNVERIFIED zgodnie z D107. Lider uruchomi B2414Tests w zbiorczym EditMode. Bez zmian wizualnych i bez PNG.
