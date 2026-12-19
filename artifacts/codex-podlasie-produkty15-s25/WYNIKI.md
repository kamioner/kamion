# codex-podlasie-produkty15-s25 — 17.12.2026

Usunięto 13 worktree i gałęzi (9 C, 4 D). Suma zmian wolnego miejsca w oknach rmwt wynosi 88.035 GB. Pomiar obejmuje równoległą pracę. Na F zapisano 15 004 920 217 B bez manifestów. 13 junctionów i paczek sprawdzono ponownie. 1300 GLB świata, 10 dodatkowych modeli, 11 KRTG. SHA OK oznacza zgodność z aktualnym manifestem.

| Kafel | Dysk | Bajty produktów | Zwolnione GB | SHA | GLB świata |
|---|---|---:|---:|---|---:|
| podlaskie-071-100 | C | 1589252443 | 7,632 | OK | 130 |
| podlaskie-073-100 | C | 1639446746 | 7,659 | OK | 130 |
| podlaskie-073-101 | C | 1255293754 | 7,757 | OK | 130 |
| podlaskie-080-084 | C | 1577356734 | 7,631 | OK | 130 |
| podlaskie-082-081 | C | 1471544775 | 7,501 | OK | 130 |
| podlaskie-071-083 | D | 5170 | 5,308 | OK | 0 |
| podlaskie-081-083 | D | 1554301238 | 7,559 | OK | 130 |
| podlaskie-082-082 | C | 1177611065 | 7,658 | OK | 130 |
| podlaskie-085-080 | C | 1504978743 | 7,564 | OK | 130 |
| podlaskie-086-080 | C | 1775184393 | 6,251 | OK | 130 |
| podlaskie-087-079 | C | 1459937842 | 4,275 | OK | 130 |
| podlaskie-094-067 | D | 2335 | 5,934 | OK | 0 |
| podlaskie-096-069 | D | 4979 | 5,305 | OK | 0 |

087-079 — podczas usuwania worktree utraciłem lokalną kopię KRTG poza stage. Odtworzyłem 754 B z rewizji bbf3b2b58b przez build_route_graph.py, dwa eksporty zgodne, wersja 2, 10 węzłów i 8 krawędzi jak w logu autora. SHA oryginału UNVERIFIED. Poprawiłem copy.py o lokalne dowody i zatrzymanie przy braku trasy świata. Lider powinien sprawdzić trasę i szwy przed aktywacją. Trzy paczki bez GLB zawierają tylko dowody.

Wolne GB przed i po pomiarze całej rundy (before.csv, after.csv). C 60,001 → 102,043. D 56,571 → 59,433. E 45,727 → 12,440. Pilnie sprawdzić E.

25 pozycji list.csv zarezerwowało produkty16, pozostawiono temu zadaniu. Brak innych wolnych kandydatów przy kontroli końcowej. Prune wykonano po zniknięciu obcego wpisu z dry-run. Cache SSD tylko main, win-build i chronieni agenci, usunięto 0. Bez Unity, visual-qa i oceny przejazdu. Testy budżetowe 77/77.

Zmiany w STATUS.md, docs/produkty-podlasie-s25.md i katalogu raportu. Dowody w mine.csv, second.csv, removed.csv, audit.csv, tests.txt, rebuild.txt i kopiach manifestów w centralnym katalogu raportu. Odbiór według docs/produkty-podlasie-s25.md.
