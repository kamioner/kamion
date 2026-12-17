# B-1710 · codex-g41-b1710-s25

Start 36f0a0379 zawiera bazę 56bd151e3. PASS offline, Unity UNVERIFIED (D107).

## Próba

`dotnet run --project artifacts/codex-g41-b1710-s25/proba`

SDK 10.0.404 kopiuje CargoFit.cs i ChillDoorBudget.cs do obj przed kompilacją. Bez atrap silnika. Wejścia i liczby prób WORKING_VALUE, sekundy symulacji, Refrigeration, postój [10,40), limit 25. Baza porównawcza sumuje przycięte okresy osobno. To model próby, nie poprzednia funkcja gry.

| Otwarcia | Baza | Po scaleniu | Pozostało | Przekroczono |
|---|---:|---:|---:|---:|
| [20,25), [5,30) |25|20|5|0|
| [20,35), [10,20) |25|25|0|0|
| [0,50), [15,20) |35|30|0|5|

Logi [baza](baza.txt), [asercje](log.txt), [budżety](gis.txt). PASS 2025 uporządkowanych par względem liczenia każdej sekundy, granica long.MaxValue, walidacja i niezmienność wejścia. Null i nieznana flaga dają Unknown, None daje Incompatible. Oba statusy pomijają obliczenia. Przyjęto nieujemne czasy i limit, puste przedziały trwają zero sekund, odwrócone granice powodują wyjątek. Wszystkie drzwi współdzielą limit, więc identyfikatory są zbędne. Temperatura nie uczestniczy w tym obliczeniu.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ChillDoorBudget.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1710Tests.cs i .meta
- artifacts/codex-g41-b1710-s25/ zawiera STATUS.md, WYNIKI.md, trzy logi oraz proba/Program.cs i proba/proba.csproj.

Cztery zestawy GIS przez wgpy.cmd, 77 zaliczonych w 81,11 s. Komenda w STATUS.md z dodatkiem --basetemp=artifacts/codex-g41-b1710-s25/pytest-temp i PYTHONDONTWRITEBYTECODE=1.
Bez zmian UI, scen, profilu i CargoFit. Bez Unity i visual-qa. Lider uruchamia B1710Tests w zbiorczym EditMode fali 41.
