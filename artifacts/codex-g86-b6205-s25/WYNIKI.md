# B-6205 · GelatoBay

Gałąź codex-g86-b6205-s25. SHA kodu z testami 462536831e6acf8e45880d559326a8f903260746.
Przed (e578c46ac8799e7242e428e2ec0acaf1656a4dfd) brak GelatoBay i B6205Tests, 0 przypadków tej karty, brak wyniku bazowego.
Po zmianie doszły Gameplay/GelatoBay.cs i Tests/EditMode/B6205Tests.cs pod game/Assets/_Project oraz ich dwa nowe pliki .meta. Poza grą STATUS.md i dowody.

## Odbiór offline

.NET SDK 10.0.404, C# 9, arytmetyka checked. W proba są kopie CargoFit i GelatoBay. Checks.cs powtarza ciała sprawdzeń bez NUnit i atrybutów, Program.cs liczy asercje. Po korekcie zamknięcia elementu XML projektu próby przeszło 7/7 scenariuszy i 36/36 asercji (dotnet.log). Cztery zestawy GIS dały 77/77 (pytest.log). Komendy z katalogu worktree

    dotnet run --project artifacts/codex-g86-b6205-s25/proba -c Release
    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

## Przykłady WORKING_VALUE

- Rampa A, gotowość 15, okno [0,60), załadunek 10 min. Blokady [20,40), [10,25), [22,23), [39,50) zajmują łącznie [10,50). Wynik [50,60), powtórzenie identyczne.
- B, okno [1420,1500), blokady [1400,1435) i [1445,1500). Przy gotowości 1435 wynik [1435,1445), przy 1436 brak miejsca na 10 min.
- Przy remisie Z wygrywa z a według ordinal. Brak deklaracji daje Unknown, pojedyncza cecha Incompatible. Obie cechy pozwalają szukać.
- Przyjęto nieujemne minuty, możliwość startu w chwili gotowości i unikalne ID bez skrajnych spacji. Pusta lista ramp lub koniec poza zakresem okna daje Infeasible, wadliwe dane InvalidData. Minuta przed long.MaxValue mieści jedną minutę, dwóch już nie.

Unity UNVERIFIED. Lider uruchamia zbiorczy EditMode D107 i sprawdza w XML 7 przypadków Game.Tests.EditMode.B6205Tests. Bez Unity, build_world, renderów i integracji z grą.
