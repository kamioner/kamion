# Podlasie · runda 21 · 18.12.2026

Usunięto 22 worktree i 22 scalone gałęzie z exit=0. Ostatni nabór o 04:30 czasu lokalnego. 18 nowych archiwów i 4 istniejące, w tym uzupełnienie 057-114. Razem 24983206806 B, 5304 plików. 16 paczek z trasami i 130 GLB świata każda. Pozostałe 6 zawiera dowody bez świata.

| Kafel | Dysk | Bajty produktów | GLB świata | Zmiana wolnego miejsca w GB | SHA-256 |
|---|---|---:|---:|---:|---|
| podlaskie-057-111 | C | 7004 | 0 | 6.016 | OK |
| podlaskie-072-080 | C | 576530 | 0 | 6.508 | OK |
| podlaskie-073-079 | C | 1929484523 | 130 | 8.030 | OK |
| podlaskie-102-151 | C | 1586828476 | 130 | 7.689 | OK |
| podlaskie-105-153 | C | 3445 | 0 | 6.009 | OK |
| podlaskie-114-078 | C | 1313217848 | 130 | 7.422 | OK |
| podlaskie-114-079 | C | 1771773498 | 130 | 7.863 | OK |
| podlaskie-116-077 | C | 1320359145 | 130 | 7.422 | OK |
| podlaskie-058-113 | D | 1261494092 | 130 | 6.008 | OK |
| podlaskie-104-152 | D | 1797058469 | 130 | 7.889 | OK |
| podlaskie-059-113 | E | 5467 | 0 | 5.601 | OK |
| podlaskie-085-141 | C | 1169741496 | 130 | 5.900 | OK |
| podlaskie-088-148 | C | 1465373309 | 130 | 6.009 | OK |
| podlaskie-090-148 | C | 1773217946 | 130 | 7.892 | OK |
| podlaskie-091-151 | C | 1503534350 | 130 | 8.109 | OK |
| podlaskie-061-114 | E | 1828 | 0 | 5.997 | OK |
| podlaskie-072-081 | E | 1866346759 | 130 | 7.958 | OK |
| podlaskie-115-080 | C | 1761958199 | 130 | 7.890 | OK |
| podlaskie-057-114 | D | 1198009270 | 130 | 4.296 | OK |
| podlaskie-072-121 | D | 1513772355 | 130 | 3.697 | OK |
| podlaskie-072-082 | E | 1750438805 | 130 | -25.769 | OK |
| podlaskie-088-151 | E | 3992 | 0 | 1.394 | OK |

Suma zmian podczas rmwt wynosi 109.831 GB. To pomiary wolnego miejsca tuż przed i po każdej operacji. Równoległe zapisy wpływają na wynik, zwłaszcza dla 072-082. Dokładna liczba fizycznie zwolnionych bajtów pozostaje UNVERIFIED.

| Dysk | GB przed | GB po |
|---|---:|---:|
| C | 378.410 | 194.129 |
| D | 129.732 | 131.916 |
| E | 125.488 | 84.731 |

## Kontrole i przekazanie

W katalogu raportu są kopie manifestów, initial.csv, second.csv, list.csv, plany DryRun, verified.txt, batch.txt, third.txt, removed.txt i pomiary dysków. Potwierdzono SHA-256, rozmiary, glTF 2 i długości GLB, sygnatury KRTG oraz junctiony. Uzupełnienie 057-114 obejmuje 121 409 536 B wliczonych do tabeli. Manifesty oryginalne pozostawiono na F. Git nie wykazuje żadnej z 22 gałęzi. Podczas kontroli prune Git zgłosił również martwy wpis codex-g66-b4201-s25. W końcowym spisie wpisu nie było.

W zakończonych zadaniach objętych kontrolą na C i D znaleziono 0 katalogów game/Library i game/Temp. Bez zmian projektu gry. Testy budget_0221, typology_0238, world_v31 i hero_bridge przeszły, 77/77 w tests.txt. Bez Unity, importu, visual-qa i PNG przed/po. Archiwizacja nie zmienia obrazu gry.

Zmiany w STATUS.md i docs/produkty-podlasie-s25.md. Lider powinien sprawdzić nowsze scalenia i ponownie zmierzyć wolne miejsce, następnie ocenić ograniczenia autorów przed importem według dokumentacji magazynu. Nie importować sześciu paczek bez świata.
