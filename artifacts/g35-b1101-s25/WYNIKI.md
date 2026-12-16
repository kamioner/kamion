# B-1101 · Odbiór offline

Start 630693abc zawiera c250c424d. Dane prób i liczby przypadków to WORKING_VALUE.

Przed zmianą DepartureOffers udostępniał osobno 3 ID przed wyjazdem (A,B,C) i 3 bieżące (C,D,A) dla R→H. Zapis w [przed.log](przed.log).
Po zmianie DepartureRetention.TryFind zwraca true i 2 ID (A,C) w pierwotnej kolejności. Dla rozłącznych list zwraca true i [], dla zamiany R→H na H→R lub zmiany jednej firmy false i [].
Porównanie dotyczy migawek. Przyjęcie oferty nadal wymaga sprawdzenia aktualnej dostępności.

## Weryfikacja

`dotnet run --project artifacts/g35-b1101-s25/proba` — SDK 10.0.404, [po.log](po.log), 8/8 PASS, w tym duplikaty, wielkość liter, puste listy i zachowanie wejść.
Projekt proba/proba.csproj kopiuje BackhaulIndex.cs, DepartureOffers.cs i DepartureRetention.cs do obj przed kompilacją. Asercje w proba/Program.cs. Brak atrap silnika, kod korzysta wyłącznie z biblioteki standardowej.
Przez wgpy.cmd uruchomiono `-m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — [budzet.log](budzet.log), 77 PASS.

## Zakres i odbiór

W game/Assets/_Project dodano Gameplay/DepartureRetention.cs i Tests/EditMode/B1101Tests.cs wraz z .meta. Oba GUID unikalne w Assets. Pozostałe pliki to STATUS.md, WYNIKI.md, logi i próba w tym katalogu.
Bez zmian UI, zapisu i źródła ofert. Unity i EditMode UNVERIFIED (D107), bez visual-qa. Lider uruchamia Game.Tests.EditMode.B1101Tests przy odbiorze fali 35.
