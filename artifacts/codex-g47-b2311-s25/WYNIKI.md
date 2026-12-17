# B-2311 — najpóźniejszy wyjazd po palety

Wszystkie dane prób to WORKING_VALUE. Przed zmianą CargoFit z d3589a9100 sprawdzał wyposażenie. Dla wymaganych Pallets deklaracje null, None i Pallets dają odpowiednio Unknown, Incompatible i Compatible. Po zmianie PickupLatest zwraca dla pierwszych dwóch stanów Unknown i Incompatible bez godziny, dla Compatible liczy plan.

Wspólna epoka od minuty 0. Termin obejmuje koniec obsługi dostawy. Kolejność jest ustalona, bez wyboru między ID. Przyjęto, że zerowa obsługa wymaga otwartego magazynu. Pusta trasa i okno bez dodatniej długości są błędne.

## Próby WORKING_VALUE

Baza → 10 min → Z [0,200), obsługa 15 → 25 min → A, obsługa 10 → 20 min → dostawa, obsługa 5, termin 200.

| Okno A | Wynik | Wyjazd |
|---|---|---|
| [0,200) | Feasible | 115 |
| [0,150) | Feasible | 90 |
| [140,150) | Feasible | 90 |
| [140,149) | Infeasible | brak |
| [140,130) | Invalid | brak |

Ostatni przejazd null daje Unknown, −1 daje Invalid. Dla X [0,1) przy zerowych czasach i terminie 0 lub 1 wyjazd wynosi 0. Przy terminie 0, obsłudze dostawy i ostatnim przejeździe po long.MaxValue wynik to Infeasible bez zawinięcia. Dla X [0,long.MaxValue), obsługi 1, terminu long.MaxValue i pozostałych czasów 0 wynik to long.MaxValue − 1.

## Weryfikacja

SDK 10.0.404, 16/16 asercji (3 CargoFit i 13 modelu) w [dotnet.log](dotnet.log). Cztery zestawy budżetowe przez wgpy.cmd, [77/77](pytest.log). Kopie źródeł w proba odpowiadają tej próbie. Po zmianach odśwież je przed powtórzeniem.

~~~powershell
Copy-Item game/Assets/_Project/Gameplay/CargoFit.cs,game/Assets/_Project/Gameplay/PickupLatest.cs artifacts/codex-g47-b2311-s25/proba
dotnet run --project artifacts/codex-g47-b2311-s25/proba
~~~

Zmiany gry obejmują Gameplay/PickupLatest.cs, Tests/EditMode/B2311Tests.cs i oba .meta. Jeden wynik dla obu skórek, bez integracji UI i zmian ekonomii. Unity UNVERIFIED według D107. Lider uruchamia 13 testów B2311Tests zbiorczo. Brak zmian wizualnych i renderów.
