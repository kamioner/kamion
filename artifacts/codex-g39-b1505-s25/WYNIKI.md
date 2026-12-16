# B-1505 · codex-g39-b1505-s25

Baza febbc8e81 bez S34, zakres według karty. PASS offline. SDK 10.0.404.
`dotnet run --project artifacts/codex-g39-b1505-s25/proba` kopiuje DockEnvelope i DockFootprintMatch do obj i kompiluje je bez atrap silnika. Program.cs odtwarza bazę, Checks.cs sprawdza 9 wyników, 8 wyjątków i zachowanie wejścia. Logi [przed](przed.log) i [po](po.log).

Dane WORKING_VALUE w metrach i radianach od +Z ku +X. Rampy w kolejności Z, B, A mają rozmiar 4 × 10, środki X odpowiednio 0, 20, 0. Naczepa 2 × 8. Wszystkie Z i kąty równe 0. Przydział Z, tolerancja 0,25 m na krawędź.

| X | Przed, osobne Fits dla Z/B/A | Po, ID i ocena |
|---|---|---|
| 1,25 | tak/nie/tak | Z, A · Overlap · Ambiguous |
| 1,26 | nie/nie/nie | brak · None · Unmatched |
| 20 | nie/tak/nie | B · Unique · Unmatched |

Przy X = 20 zmiana przydziału na B daje Confirmed. ID porównywane dokładnie. Null przydziału oznacza Missing, ID spoza listy UnknownId. Pusta lista daje None. Błędne dane i powtórzone ID przerywają ocenę wyjątkiem.

Nowe pliki pod game/Assets/_Project to Gameplay/DockFootprintMatch.cs i Tests/EditMode/B1505Tests.cs wraz z .meta. W katalogu raportu są też STATUS.md, proba/proba.csproj, oba źródła próby i logi. [Budżety GIS](gis.log) przez wgpy.cmd, 77 passed w 163,43 s. Komenda w STATUS.md.

Unity **UNVERIFIED** zgodnie z D107. Bez zmian UI, scen, profilu i bez visual-qa. Lider przy odbiorze fali uruchamia EditMode z Game.Tests.EditMode.B1505Tests.
