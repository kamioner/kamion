# B-2108 · codex-g45-b2108-s25
Model bbe1c6616, próby c786b89a5. Pod game/Assets/_Project dodano Gameplay/DockTransferHandover.cs i Tests/EditMode/B2108Tests.cs z .meta. Ścieżki wywnioskowano z nazw klas i układu projektu ($p i $q niewypełnione).
Przed zmianą CargoFit zwracał tylko zgodność. Po zmianie wspólny wynik zawiera stan, ostatniego opiekuna i indeks od zera lub null. Pierwsze zerwanie kończy odczyt.
Dane WORKING_VALUE. Start A, declared Pallets poza dwoma wskazanymi wyjątkami. Zapis AB1 oznacza przekazanie z A do B w minucie 1.
- Compatible → Complete. AB1 BC2 daje C, pusta lista daje A, AB0 BA0 daje A, AB i BC w long.MaxValue dają C. Brak zerwania.
- Compatible → Broken. AB1 XC2 BD3 oraz AB2 BC1 dają B i indeks 1. aB1, AB w minucie -1, AA1 i odbiorca z samą spacją dają A i indeks 0.
- Compatible → InvalidInput przy null listy lub null opiekuna. Brak opiekuna i indeksu w wyniku.
- Przy null listy declared null daje Unknown → Unknown, None daje Incompatible → Incompatible. Bez opiekuna i indeksu.
Założenia: zdarzenia punktowe od minuty 0, remisy w kolejności wejścia, przekazanie sobie jest błędem. Porównania ordinal, bez sortowania i arytmetyki czasu.
.NET SDK 10.0.404, dotnet run --project artifacts/codex-g45-b2108-s25/proba. 14/14 PASS w run.log. Asercje trzech pól, powtarzalności i niezmienności wejść. Kopie modelu i CargoFit zgodnego z b887c95397, bez atrap.
wgpy.cmd -m pytest -q dla test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge. 77/77 PASS w 67,90 s, budget.log.
Lider po integracji uruchamia Game.Tests.EditMode.B2108Tests w zbiorczym odbiorze D107. Unity UNVERIFIED. Bez UI, ekonomii i visual-qa.
