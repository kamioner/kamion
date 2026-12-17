# B-1805 — kontrola mycia skrzyni

Gałąź codex-g42-b1805-s25, baza 36f0a0379. Brak BACKLOG-S37.md w bazie, zakres według karty. Wynik offline PASS.

## Odtworzenie

`dotnet run --project artifacts/codex-g42-b1805-s25/proba`

SDK 10.0.404. proba/proba.csproj kopiuje CargoFit.cs i BulkWashGate.cs do obj przed kompilacją. proba/Program.cs uruchamia asercje. Brak atrap silnika i zależności Unity. Model bazowy to samo CargoFit.Check, które ocenia wyposażenie i nie rozstrzyga mycia.

Dane scenariuszy WORKING_VALUE. [przed.log](przed.log) i [po.log](po.log) mają te same wejścia i wyniki CargoFit w tej samej kolejności. Porównanie bez dodatkowej kolumny nie wykazało różnic.

| Przed | Po | Liczba prób |
|---|---|---:|
| Unknown | Unknown | 1 |
| Incompatible | Incompatible | 1 |
| Compatible | Required | 5 |
| Compatible | NotRequired | 1 |
| Compatible | MissingRule | 2 |
| Compatible | Washed | 2 |
| Compatible | InvalidInput | 3 |

15/15 zgodnych. A→B wymaga mycia, B→A nie wymaga. A→C oraz a→B bez reguły. Dla rozładunku w 10 s i kontroli w 20 s zalicza się 11 s. Wykluczone 9, 10, 20 i 21 s. Przyjęto ścisłe „po” i wyłączony koniec przedziału. Porównania bez arytmetyki działają też przy long.MaxValue. Dodatkowe asercje obejmują historię w różnej kolejności, zachowanie wejścia, konflikt reguł i pierwszeństwo deklaracji.

Założenia integracyjne. Historia dotyczy jednej skrzyni, pusta oznacza brak mycia. Null kolekcji, ujemne czasy, kontrola przed rozładunkiem, puste ID lub powtórzona para w dowolnym miejscu tabeli unieważniają dane. Jeden wynik dla obu widoków, bez podłączenia UI, scen i zapisu.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/BulkWashGate.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1805Tests.cs oraz .meta
- W katalogu zadania STATUS.md, WYNIKI.md, proba/Program.cs, proba/proba.csproj, przed.log, po.log i gis.log.

`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

[gis.log](gis.log) — 77 zaliczonych w 85,64 s. GUID unikalne w śledzonych plikach game. Unity UNVERIFIED (D107). Bez visual-qa i buildu. Lider uruchamia B1805Tests w zbiorczym EditMode.
