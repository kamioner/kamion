# codex-podlasie-produkty14-s25 — 17.12.2026

Usunięto 39 z 39 worktree i gałęzi z list.csv, list2.csv oraz list3.csv (22 C, 9 D, 8 E). Każdy po exit=0, merge-base, kontroli rewizji, czystego statusu, kopii i planu rmwt. Po operacji potwierdzono brak tych gałęzi i worktree, 39 junctionów i zgodność manifestów z kopiami w katalogu raportu. Prune wykonano po pierwszej i drugiej partii.
Końcowy prune pominięty ze względu na obcy wpis Removing worktrees/codex-disk-cleanup34-s25: gitdir file points to non-existent location.

F:\kamion-archiwum\produkty-podlasie zawiera dla tej rundy 12 158 plików produktów i dowodów, 49 676 916 890 B bez manifestów. Zweryfikowano rozmiary i SHA-256, nagłówki i długości GLB (3770 GLB świata), 30 plików KRTG. 29 paczek ze światem i trasą. 10 bez świata. Instrukcja i wyjątki w docs/produkty-podlasie-s25.md.

| Kafel | Dysk | Bajty produktów | Zwolnione GB* | SHA OK | GLB świata |
|---|---|---:|---:|---|---:|
| podlaskie-061-108 | C | 3680 | 5.914 | tak | 0 |
| podlaskie-061-109 | C | 1670594713 | 7.694 | tak | 130 |
| podlaskie-062-108 | C | 1529328516 | 7.505 | tak | 130 |
| podlaskie-063-107 | C | 4481 | 5.551 | tak | 0 |
| podlaskie-067-108 | C | 3382 | 5.915 | tak | 0 |
| podlaskie-067-109 | C | 4808 | 5.902 | tak | 0 |
| podlaskie-088-139 | C | 5275 | 5.901 | tak | 0 |
| podlaskie-089-138 | C | 1768153110 | 7.156 | tak | 130 |
| podlaskie-088-146 | E | 3874 | 5.348 | tak | 0 |
| podlaskie-061-110 | C | 1466514109 | 7.375 | tak | 130 |
| podlaskie-062-107 | C | 1295683418 | 2.515 | tak | 130 |
| podlaskie-063-105 | C | 1488331100 | 3.647 | tak | 130 |
| podlaskie-063-106 | C | 1572301244 | 5.715 | tak | 130 |
| podlaskie-064-104 | C | 2574156177 | 6.368 | tak | 130 |
| podlaskie-064-105 | C | 1568253186 | 3.841 | tak | 130 |
| podlaskie-065-104 | C | 1830123390 | 4.902 | tak | 130 |
| podlaskie-087-140 | C | 1663587885 | 4.031 | tak | 130 |
| podlaskie-088-140 | C | 1645362540 | 3.201 | tak | 130 |
| podlaskie-088-147 | C | 3802 | 3.233 | tak | 0 |
| podlaskie-089-139 | C | 1786334595 | 3.921 | tak | 130 |
| podlaskie-086-142 | D | 1756910914 | 8.154 | tak | 130 |
| podlaskie-086-143 | D | 1794213741 | 7.797 | tak | 130 |
| podlaskie-086-144 | D | 1787145788 | 7.783 | tak | 130 |
| podlaskie-087-141 | D | 2068814979 | 8.067 | tak | 130 |
| podlaskie-087-142 | D | 1445405710 | 8.034 | tak | 130 |
| podlaskie-089-149 | E | 3746 | 5.895 | tak | 0 |
| podlaskie-060-111 | C | 1564457057 | 7.58 | tak | 130 |
| podlaskie-089-147 | C | 2221708352 | 9.544 | tak | 130 |
| podlaskie-099-144 | C | 2856 | 5.922 | tak | 0 |
| podlaskie-095-138 | D | 1636611529 | 7.646 | tak | 130 |
| podlaskie-096-139 | D | 1548584854 | 7.557 | tak | 130 |
| podlaskie-097-140 | D | 1610774040 | 7.619 | tak | 130 |
| podlaskie-097-142 | D | 556158636 | 6.939 | tak | 0 |
| podlaskie-086-145 | E | 1669914497 | 7.678 | tak | 130 |
| podlaskie-087-145 | E | 1800189242 | 7.808 | tak | 130 |
| podlaskie-089-148 | E | 1445443089 | -2.709 | tak | 130 |
| podlaskie-094-138 | E | 1635274538 | 5.94 | tak | 130 |
| podlaskie-096-138 | E | 1672943132 | 7.642 | tak | 130 |
| podlaskie-096-140 | E | 1603606905 | 15.409 | tak | 130 |

* Suma zmian wolnego miejsca w trakcie rmwt wyniosła +245,939 GB. Równoległe zapisy i usuwanie danych wpływają na pomiar, także na ujemny wynik 089-148. Dokładnej liczby zwolnionych bloków nie ustalono. GB = 10⁹ B.

| Dysk | Wolne GB przed | Wolne GB po |
|---|---:|---:|
| C | 149.55 | 61.84 |
| D | 141.047 | 158.82 |
| E | 140.072 | 70.538 |
| F | 4272.205 | 4222.485 |

77 testów przeszło (tests.txt). Cache Library i Temp wyłącznie w main, dwóch chronionych agentach, win-build i build12-s25. Usunięto 0 dodatkowych cache. Bez zmian gry, importu, Unity i visual-qa. Nie sprawdzono przejazdu ani wyglądu.

Zmiany w STATUS.md, docs/produkty-podlasie-s25.md i katalogu raportu (listy, skrypty kopii, pomiary, testy, raport). Plany rmwt i kopie manifestów w centralnym katalogu raportu. Lider powinien uruchomić kolejną rundę dla 17 późniejszych kandydatów z next.txt po ponownej kontroli statusu i scalenia. Odbiór zacząć od sprawdzenia manifestów według dokumentacji.
