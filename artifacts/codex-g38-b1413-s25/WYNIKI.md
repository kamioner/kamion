# B-1413 — załadunek po dostawie

Odbiór offline PASS. Gałąź codex-g38-b1413-s25 zaczynała się na febbc8e81. Porównanie z a2b6e13f4 nie wykazało zmian w BackhaulIndex.cs.

## Próba WORKING_VALUE

D → B, kolejność Z, X (blokada), A, z. Okna A, X, Z od 100 do 120, dla z brak. Czasy w sekundach symulacji.

| Przyjazd | Obsługa | Przed, Find | Po, Z i A | Czekanie |
|---|---|---|---|---|
| 90 | 20 | Z,A,z bez oceny czasu | 100–120 Fits | 10 |
| 90 | 21 | Z,A,z bez oceny czasu | 100–121 TooLate | 10 |

W obu próbach z ma MissingWindow i puste czasy. X pominięto, B → D zwraca 0 pozycji przed i po. Asercje potwierdzają kolejność Find, rozróżnienie wielkości liter i brak zmian okien oraz indeksu. Dodatkowo dla Z w oknie 86390–86405 obsługa 10 od 86395 kończy się o 86405 bez czekania, Fits.

## Odtworzenie z katalogu worktree

- `dotnet run --project artifacts/codex-g38-b1413-s25/proba` — [baza](przed.log) z 3cef99a37, [wynik](po.log) PASS.
- `dotnet build artifacts/codex-g38-b1413-s25/proba -p:CompileTests=true` — [kompilacja](build.log), 0 błędów i ostrzeżeń. Wymaga NUnit 3.14.0 w lokalnym cache NuGet. SDK 10.0.404 kopiuje rzeczywiste pliki do obj. Brak atrap silnika, zależności logiki to BackhaulIndex i biblioteka standardowa.
- `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` — 77 passed in 152.03s, exit 0.

## Pliki i ograniczenia

- game/Assets/_Project/Gameplay/BackhaulClosingWindow.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1413Tests.cs i .meta
- W katalogu raportu STATUS.md, WYNIKI.md, przed.log, po.log, build.log, proba/Program.cs i proba/proba.csproj.

Przyjęto jedno okno na ID, wspólny przyjazd i czas obsługi na wywołanie. Koniec równy zamknięciu jest dopuszczalny. Kolejny dzień wymaga ciągłych znaczników czasu. Wynik dostępny dla obu skórek, bez podpinania widoków, zmian profilu i scen. Unity i visual-qa UNVERIFIED zgodnie z D107. Lider uruchamia B1413Tests w zbiorczym odbiorze EditMode fali 38.
