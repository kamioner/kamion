# B-2111 • codex-g45-b2111-s25

Dodano Gameplay/DockTransferDwell.cs i Tests/EditMode/B2111Tests.cs z .meta w game/Assets/_Project. Ścieżki $p i $q wywnioskowano z klas i układu projektu. BACKLOG-S40 nieobecny.

## Próba WORKING_VALUE

Obserwacja w minucie 60. Dla P (przyjęcie 10, bez wydania, limit 20) przed zmianą CargoFit.Check zwracał tylko zgodność. Po dodaniu Evaluate uzyskano następujące wyniki.

| declared | CargoFit | Evaluate | przekroczenia |
|---|---|---|---|
| null | Unknown | Unknown | 0 |
| None | Incompatible | Incompatible | 0 |
| Pallets | Compatible | Compatible | 1 otwarte, +30 min |

Dla Pallets przy tej samej obserwacji z 7 pobytów zwrócono 4 w kolejności poniżej.

| ID | przyjęcie | wydanie | limit | pobyt | nadwyżka | stan |
|---|---:|---:|---:|---:|---:|---|
| B | 25 | 55 | 5 | 30 | 25 | zamknięty |
| Z | 20 | 60 | 30 | 40 | 10 | zamknięty |
| a | 10 | 90 | 40 | 50 | 10 | otwarty |
| C | 50 | brak | 6 | 10 | 4 | otwarty |

Pominięto equal (10, brak, 50), future (61, brak, 0) i now (60, brak, 0). Wydanie w chwili obserwacji zamyka przedział. Przyjęto nieujemne minuty i limity oraz jeden pobyt na unikalne ID Ordinal. Dla Compatible walidacja obejmuje także przyszłe rekordy. Błąd danych odrzuca całe wejście wyjątkiem ArgumentException lub pochodnym.

## Dowody

- dotnet run --project artifacts/codex-g45-b2111-s25/proba (SDK 10.0.404). [Log](dotnet.log) potwierdza 69 asercji obejmujących też odwróconą kolejność, brak mutacji, błędne dane i long.MaxValue. Kopie modelu i CargoFit zgodne SHA-256 z Assets. Bez atrap gry. Program.cs używa własnych asercji zamiast NUnit.
- [Log GIS](gis.log) obejmuje test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge przez wgpy.cmd. 77 zaliczonych w 76,95 s.
- Unity UNVERIFIED zgodnie z D107. Lider uruchamia 4 testy B2111Tests w zbiorczym EditMode po zajęciu slotu. Bez zmian wizualnych, PNG, UI, ekonomii ani buildów.
