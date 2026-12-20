# K-02 · codex-audyt-k02-sprzatanie-s25 · 20.12.2026

Przeniesiono 2838 plików C# oraz 2838 odpowiadających im .meta. Git potwierdził 5676 zmian R100 w 020072849f. Pełny wykaz i powody zawiera archive/gameplay-s25/INDEX.md. Zmieniono też STATUS.md, docs/owner/AGENT-RULES.md i dodano docs/adr/1070-gameplay-k02.md oraz dowody w katalogu zadania.

| Zakres | Pliki C# przed | Po | Wiersze przed | Po |
|---|---:|---:|---:|---:|
| Gameplay rekursywnie | 1613 | 194 | 165696 | 16402 |
| Tests | 2010 | 591 | 239956 | 75045 |
| Cały _Project | 4078 | 1240 | 488733 | 174528 |

Wiersze fizyczne według splitlines, z komentarzami i pustymi liniami. EditMode 1831 → 415, PlayMode 179 → 176 plików. To liczby źródeł testowych.

## Metoda i dowody

Main b36e8c90 i baza 5999999399 miały identyczne drzewo game 0cf07d01c03131bd4ce0eaa39a53cf64b094c07e. audit_gameplay.py z ROOT ustawionym na cwd wykazał 76 sierot na 1582 pliki bez podkatalogów (audit.txt). Wyszukiwanie słów myli typy zagnieżdżone o wspólnych nazwach, np. Action i Result. Nie odtworzono szacunku 1326.

Program.cs generuje graph.txt na źródłach sprzed przenosin (argument graph). plan.py sprawdza GUID w .unity, .prefab i .asset oraz domyka graf symboli. Lista core.txt podaje dla każdego pliku jeden powód zachowania. 55 plików należy do rdzenia gry, 139 dodatkowych zachowano dla testów mieszanych i ich zależności. Użycie samych enumów CargoFit traktowano jako dane. Wywołania metody wykrywa Roslyn (FITCALL). Analiza statyczna nie gwarantuje wykrycia odwołań konstruowanych w czasie działania.

## Weryfikacja

Polecenie dotnet run --project artifacts/codex-audyt-k02-sprzatanie-s25 kompiluje wszystkie źródła razem w C# 9 z lokalnymi bibliotekami referencyjnymi Unity i cache pakietów, bez uruchamiania edytora. before.txt zawiera 54 błędy w pięciu archiwizowanych plikach testów. after.txt potwierdza 0 błędów. Kompilacja zbiorcza nie weryfikuje granic asmdef. pytest.txt potwierdza 77 zaliczonych testów z test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py.

Bez Unity, visual-qa, EditMode/PlayMode, build_world, push i scalania. Lider przed integracją powinien sprawdzić zmiany od b36e8c90 i ewentualne nowe odwołania do archiwizowanych klas poleceniem git diff b36e8c90 main -- game/Assets, a po integracji wykonać zbiorczy odbiór D107.
