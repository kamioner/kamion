# B-2115 · Zamknięcie kursu wyjazdowego

Gałąź codex-g45-b2115-s25. Pliki gry to Gameplay/DockTransferGate.cs i Tests/EditMode/B2115Tests.cs pod game/Assets/_Project wraz z .meta. Ścieżki $p i $q odtworzone według B-2113.

## Wyniki WORKING_VALUE

Przed zmianą CargoFit sprawdzał jedynie wyposażenie. Dla null zwraca Unknown, dla None Incompatible, dla Pallets Compatible. Po zmianie pierwsze dwa wyniki blokują zamknięcie bez czytania manifestu. Dla Pallets model odtwarza stan w kolejności skanów (+ załadunek, − cofnięcie).

| Manifest | Skany | Wynik |
|---|---|---|
| A | +X +A −X −A +A | Ready, na pojeździe A, 0 obcych |
| A | +A +A | Blocked, 1 sztuka A, 1 powtórzenie |
| A | −X −A −X +A | Blocked, 3 błędne cofnięcia X,A,X |
| Z,A,B | +a +B +X | Blocked, brak A,Z, obce X,a |
| A | brak | Blocked, brak A |

Założenia: duplikat aktywnego załadunku blokuje kurs. Powtórzone ID manifestu, puste ID, brak kolekcji lub nieznana operacja dają InvalidInput bez częściowych danych. Pusty manifest i pusty dziennik są zgodne. Zbiory sortowane Ordinal, błędy w kolejności skanów. Brak obliczeń czasu, sumowania liczników i limitów w tej karcie.

## Odbiór

- dotnet run --project artifacts/codex-g45-b2115-s25/proba — SDK 10.0.404, kontrola przepełnień, 29/29 asercji, w tym walidacja i niezależność wyniku od późniejszych zmian wejścia. Log w dotnet.log.
- Kopie CargoFit i DockTransferGate bez atrap. Cases.cs powtarza przypadki NUnit z lokalnymi porównaniami wartości i sekwencji. Bez środowiska Unity.
- wgpy.cmd -m pytest -q dla test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py w tests/gis — 77/77 w 94,12 s, pytest.log.
- Unity i 7 testów NUnit EditMode UNVERIFIED. Lider uruchamia B2115Tests w zbiorczym odbiorze D107. Bez UI, zmian ekonomii, builda i visual-qa.
