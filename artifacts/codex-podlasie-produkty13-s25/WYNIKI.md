# codex-podlasie-produkty13-s25 — 17.12.2026

Usunięto 35 z 35 zakwalifikowanych worktree i gałęzi (C 11, D 14, E 10). Początkowo 19, potem 15 i 1. Sprawdzono exit=0, merge-base, HEAD, zmiany śledzone, plan rmwt i kopię przed usunięciem. Wykonano git worktree prune. Po usunięciu potwierdzono brak gałęzi i aliasów oraz 35 junctionów z manifestami zgodnymi z SHA-256 w removed.csv.

F:\kamion-archiwum\produkty-podlasie zawiera w tej rundzie 14 254 pliki produktów i dowodów, 31 890 442 076 B bez manifestów. Porównano rozmiary i SHA-256, nagłówki glTF 2 i długości GLB. 30 światów po 130 GLB, razem 3900 i 30 tras KRTG. Suma zmian wolnego miejsca w oknach rmwt wynosi 221 104 623 616 B. Wpływ innych zadań uniemożliwia przypisanie całej zmiany do usuwanych plików. GB oznacza 10^9 B.

| Kafel | Dysk | Bajty produktów | Zwolnione GB (zmiana podczas rmwt) | SHA OK | GLB świata |
|---|---|---:|---:|---|---:|
| podlaskie-067-093 | C | 1234583269 | 7.926 | tak | 130 |
| podlaskie-068-091 | C | 1055049855 | 7.498 | tak | 130 |
| podlaskie-068-092 | C | 1032484132 | 7.685 | tak | 130 |
| podlaskie-068-093 | C | 2134 | 5.884 | tak | 0 |
| podlaskie-069-091 | C | 944490979 | 6.989 | tak | 130 |
| podlaskie-105-073 | C | 1045119208 | 3.45 | tak | 130 |
| podlaskie-105-074 | C | 3233 | 2.169 | tak | 0 |
| podlaskie-106-072 | C | 520262092 | 3.66 | tak | 130 |
| podlaskie-106-073 | C | 2659 | 2.917 | tak | 0 |
| podlaskie-107-071 | C | 645383976 | 3.651 | tak | 130 |
| podlaskie-107-072 | C | 590352903 | 3.948 | tak | 130 |
| podlaskie-063-096 | D | 756234255 | 7.303 | tak | 130 |
| podlaskie-065-096 | D | 811995102 | 7.43 | tak | 130 |
| podlaskie-064-096 | E | 628752790 | 7.241 | tak | 130 |
| podlaskie-066-096 | E | 649376230 | 7.194 | tak | 130 |
| podlaskie-067-094 | E | 1065601048 | 1.643 | tak | 130 |
| podlaskie-067-095 | E | 1069909586 | 0.501 | tak | 130 |
| podlaskie-067-106 | E | 3112 | 1.699 | tak | 0 |
| podlaskie-092-134 | E | 1065514265 | 7.605 | tak | 130 |
| podlaskie-065-102 | D | 979210775 | 7.546 | tak | 130 |
| podlaskie-065-103 | D | 1184746883 | 7.861 | tak | 130 |
| podlaskie-066-103 | D | 1275184025 | 7.844 | tak | 130 |
| podlaskie-066-104 | D | 1235157181 | 7.916 | tak | 130 |
| podlaskie-066-105 | D | 1052307680 | 7.677 | tak | 130 |
| podlaskie-067-105 | D | 808912218 | 7.223 | tak | 130 |
| podlaskie-095-134 | D | 2478281678 | 9.571 | tak | 130 |
| podlaskie-096-129 | D | 500131019 | 7.042 | tak | 0 |
| podlaskie-096-130 | D | 1927783968 | 8.639 | tak | 130 |
| podlaskie-096-131 | D | 1064207144 | 7.607 | tak | 130 |
| podlaskie-096-132 | D | 1043327863 | 7.594 | tak | 130 |
| podlaskie-096-133 | D | 971419643 | 7.53 | tak | 130 |
| podlaskie-066-095 | E | 1058639661 | 7.698 | tak | 130 |
| podlaskie-093-134 | E | 1153460868 | 7.689 | tak | 130 |
| podlaskie-095-133 | E | 1007217039 | 7.566 | tak | 130 |
| podlaskie-067-107 | E | 1035333603 | 7.709 | tak | 130 |

## SSD i wolne miejsce

W zakończonym codex-odbior-g51-g53-s25 pierwszy spis Library wykazał 34 014 plików (13 031 meta), 2 676 382 500 B. Przed przeniesieniem stan zmienił się z nieustalonej przyczyny. Wszystkie obecne wtedy 27 809 plików (12 827 meta), 1 495 794 047 B przeniesiono na F zgodnie z cache.txt. Liczba i bajty po przeniesieniu zgodne. Brak Temp do usunięcia.

| Dysk | Wolne przed (B) | Wolne po (B) |
|---|---:|---:|
| C | 152407748608 | 159723487232 |
| D | 105394151424 | 189713137664 |
| E | 117079584768 | 150009683968 |
| F | 4305705725952 | 4272205471744 |

## Odbiór

Zmieniono STATUS.md, docs/produkty-podlasie-s25.md i raport z CSV oraz logami w katalogu zadania. Kopie manifestów i plany rmwt obok raportu. Cztery wskazane zestawy GIS przez wgpy.cmd, 77 passed w 120,42 s. Bez zmian gry, importu, Unity, build_world, visual-qa i PNG. Nie oceniano grywalności.

Lider powinien zastosować docs/produkty-podlasie-s25.md i wznowić 096-129 oraz cztery kafle z samymi dowodami (GLB 0). Sprawdzić nowe scalenia i statusy przed kolejną rundą. Przy ostatniej kontroli 087-140 bez statusu i 088-140 started pominięto.
