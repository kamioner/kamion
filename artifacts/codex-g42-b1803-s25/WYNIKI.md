# B-1803 · codex-g42-b1803-s25
Baza 36f0a0379 bez S37. Zakres według karty w zleceniu. Odbiór offline PASS. Unity UNVERIFIED (D107).

## Wyniki
Scenariusze i liczby prób WORKING_VALUE. Wejścia i ręczny model zachłanny w PRZED.md. Baza zawierała tylko kontrolę zgodności dla tego zadania.

| Próba | Przed | Po | Węzły | Dowód optimum |
|---|---|---|---:|---|
| Pułapka | A 6 kg / 5 l | B,C 10 kg / 10 l | 4 | tak |
| Remis | a 10 kg / 9 l | Z,b 10 kg / 10 l | 3 | tak |
| Budżet 2 | A 6 kg / 5 l | A 6 kg / 5 l | 2 | nie |
| null | Unknown | Unknown | 0 | nie |
| None | Incompatible | Incompatible | 0 | nie |

Choose sprawdza CargoFit przed odczytem partii. Przy Compatible wymaga dodatnich całkowitych kg i litrów, niepustych unikalnych ID i nieujemnych limitów. Odejmowanie od limitu przed dodaniem chroni sumy. Węzłem jest pusty wybór lub dopuszczalne rozszerzenie. Przy budżecie 0 brak dowodu. Jeśli pozostaje kolejny węzeł po osiągnięciu limitu, wynik jest częściowy. Pierwsze osiągnięcie limitu kg dowodzi optimum dzięki porządkowi Ordinal. W najgorszym przypadku liczba podzbiorów rośnie wykładniczo. Budżet nie ogranicza czasu sortowania ani sprawdzania odrzuconych rozszerzeń.

## Odtworzenie
Z katalogu worktree, SDK 10.0.404

    dotnet run --project artifacts/codex-g42-b1803-s25/proba

proba/proba.csproj kopiuje rzeczywiste CargoFit.cs i BulkLotChoice.cs do obj przed kompilacją. Brak atrap silnika. proba/Program.cs sprawdza scenariusze, walidację, long.MaxValue i 500 zestawów po 8 partii względem wszystkich podzbiorów. Log dotnet.log PASS.

    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

pytest.log zawiera wynik 77 passed in 88.54s.

## Pliki i odbiór
Dodano game/Assets/_Project/Gameplay/BulkLotChoice.cs i game/Assets/_Project/Tests/EditMode/B1803Tests.cs wraz z .meta. Oba GUID unikalne w Assets. Pozostałe pliki to wymienione dowody, STATUS.md i WYNIKI.md w katalogu zadania. Bez zmian widoków, zapisu, danych i konfiguracji. Bez Unity i visual-qa. Lider uruchamia sześć testów B1803Tests w zbiorczym EditMode fali 42.
