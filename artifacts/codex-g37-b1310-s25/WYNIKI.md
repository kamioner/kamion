# B-1310 · codex-g37-b1310-s25

Start a2b6e13f4 zawiera a0ccf72ae. DeliveryLedger.cs bez różnic między tymi wersjami.

## Wynik offline PASS

Dane prób WORKING_VALUE. Dla A,B,A,A przed (model szukający wstecz, 033707ff0) i po (słownik ostatnich pozycji) odstępy wynoszą brak, brak, 1, 0. Poprzednie GUID odpowiadają pozycjom brak, brak, 1, 3. Płatność 0 PLN za pierwszy kurs zmieniła kolejność księgi z 1,2,3,4 na 2,3,4,1. Wyniki pozostały identyczne. Puste wejście dało zero wierszy. Lista GUID i mapa dostaw pozostały bez zmian.

Uruchom z korzenia worktree `dotnet run --project artifacts/codex-g37-b1310-s25/proba`. SDK 10.0.404 kopiuje DeliveryLedger.cs i RouteRepeatDistance.cs do obj. Bez atrap silnika. Program.cs sprawdza nową księgę oraz odtwarza GUID z przed.log dla tych samych tras i płatności. Log po.log zawiera wynik PASS. Format wiersza to GUID, trasa, płatność w PLN, poprzedni GUID i odstęp. Znak minus oznacza brak.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — gis.log, 77 passed in 165.17s.

## Pliki i ograniczenia

- game/Assets/_Project/Gameplay/RouteRepeatDistance.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1310Tests.cs oraz .meta
- artifacts/codex-g37-b1310-s25/ zawiera STATUS.md, WYNIKI.md, przed.log, po.log, gis.log, proba/Program.cs i proba/proba.csproj.

Calculate wymaga kolejności przyjęć i mapy dostaw tego samego profilu z wpisem dla każdego GUID. Sama księga po rozliczeniach nie pozwala odzyskać kolejności. Jedno przejście po przyjęciach, dodatkowa pamięć proporcjonalna do liczby tras poza wynikiem. Bez zmian zapisu, UI i scen.

Unity i EditMode UNVERIFIED (D107). Brak zmian wizualnych i renderów. Lider uruchamia testy zbiorczo przy odbiorze fali, w tym B1310Tests.
