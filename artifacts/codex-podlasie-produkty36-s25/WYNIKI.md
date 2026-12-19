# Podlasie · runda 36 · 19.12.2026

Jedyny scalony kafel z worktree miał exit=1. Ostatni błąd cli.log wskazuje na limit wydatków workspace. Kontrola po testach potwierdziła tę samą listę scalonych kafli.

| Kafel | SSD | Skopiowane bajty produktów | Zwolnione GB | SHA OK |
|---|---|---:|---:|---|
| tile-podlaskie-117-079-r3-s25 | E | 0 | 0 | nie sprawdzano |

Brak nowej dostawy na F. Nie mierzono wielkości źródła. Bez zmian junctionów, worktree i gałęzi kafli. Na 105 wpisów Git na SSD 92 miały status zakończony (71 exit=0, 21 exit=1). W zakończonych Library i Temp 0 → 0. Katalogi znaleziono tylko w main, dwóch chronionych agentach, win-build i build12-s25. Nic nie usunięto.

| Wolne GB dziesiętne | Przed | Po |
|---|---:|---:|
| C | 422,021 | 419,971 |
| D | 61,574 | 61,574 |
| E | 38,006 | 38,006 |

Pomiary dotyczą całych woluminów. Zmienione pliki to STATUS.md, docs/produkty-podlasie-s25.md i ten raport z dowodami check.txt, cache.csv, before.csv, after.csv oraz tests.log. Cztery zestawy testów budżetowych 77/77. Bez Unity, build_world i visual-qa PNG, ponieważ nie było zmian świata ani importu.

Lider powinien sprawdzić limit workspace i wznowić 117-079 R3. Po exit=0 sprawdzić scalenie nowej rewizji, wykonać kopię na F i zweryfikować ją przed usunięciem worktree.
