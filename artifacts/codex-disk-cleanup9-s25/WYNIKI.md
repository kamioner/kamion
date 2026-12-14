# Porządki C, D i E — codex-disk-cleanup9-s25

Stan na 2026-12-14 23:09:59 +01:00. Punkt odniesienia main 76530961b.

| Dysk | Przed (GiB) | Po (GiB) | Zmiana (GiB) |
|---|---:|---:|---:|
| C | 3,444 | 98,499 | 95,056 |
| D | 24,333 | 24,333 | 0,000 |
| E | 106,910 | 101,925 | -4,985 |

Usunięte pliki na C miały łącznie 32,271 GiB rozmiaru logicznego. Różnica wolnego miejsca obejmuje równoległe operacje innych procesów. Na D i E niczego nie usunięto.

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

Zakończone, zarejestrowane, poza historią main (11). Przed integracją sprawdzić kolejki i blokady.

- codex-g19-wizyty-s25
- codex-g20-bilans-s25
- codex-g20-dylatacja-s25
- codex-g20-horyzont-s25
- codex-g20-kierunek-s25
- codex-g20-komplet-s25
- codex-podlasie-prep3-s25
- codex-post12-integ3-s25
- codex-post12-integ4-s25
- tile-podlaskie-099-073-s25
- codex-g11-polskie-nazwy-s25

## Ograniczenia i decyzje

- W pierwszym odczycie wszystkie scalone worktree były chronione. Równolegle działał rmwt.ps1, a z rejestru zniknęły m.in. codex-disk-cleanup8-s25, codex-g19-uchwyty-s25, codex-traffic-04-s25 i codex-ui-projekt2-s25. Nowe codex-podlasie-karty3-s25 i codex-podlasie-odbior1-s25 miały blokadę Git. Po mojej stronie bez rmwt, kasowania gałęzi i zmian rejestru. Sprawdzono queue.txt, research-pending.txt oraz p i p2 z TEMP. Pominięto aktywne zlecenia i wykluczenia lidera.
- Lider powinien potwierdzić odbiór produktów przed usunięciem poniższych pozostałości na C. Nie potwierdzono kompletnych kopii stage, products lub prywatnego derived.
  - codex-regen-generatory-s25 — 17,032 GiB
  - odbior-bialystok-dojlidy-zabludowska-s25 — 5,786 GiB
  - odbior-bialystok-pieczurki-s25 — 2,921 GiB
  - tile-bialystok-dojlidy-stoczni-s25 — 6,144 GiB
- Na D i E największe dalsze oszczędności zależą od odbioru chronionych kafli i decyzji lidera. Cache uv poza repo pozostawiono. Bez zmian gry, uruchamiania Unity, visual-qa i testów GIS.
- Pomiar w toku.

## Pomiar przed sprzątaniem

Rozmiary logiczne, bez przechodzenia przez junctiony i dowiązania. Pomiar etapowy, katalogi mogły się zmieniać. Worktree mierzono przed ich czyszczeniem. Library wchodzi w rozmiar worktree. Pominięto artifacts dla build11-s25, build12-s25, record i codex-redo-runner-s25. Liczba błędów odczytu w skanie rozmiarów wyniosła 0.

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
| E: tile-podlaskie-070-089-s25 | 6,654 |
| E: tile-podlaskie-068-087-s25 | 6,269 |
| E: tile-podlaskie-069-088-s25 | 6,268 |
| E: tile-podlaskie-064-083-s25 | 6,249 |
| E: tile-podlaskie-093-064-s25 | 6,230 |
| E: tile-podlaskie-067-086-s25 | 6,185 |
| E: tile-podlaskie-065-084-s25 | 6,176 |
| E: codex-g11-polskie-nazwy-s25 | 4,609 |
| E: codex-g2-kalibracja-osi-s25 | 4,048 |

### artifacts — 30 największych

| Katalog | GiB |
|---|---:|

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
