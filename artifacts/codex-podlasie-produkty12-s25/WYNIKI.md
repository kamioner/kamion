# codex-podlasie-produkty12-s25 — 17.12.2026

Stan początkowy 14 scalonych kafli z exit=0 oraz 6 dodatkowych z pierwszej ponownej kontroli. Po operacji 0 z tych 20 worktree i gałęzi. Usunięto 1 na C, 10 na D i 9 na E po rmwt -DryRun, ponownej kontroli statusu, SHA rewizji i merge-base. Wykonano git worktree prune.

Na F zachowano 5 379 plików, 23 080 256 687 B bez manifestów. Porównano rozmiary i SHA-256 źródeł i kopii. Sprawdzono nagłówki glTF 2 i długości GLB, w tym 2 340 GLB świata, oraz 18 tras KRTG. Po usunięciu sprawdzono 20 junctionów i zgodność manifestów z lokalnymi kopiami. Magazyn F:\kamion-archiwum\produkty-podlasie. Odbiór opisuje docs/produkty-podlasie-s25.md.

| Kafel | Dysk | Bajty produktów | Zwolnione GB* | SHA OK | GLB świata |
|---|---|---:|---:|---|---:|
| podlaskie-107-070 | C | 517060096 | 6.406 | tak | 0 |
| podlaskie-063-097 | D | 1314261207 | 7.277 | tak | 130 |
| podlaskie-073-087 | D | 1163839854 | 7.127 | tak | 130 |
| podlaskie-076-087 | D | 1156939635 | 7.12 | tak | 130 |
| podlaskie-077-087 | D | 1140212119 | 7.103 | tak | 130 |
| podlaskie-087-058 | D | 1403650114 | 7.362 | tak | 130 |
| podlaskie-089-058 | D | 1217007467 | 6.583 | tak | 130 |
| podlaskie-089-152 | D | 1321470918 | 4.499 | tak | 130 |
| podlaskie-091-058 | D | 1159490662 | 4.304 | tak | 130 |
| podlaskie-092-135 | D | 1819 | 3.922 | tak | 0 |
| podlaskie-097-127 | D | 1272955346 | 4.323 | tak | 130 |
| podlaskie-076-127 | E | 1330524859 | 7.212 | tak | 130 |
| podlaskie-088-058 | E | 1192098236 | 6.977 | tak | 130 |
| podlaskie-090-058 | E | 1144166210 | 2.955 | tak | 130 |
| podlaskie-097-126 | E | 1259470965 | 7.219 | tak | 130 |
| podlaskie-097-128 | E | 1404722719 | 3.582 | tak | 130 |
| podlaskie-074-087 | E | 1264878451 | 5.693 | tak | 130 |
| podlaskie-075-087 | E | 1226965693 | 5.502 | tak | 130 |
| podlaskie-077-086 | E | 1085269795 | 5.332 | tak | 130 |
| podlaskie-078-086 | E | 1505270522 | 4.135 | tak | 130 |

* Zmiana wolnego miejsca od początku do końca poszczególnych wywołań rmwt, łącznie +114,633 GB. GB = 10⁹ B. Równoległe zadania wpływają na pomiar, więc nie można przypisać całej zmiany wyłącznie temu zadaniu.

| Dysk | Przed B | Po B |
|---|---:|---:|
| C | 225080299520 | 152455008256 |
| D | 131343605760 | 107095576576 |
| E | 102161960960 | 132056133632 |
| F | 4328804601856 | 4305705725952 |

089-152 zawiera 10 nieśledzonych JSON generated, ponownie sprawdzonych przed usunięciem. 088-058 ma KRTG z Nav. 092-135 zawiera tylko WYNIKI autora, 107-070 wejścia i teren. Oba bez świata. Nie wykonano importu, build_world ani visual-qa i PNG. Prace magazynowe nie zmieniały gry. Cztery wskazane zestawy pytest przez wgpy.cmd, 77 passed w 137,03 s.

Automatyczna kontrola odrzuciła rekurencyjne usunięcie game/Library w codex-odbior-g51-g53-s25 (34 014 plików, 2 676 382 500 B). Brak Temp do usunięcia. cleanup-disk.ps1 usuwałby cały scalony worktree, więc pozostał nietknięty.

Dowody w katalogu raportu obejmują kopie manifestów podlaskie-*.json, plany *.plan, removed.csv, before.csv, after.csv, cache.csv i tests.txt. Lider powinien rozstrzygnąć ADR 0673 i zlecić kolejną rundę dla 19 późniejszych dostaw z next.txt po odświeżeniu statusów i sprawdzeniu scalenia. Lista z 13:44 nie jest zgodą na usunięcie.
