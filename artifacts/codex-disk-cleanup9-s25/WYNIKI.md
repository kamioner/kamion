# Porządki C, D i E — codex-disk-cleanup9-s25

Stan na 2026-12-15 00:41:41 +01:00. Punkt odniesienia main 56d07bfd7.

| Dysk | Przed (GiB) | Po (GiB) | Zmiana (GiB) |
|---|---:|---:|---:|
| C | 3,444 | 112,413 | 108,970 |
| D | 24,333 | 24,333 | 0,000 |
| E | 106,910 | 97,210 | -9,701 |

Na C udokumentowano usunięcie co najmniej 96,849 GiB rozmiaru logicznego. Różnica wolnego miejsca obejmuje równoległe operacje innych procesów. Na D niczego nie usunięto. Na E usunięto 5,179 GiB.

## Usunięte osierocone katalogi na C

Bez rejestracji Git, gałęzi o tej nazwie, linków ani Data. Status exit=0. Razem 14,122 GiB.

- codex-g19-dach-s25 — 1,017 GiB (1091806365 B)
- codex-g19-kaluza-s25 — 1,844 GiB (1980213488 B)
- codex-g19-nazwa-s25 — 1,845 GiB (1981483602 B)
- codex-g19-palety-s25 — 1,844 GiB (1980212049 B)
- codex-g19-plan-s25 — 1,019 GiB (1093709768 B)
- codex-g19-presja-s25 — 1,846 GiB (1982380145 B)
- codex-g19-siec-s25 — 1,017 GiB (1092130003 B)
- codex-g19-tykocin-s25 — 1,844 GiB (1980219079 B)
- codex-petla-maczka-s25 — 1,846 GiB (1981632818 B)

- codex-testy-napraw-s25 — z 6 284 228 965 B pozostał otwarty log test-playmode-20261214-223617.log (3 483 507 B). Nie zamykano cudzego procesu.

## Usunięte scalone worktree

Po sprawdzeniu exit=0, kolejek, merge-base, zmian lokalnych i próbie rmwt.ps1 -DryRun. Gałęzie zachowane. Kopie nieśledzonych plików .meta z C zweryfikowano przez SHA-256 w artifacts/codex-disk-cleanup9-s25/meta. Rozmiary poniżej dotyczą chwili usuwania, już po wcześniejszym czyszczeniu cache.

- C — codex-g20-ponowienia-s25 — 5575082102 B
- C — codex-g20-okno-s25 — 5575017664 B
- C — codex-g20-odczyt-s25 — 5575083052 B
- C — codex-g20-komplet-s25 — 5566951538 B
- C — codex-g20-kierunek-s25 — 5570799359 B
- C — codex-g20-horyzont-s25 — 5562255908 B
- C — codex-g20-dylatacja-s25 — 5566940274 B
- C — codex-g20-bilans-s25 — 5570798059 B
- C — codex-g19-wizyty-s25 — 5507340352 B
- E — codex-podlasie-karty3-s25 — 5560990679 B

Przy poniższych katalogach rmwt.ps1 wyrejestrował worktree, lecz Git zgłosił za długą ścieżkę. Po ponownej weryfikacji usunięto osierocone pozostałości. Do sumy wliczono wyłącznie ich zmierzony rozmiar, bez plików usuniętych wcześniej przez Git.

- C — codex-g20-postep-s25 — 1982464414 B
- C — codex-g20-postoj-s25 — 1982467302 B
- C — codex-g20-przebieg-s25 — 1982466154 B
- C — codex-g20-rezerwacje-s25 — 1982474599 B
- C — codex-g20-wycena-s25 — 1982465601 B
- C — codex-g20-zabudowa-s25 — 1982466093 B
- C — codex-g20-hala-s25 — 1093842758 B

## Cache na C

Razem 18,149 GiB. Tylko nieśledzone katalogi po exit=0, bez linków. Cache Pythona sprawdzono w tests, tools, scripts i głównym .pytest_cache.

- codex-g19-uchwyty-s25 — 2266613616 B, 8 katalogów, w tym Library 2262266911 B
- codex-g19-wizyty-s25 — 2591837108 B, 8 katalogów, w tym Library 2587491516 B
- codex-g20-bilans-s25 — 2470772426 B, 8 katalogów, w tym Library 2466425791 B
- codex-g20-dylatacja-s25 — 2470252143 B, 8 katalogów, w tym Library 2465905298 B
- codex-g20-horyzont-s25 — 2470714882 B, 8 katalogów, w tym Library 2466368107 B
- codex-g20-kierunek-s25 — 2470442107 B, 8 katalogów, w tym Library 2466095332 B
- codex-g20-komplet-s25 — 2470333829 B, 8 katalogów, w tym Library 2465987124 B
- codex-podlasie-prep3-s25 — 4683154 B, 7 katalogów, w tym Library 0 B
- codex-traffic-04-s25 — 2266976621 B, 8 katalogów, w tym Library 2262629986 B
- codex-ui-projekt2-s25 — 4346705 B, 7 katalogów, w tym Library 0 B

## Gałęzie do przeglądu przez lidera

Zakończone, zarejestrowane, poza historią main (4). Przed integracją sprawdzić kolejki i blokady.

- codex-game-triage21-s25
- codex-post12-integ3-s25
- codex-post12-integ4-s25
- codex-g11-polskie-nazwy-s25

## Ograniczenia i decyzje

- Po usuwaniu wykonano git worktree prune przy pustym planie. Późniejsze git worktree prune -n wskazało chroniony tile-podlaskie-100-077-s25. Nie powtarzano operacji na rejestrze. Lider powinien sprawdzić dostępność katalogu przed kolejnym prune.

- W pierwszym odczycie wszystkie scalone worktree były chronione. Równolegle działał rmwt.ps1, a z rejestru zniknęły m.in. codex-disk-cleanup8-s25, codex-g19-uchwyty-s25, codex-traffic-04-s25 i codex-ui-projekt2-s25. Po ustąpieniu blokady i zakończeniu wznowionego zlecenia karty3 ponownie sprawdzono jego stan. Przy usuwaniu na E włączono obsługę długich ścieżek tylko dla tego procesu Git. Sprawdzono queue.txt, research-pending.txt oraz p i p2 z TEMP. Pominięto aktywne zlecenia i wykluczenia lidera.
- Zachowano scalone codex-podlasie-prep3-s25. Według jego WYNIKI.md jedyny cache do przekazania zawiera 19 277 267 938 B. Najpierw przekazać pakiety do stagingu.
- Lider powinien potwierdzić odbiór produktów przed usunięciem poniższych pozostałości na C. Nie potwierdzono kompletnych kopii stage, products lub prywatnego derived.
  - codex-regen-generatory-s25 — 17,032 GiB
  - odbior-bialystok-dojlidy-zabludowska-s25 — 5,786 GiB
  - odbior-bialystok-pieczurki-s25 — 2,921 GiB
  - tile-bialystok-dojlidy-stoczni-s25 — 6,144 GiB
- Na D i E największe dalsze oszczędności zależą od odbioru chronionych kafli i decyzji lidera. Cache uv poza repo pozostawiono. Bez zmian gry, uruchamiania Unity, visual-qa i testów GIS.
- W zmierzonych katalogach artifacts nie znaleziono cli-try*.log powyżej 50 MiB, więc nie powstały ZIP-y. D:\kamion-archive nie istnieje.

## Pomiar przed sprzątaniem

Rozmiary logiczne, bez przechodzenia przez junctiony i dowiązania. Pomiar etapowy, katalogi mogły się zmieniać. Ranking obejmuje katalogi obecne przy rozpoczęciu skanu, bez później utworzonych. Dane artifacts zebrano po pomiarze worktree. Library wchodzi w rozmiar worktree. Pominięto artifacts dla build11-s25, build12-s25, record i codex-redo-runner-s25. Liczba błędów odczytu w skanie rozmiarów wyniosła 0.
- D:\kamion-backup — 3,593 GiB

### C:\Users\matma\Documents\Claude\kamion\.claude\worktrees — do 30 największych

| Katalog | GiB |
|---|---:|
| C: win-build | 136,194 |
| C: codex-podlasie-prep3-s25 | 23,104 |
| C: codex-regen-generatory-s25 | 17,032 |
| C: tile-bialystok-dojlidy-gorne-s25 | 12,095 |
| C: agent-a492e5af856a32ed3 | 11,012 |
| C: tile-podlaskie-106-090-s25 | 8,914 |
| C: agent-a1e9a7a0a869fb425 | 7,901 |
| C: codex-g19-oferty-s25 | 7,590 |
| C: codex-g19-wizyty-s25 | 7,543 |
| C: codex-g20-bilans-s25 | 7,489 |
| C: codex-g20-dylatacja-s25 | 7,485 |
| C: codex-g19-uchwyty-s25 | 7,305 |
| C: codex-g20-horyzont-s25 | 7,290 |
| C: codex-testy-napraw-s25 | 7,290 |
| C: codex-traffic-04-s25 | 7,278 |
| C: codex-g20-kierunek-s25 | 7,255 |
| C: tile-podlaskie-105-093-s25 | 7,097 |
| C: tile-podlaskie-104-095-s25 | 6,664 |
| C: tile-podlaskie-106-093-s25 | 6,611 |
| C: tile-podlaskie-105-094-s25 | 6,608 |
| C: tile-podlaskie-105-095-s25 | 6,557 |
| C: tile-podlaskie-106-092-s25 | 6,552 |
| C: tile-podlaskie-105-090-s25 | 6,447 |
| C: tile-podlaskie-106-091-s25 | 6,432 |
| C: codex-swiat-runtime-s25 | 6,297 |
| C: tile-bialystok-dojlidy-stoczni-s25 | 6,144 |
| C: odbior-bialystok-dojlidy-zabludowska-s25 | 5,786 |
| C: codex-ui-projekt2-s25 | 5,195 |
| C: codex-g20-rezerwacje-s25 | 5,178 |
| C: codex-g20-komplet-s25 | 5,178 |

### D:\kamion-wt — do 30 największych

| Katalog | GiB |
|---|---:|
| D: tile-podlaskie-100-076-s25 | 7,814 |
| D: tile-podlaskie-069-087-s25 | 7,811 |
| D: tile-podlaskie-092-062-s25 | 7,087 |
| D: tile-podlaskie-102-080-s25 | 6,614 |
| D: tile-podlaskie-098-072-s25 | 6,542 |
| D: tile-podlaskie-097-069-s25 | 6,454 |
| D: tile-podlaskie-101-079-s25 | 6,439 |
| D: tile-podlaskie-101-077-s25 | 6,370 |
| D: tile-podlaskie-093-063-s25 | 6,354 |
| D: tile-podlaskie-099-073-s25 | 6,342 |
| D: tile-podlaskie-070-090-s25 | 6,309 |
| D: tile-podlaskie-068-086-s25 | 6,308 |
| D: tile-podlaskie-098-070-s25 | 6,302 |
| D: tile-podlaskie-101-083-s25 | 6,299 |
| D: tile-podlaskie-064-082-s25 | 6,292 |
| D: tile-podlaskie-094-066-s25 | 6,277 |
| D: tile-podlaskie-093-065-s25 | 6,265 |
| D: tile-podlaskie-099-075-s25 | 6,237 |
| D: tile-podlaskie-102-082-s25 | 6,226 |
| D: tile-podlaskie-067-085-s25 | 6,211 |
| D: tile-podlaskie-064-084-s25 | 6,153 |
| D: tile-podlaskie-069-089-s25 | 6,150 |
| D: tile-podlaskie-066-084-s25 | 6,103 |
| D: tile-podlaskie-096-068-s25 | 5,851 |
| D: tile-podlaskie-095-067-s25 | 5,636 |
| D: codex-build12-integ3-s25 | 4,984 |
| D: codex-post12-integ4-s25 | 4,432 |
| D: codex-post12-integ3-s25 | 4,425 |

### E:\kamion-wt — do 30 największych

| Katalog | GiB |
|---|---:|
| E: build12-s25 | 189,247 |
| E: tile-podlaskie-092-061-s25 | 8,124 |
| E: tile-podlaskie-066-085-s25 | 7,534 |
| E: tile-podlaskie-093-062-s25 | 7,460 |
| E: tile-podlaskie-098-069-s25 | 7,404 |
| E: tile-podlaskie-095-099-s25 | 6,720 |
| E: tile-podlaskie-070-089-s25 | 6,654 |
| E: tile-podlaskie-101-078-s25 | 6,368 |
| E: tile-podlaskie-096-067-s25 | 6,355 |
| E: tile-podlaskie-094-065-s25 | 6,341 |
| E: tile-podlaskie-095-066-s25 | 6,324 |
| E: tile-podlaskie-100-075-s25 | 6,302 |
| E: tile-podlaskie-068-087-s25 | 6,269 |
| E: tile-podlaskie-069-088-s25 | 6,268 |
| E: tile-podlaskie-064-083-s25 | 6,249 |
| E: tile-podlaskie-098-071-s25 | 6,249 |
| E: tile-podlaskie-099-074-s25 | 6,239 |
| E: tile-podlaskie-093-064-s25 | 6,230 |
| E: tile-podlaskie-100-077-s25 | 6,216 |
| E: tile-podlaskie-099-072-s25 | 6,202 |
| E: tile-podlaskie-067-086-s25 | 6,185 |
| E: tile-podlaskie-065-084-s25 | 6,176 |
| E: tile-podlaskie-097-068-s25 | 5,759 |
| E: codex-g11-polskie-nazwy-s25 | 4,609 |
| E: codex-g2-kalibracja-osi-s25 | 4,048 |

### artifacts — 30 największych

| Katalog | GiB |
|---|---:|
| C: produkty-podlasie | 28,635 |
| C: regen-wave-20-s25 | 13,526 |
| C: regen-wave-19-s25 | 12,926 |
| C: codex-podlasie-odbior1-s25 | 11,333 |
| C: codex-podlasie-prep2-s25 | 9,350 |
| C: codex-bialystok-produkty2-s25 | 9,300 |
| C: odbior-bialystok-dojlidy-kolonia-s25 | 8,478 |
| C: codex-slope2-w669-s25 | 5,430 |
| C: regen-wave-14-s24 | 3,913 |
| C: drive-feel-s24 | 3,247 |
| C: codex-podlasie-prep-s25 | 3,045 |
| C: codex-w19-seams-s25 | 2,606 |
| C: codex-gis-fix-s24 | 2,292 |
| C: patches2-s24 | 1,947 |
| C: codex-podlasie-popraw1-s25 | 1,774 |
| C: vqa-wave5 | 1,773 |
| C: fields4-s24 | 1,572 |
| C: budget-w7-s24 | 1,526 |
| C: fields-s24 | 1,382 |
| C: s8-north-s24 | 1,298 |
| C: banks-verges-s24 | 1,163 |
| C: tile-bialystok-pieczurki-s25 | 1,114 |
| C: plaza-barn-fix-s24 | 1,058 |
| C: regen-wave-15-s25 | 0,936 |
| C: vegetation-r3 | 0,904 |
| C: odbior-bialystok-bagnowka-s25 | 0,858 |
| C: impostor-rebake-s24 | 0,856 |
| C: klattow-s24 | 0,843 |
| C: odbior-bialystok-zawady-zachod-s25 | 0,830 |
| C: full-build-3-s24 | 0,811 |

### game/Library — do 30 największych niepustych

| Katalog | GiB |
|---|---:|
| E: build12-s25 | 46,146 |
| C: win-build | 17,538 |
| C: agent-a492e5af856a32ed3 | 2,681 |
| C: codex-g19-oferty-s25 | 2,411 |
| C: codex-g19-wizyty-s25 | 2,410 |
| C: codex-g20-bilans-s25 | 2,297 |
| C: codex-g20-dylatacja-s25 | 2,297 |
| C: codex-testy-napraw-s25 | 2,110 |
| C: codex-traffic-04-s25 | 2,107 |
| C: codex-g19-uchwyty-s25 | 2,107 |
| C: codex-g20-horyzont-s25 | 2,104 |
| E: codex-g2-kalibracja-osi-s25 | 2,072 |
| C: codex-g20-kierunek-s25 | 2,068 |
| C: codex-petla-maczka-s25 | 1,392 |
| C: codex-g19-nazwa-s25 | 1,392 |
| C: codex-g19-presja-s25 | 1,390 |
| C: codex-g19-tykocin-s25 | 1,390 |
| C: codex-g19-kaluza-s25 | 1,390 |
| C: codex-g19-palety-s25 | 1,390 |
| C: codex-g19-siec-s25 | 0,562 |
| C: codex-g19-plan-s25 | 0,562 |
| C: codex-g19-dach-s25 | 0,562 |
| C: agent-a1e9a7a0a869fb425 | 0,541 |
