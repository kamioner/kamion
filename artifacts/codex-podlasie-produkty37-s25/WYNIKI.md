# Podlasie 37 · 19.12.2026

Scalone worktree Podlasia 4 → 1. Trzy już zabezpieczone paczki na F przez istniejące junctiony C. Zweryfikowano 948 plików, 3 025 762 010 B, 391 GLB (glTF 2 i długość), 3 KRTG. Nowe kopie 0 B. Kontrola względem manifestów, wcześniejsze prywatne źródła usunęli autorzy. Bez dodatkowych generated poza Git.

| Kafel R3 | Dysk | Bajty produktów | Zwolnione GB | SHA OK |
|---|---|---:|---:|---|
| 117-079 | E | nie mierzono | 0 | pominięty, exit=1 |
| 108-063 | D | 989952357 | 6,183 | tak |
| 109-063 | D | 837433490 | 6,183 | tak |
| 115-121 | D | 1198376163 | 6,186 | tak |

D w czasie usuwania 67 744 272 384 → 86 296 195 072 B. Przyrost netto 18 551 922 688 B. Pomiary całych woluminów obejmują równoległe zapisy.

| Wolne GB | Początek | Koniec |
|---|---:|---:|
| C | 424,183 | 419,902 |
| D | 73,939 | 86,296 |
| E | 44,198 | 44,198 |
| F | 3671,008 | 3671,008 |

W 86 zakończonych worktree poza wyłączeniami Library i Temp 0 → 0. Testy budżetowe 77 zaliczonych. Bez Unity, visual-qa i PNG, ponieważ wykonano wyłącznie kontrolę magazynu i porządki dyskowe. Bez importu i zmian świata.

Zmieniono STATUS.md, docs/produkty-podlasie-s25.md i ten raport. Dowody w centralnym katalogu zadania obejmują tile-*.csv z SHA manifestów i rewizjami, plany i logi rmwt, verify.ps1, removed.csv, cache.csv, free.csv i tests.log.

Lider powinien wznowić 117-079 po wyjaśnieniu exit=1 oraz naprawić błąd GEOS w far_field dla 109-063 przed odbiorem. Pozostałe rewizje sprawdzić według instrukcji importu rundy 37.
