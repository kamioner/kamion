# K-02 · ponowna kontrola main 1f5707047a · 20.12.2026

Pierwsza archiwizacja była już na main. Commit da589a6042 przeniósł przez git mv BrassHarnessPeak, BrassMetronomeCustody, BrassMidnightLedger i testy EditMode B10906, B10913, B10915 wraz z .meta (12 R100). Archiwum zawiera teraz 1422 klasy/pliki Gameplay i 1422 pliki testowe. Sprawdzono zgodność INDEX.md z dyskiem i 2844 unikalne GUID-y bez trafień w .unity, .prefab i .asset pod game/Assets.

| Zakres | Pliki C# przed → po | LOC fizyczne przed → po |
|---|---:|---:|
| Gameplay rekursywnie | 197 → 194 | 16643 → 16402 |
| Tests | 594 → 591 | 75353 → 75045 |
| _Project | 1246 → 1240 | 175077 → 174528 |

audit-current.txt wskazuje 59 potencjalnych sierot w samym katalogu Gameplay. Graf Roslyn current/graph.txt i plan.py zachowują 55 plików gry i 139 zależności testów mieszanych. Pełna [lista rdzenia z uzasadnieniami](core.txt) nie zmieniła się. W trzech przeniesionych testach CargoFit służy wyłącznie jako dane. Analiza statyczna może pominąć dynamiczne odwołania.

current/build.txt i current/after.txt potwierdzają 0 błędów przed i po. Użyto dotnet run --project artifacts/codex-audyt-k02-sprzatanie-s25 z bibliotekami Unity i cache pakietów, bez stubów i kontroli granic asmdef. current/pytest.txt potwierdza 77 zaliczonych testów z czterech zestawów budżetowych. Bez Unity, visual-qa, build_world i testów Unity.

Zaktualizowano archive/gameplay-s25/INDEX.md, STATUS.md, dowody oraz odsyłacz w docs/owner/AGENT-RULES.md. Reguła planowania już obowiązuje. ADR K-02 przeniesiono z kolidującego 1070 na 1071. Lider przed integracją sprawdza nowe zmiany poleceniem git diff 1f5707047a main -- game/Assets docs/adr i uwzględnia K-02 w zbiorczym odbiorze D107.

## Historyczny raport pierwszej archiwizacji

### K-02 · codex-audyt-k02-sprzatanie-s25 · 20.12.2026

Przeniesiono 2838 plików C# oraz 2838 odpowiadających im .meta. Git potwierdził 5676 zmian R100 w 020072849f. Pełny wykaz i powody zawiera archive/gameplay-s25/INDEX.md. Zmieniono też STATUS.md, docs/owner/AGENT-RULES.md i dodano docs/adr/1071-gameplay-k02.md oraz dowody w katalogu zadania.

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
