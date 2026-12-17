# B-2001 · codex-g44-b2001-s25

Baza e2bbd0c2d4 bez BACKLOG-S39. Zakres według karty. Odbiór offline PASS.

## Odtworzenie

`dotnet run --project artifacts/codex-g44-b2001-s25/proba`

SDK 10.0.404. proba/proba.csproj kopiuje rzeczywiste CargoFit.cs i ReceiptSealTrail.cs do obj przed kompilacją. Brak atrap silnika i zależności Unity. proba/Program.cs sprawdza wyniki asercjami. Logi [przed](przed.log) i [po](po.log).

Model bazowy próby porównuje odczyt tylko z numerem startowym po CargoFit.Check. Wszystkie dane prób i liczby scenariuszy to WORKING_VALUE. Start A, limit jednej wymiany, autoryzacja w 10 s.

|Deklaracja|Zmiana|Odczyt|Przed|Oczekiwano i uzyskano po|
|---|---|---|---|---|
|Pallets|A → B|B|Mismatch|Match|
|Pallets|A → B|X|Mismatch|Mismatch|
|Pallets|A → B|null|MissingReading|MissingReading|
|Pallets|X → B|A|Match|BrokenTrail, indeks 0, oczekiwano A|
|null|A → B|B|Unknown|Unknown|
|None|A → B|B|Incompatible|Incompatible|

Zgodność statusów z oczekiwaniami wzrosła z 4/6 do 6/6. Przyjęto kolejność rosnącą sekund symulacji, przy remisie kolejność wejścia. Brak autoryzacji przerywa ciągłość. Identyczne numery w wymianie oznaczają błędne dane. Pusty odczyt lub same białe znaki oznaczają brak odczytu. Indeks od zera dotyczy wejścia. Dodatkowe asercje obejmują Ordinal, brak mutacji, limit, wadliwe dane i czas od 0 do long.MaxValue bez odejmowania. Karta nie wymaga operacji pieniężnych ani okien czasowych.

## Kontrola

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider --basetemp=artifacts/codex-g44-b2001-s25/tmp tests/gis/test_budget_0221.py tests/gis/test_hero_bridge.py tests/gis/test_world_v31.py tests/gis/test_typology_0238.py`

[GIS](gis.log) 77 passed in 106.43s. Oba GUID występują pojedynczo w game/Assets. git diff --check PASS.

Nowe pliki gry w game/Assets/_Project obejmują Gameplay/ReceiptSealTrail.cs i Tests/EditMode/B2001Tests.cs wraz z .meta. Pozostałe pliki to STATUS.md, WYNIKI.md, projekt próby oraz trzy logi w katalogu zadania.

Unity i NUnit EditMode UNVERIFIED według D107. Bez zmian UI, scen, profilu i bez visual-qa. Lider przy odbiorze fali uruchamia po zajęciu slotu `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` i sprawdza B2001Tests.
