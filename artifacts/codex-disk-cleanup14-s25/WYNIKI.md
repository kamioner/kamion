# Przegląd dysków 15.12.2026 • codex-disk-cleanup14-s25

## Wolne miejsce przed sprzątaniem

- C 86844645376 B
- D 41350537216 B
- E 78855757824 B

Na D oba niescalone post12-integ3 i post12-integ4 mają łącznie 9 510 545 446 B. Library, Temp, obj i cache Pythona zajmują w nich 0 B. Pozostałe katalogi z pierwszego pomiaru D podlegają ochronie.

## Usunięte worktree

- C • codex-disk-cleanup13-s25 • 5 637 023 526 B. Exit 0, przodek main, jedyny zmieniony STATUS.md skopiowany do STATUS13.md i zweryfikowany SHA256. Po DryRun wykonano rmwt.ps1 i git worktree prune. Gałąź zachowana.

## Pomiary katalogów

Bajty logiczne, bez junctionów i dowiązań. Kolejne próbki z pracującego repozytorium. Do drugiego pomiaru dodano cleanup13 z pierwszego. 28 niepełnych pomiarów worktree, oznaczonych ≥. Limit 15 s na katalog E w powtórnym pomiarze po usunięciu cache ui-12 (E.csv) i 90 s na pozostałe. Ranking według odczytanych bajtów. Znak ? oznacza brak pełnego pomiaru game/Library. D kamion-backup 3 858 118 441 B, kamion-archive nie znaleziono.

### Worktree • 30 największych

| Dysk i katalog | B | game/Library B |
|---|---:|---:|
| C win-build | 146236750754 | 18830890837 |
| E build12-s25 | ≥69093080770 | ? |
| C codex-podlasie-prep3-s25 | 24802939745 | 0 |
| C tile-bialystok-dojlidy-gorne-s25 | 12987399139 | 0 |
| C agent-a492e5af856a32ed3 | 11823904239 | 2878327423 |
| D tile-podlaskie-101-117-s25 | 8794337720 | 0 |
| D tile-podlaskie-091-091-s25 | 8697146849 | 0 |
| C agent-a1e9a7a0a869fb425 | 8484099738 | 580964730 |
| D tile-podlaskie-104-127-s25 | 7930219806 | 0 |
| D tile-podlaskie-086-058-s25 | 7540770289 | 0 |
| D tile-podlaskie-083-130-s25 | 7516770967 | 0 |
| D tile-podlaskie-090-152-s25 | 7499627794 | 0 |
| D tile-podlaskie-080-086-s25 | 7356658919 | 0 |
| D tile-podlaskie-089-150-s25 | 7356335480 | 0 |
| D tile-podlaskie-089-151-s25 | 7339104844 | 0 |
| D tile-podlaskie-103-152-s25 | 7326337870 | 0 |
| D tile-podlaskie-092-136-s25 | 7270646570 | 0 |
| E tile-podlaskie-067-110-s25 | 7070325944 | 0 |
| D tile-podlaskie-098-115-s25 | 7042894964 | 0 |
| D tile-podlaskie-072-105-s25 | 7041883093 | 0 |
| E codex-g16-wznowienie-s25 | ≥6973760404 | ? |
| E tile-podlaskie-107-069-s25 | 6924701447 | 0 |
| C tile-bialystok-dojlidy-stoczni-s25 | 6597399724 | 0 |
| D tile-podlaskie-065-100-s25 | 6256097455 | 0 |
| D tile-podlaskie-064-100-s25 | 6233018211 | 0 |
| D tile-podlaskie-092-137-s25 | 6190200178 | 0 |
| D tile-podlaskie-106-132-s25 | 5933732063 | 0 |
| E codex-g16-koszt-s25 | ≥5930595667 | ? |
| C codex-ui-14-s25 | 5654615768 | 0 |
| C codex-ui-15-s25 | 5650269161 | 0 |

### Artifacts • 30 największych

| Dysk i katalog | B | game/Library B |
|---|---:|---:|
| C produkty-podlasie | 107630036824 | — |
| C regen-wave-20-s25 | 14523318211 | — |
| C regen-wave-19-s25 | 13879171996 | — |
| C codex-podlasie-odbior1-s25 | 12168335316 | — |
| C codex-podlasie-prep2-s25 | 10039926117 | — |
| C codex-bialystok-produkty2-s25 | 9985794102 | — |
| C odbior-bialystok-dojlidy-kolonia-s25 | 9102770981 | — |
| C codex-podlasie-popraw1-s25 | 6381283237 | — |
| C codex-slope2-w669-s25 | 5830495486 | — |
| C regen-wave-14-s24 | 4201925233 | — |
| C drive-feel-s24 | 3486543423 | — |
| C codex-podlasie-prep-s25 | 3269479129 | — |
| C codex-w19-seams-s25 | 2798496305 | — |
| C codex-gis-fix-s24 | 2461195814 | — |
| C patches2-s24 | 2090744830 | — |
| C vqa-wave5 | 1903314021 | — |
| C fields4-s24 | 1687873739 | — |
| C build12-s25 | 1643733354 | — |
| C budget-w7-s24 | 1638993631 | — |
| C fields-s24 | 1483576783 | — |
| C s8-north-s24 | 1393570120 | — |
| C banks-verges-s24 | 1248827546 | — |
| C tile-bialystok-pieczurki-s25 | 1196130782 | — |
| C plaza-barn-fix-s24 | 1136364102 | — |
| C regen-wave-15-s25 | 1005138678 | — |
| C vegetation-r3 | 970987956 | — |
| C odbior-bialystok-bagnowka-s25 | 921073736 | — |
| C impostor-rebake-s24 | 919332808 | — |
| C klattow-s24 | 904681767 | — |
| C odbior-bialystok-zawady-zachod-s25 | 891055711 | — |

## Osierocone katalogi i dane do odbioru

- D i E bez osieroconych zwykłych katalogów. Na C poza rejestrem tile-bialystok-dojlidy-stoczni-s25, 6 597 399 724 B. Zachowano prywatny derived (130 617 780 B), ocena DO POPRAWY w odbior-bialystok-dojlidy-stoczni-s25. Brak rejestracji dla rmwt.ps1.
- C codex-podlasie-prep3-s25 ma 24 802 939 745 B, w tym 21 985 314 153 B lokalnych artifacts. Raport prep3 wskazuje jedyną kopię danych do przekazania. Potwierdzić odbiór obu zestawów przed usunięciem.
- W 2849 katalogach artifacts nie znaleziono cli-try*.log powyżej 50 000 000 B. Bez ZIP. uv cache prune zatrzymany przy blokadzie współdzielonego cache, bez wymuszania. Po zwolnieniu blokady ponowiono polecenie, kod 0, brak zbędnych wpisów.

## Cache na E

- codex-ui-12-s25 • game/Library/Artifacts • usunięto 3663 pliki o nazwach z 32 cyfr szesnastkowych, 468 928 148 B. Po kontroli pozostało 0 plików do głębokości 1.
- Automatyczna kontrola odrzuciła zbiorcze czyszczenie Library oraz osobne usuwanie w codex-ui-wiernosc-s25 (blocked by policy). W drugim pozostało 468 077 944 B w Artifacts. Pozostałe cache, w tym Python i pakiety, zachowano. Szczegóły pomiaru bez PackageCache w plan-cache.csv.
- Do oceny przez lidera przed rmwt.ps1 ze względu na nieśledzone .meta w Assets
  - codex-traffic-08-s25
  - codex-ui-05-s25
  - codex-ui-07-s25
  - codex-ui-09-s25
  - codex-ui-10-s25
  - codex-ui-11-s25
  - codex-ui-12-s25
  - codex-ui-wiernosc-s25
  - codex-g16-koszt-s25
  - codex-g16-wznowienie-s25

## Wynik

| Dysk | Przed B | Po B | Zmiana wolnego B |
|---|---:|---:|---:|
| C | 86844645376 | 66181582848 | -20663062528 |
| D | 41350537216 | 64366178304 | 23015641088 |
| E | 78855757824 | 80774299648 | 1918541824 |

Usunięto 6 105 951 674 B logicznych, na C 5 637 023 526 B, D 0 B, E 468 928 148 B. Zmiany wolnego miejsca obejmują równoległe zadania i alokację NTFS. Bez usuwania gałęzi, zmian projektu, uruchamiania Unity, visual-qa i testów GIS.

Dowody w katalogu raportu lidera obejmują before.csv, after.csv, measured.csv, E.csv, plan13.txt, removed13.txt, STATUS13.md, plan-cache.csv i uv-retry.txt. Commit obejmuje wyłącznie WYNIKI.md.

## Gałęzie do przeglądu

119 lokalnych gałęzi spoza main c1e04cd0b z ostatnim statusem exit. Ostatnia kolumna to kod zakończenia. Lista obejmuje również gałęzie bez worktree. Lider może sprawdzić różnice poleceniem git log --oneline main..codex-post12-integ3-s25 i potwierdzić odbiór prep3.

- codex-b092-s25 0
- codex-b092fix-s25 0
- codex-b103-s25 0
- codex-b106-s25 0
- codex-b113-s25 0
- codex-b113fix-s25 0
- codex-b116-s25 0
- codex-b116fix-s25 0
- codex-b131-s25 0
- codex-b134-s25 0
- codex-b135-s25 0
- codex-b135fix-s25 0
- codex-b136-s25 0
- codex-b136fix-s25 0
- codex-b137-s25 0
- codex-b137fix-s25 0
- codex-b138-s25 0
- codex-b139-s25 0
- codex-b141-s25 0
- codex-b142-s25 0
- codex-b144-s25 0
- codex-b146-s25 0
- codex-b147-s25 0
- codex-b152-s25 0
- codex-b153-s25 0
- codex-b154-s25 0
- codex-b155-s25 0
- codex-b155fix-s25 0
- codex-b156-s25 0
- codex-b156fix-s25 0
- codex-b157-s25 0
- codex-b157fix-s25 0
- codex-b158-s25 0
- codex-b158fix-s25 0
- codex-b162-s25 0
- codex-b163-s25 0
- codex-b165-s25 0
- codex-b165fix-s25 0
- codex-b167-s25 0
- codex-b168-s25 0
- codex-b169-s25 0
- codex-b169fix-s25 0
- codex-b170-s25 0
- codex-b171-s25 0
- codex-b171fix-s25 0
- codex-b172-s25 0
- codex-b173-s25 0
- codex-b174-s25 0
- codex-b175-s25 0
- codex-b176-s25 0
- codex-b177-s25 0
- codex-b181-s25 0
- codex-b186-s25 0
- codex-b188-s25 0
- codex-b189-s25 0
- codex-b189fix-s25 0
- codex-b190-s25 0
- codex-b191-s25 0
- codex-b192-s25 0
- codex-b193-s25 0
- codex-b194-s25 0
- codex-b195-s25 0
- codex-b195fix-s25 0
- codex-b196-s25 0
- codex-b197-s25 0
- codex-b198-s25 0
- codex-b199-s25 0
- codex-b199fix-s25 0
- codex-b200-s25 0
- codex-b201-s25 0
- codex-b206-s25 0
- codex-b207-s25 0
- codex-b208-s25 0
- codex-b209-s25 0
- codex-b210-s25 0
- codex-b211-s25 0
- codex-b212-s25 0
- codex-b213-s25 0
- codex-b229-s25 0
- codex-b231-s25 0
- codex-b234-s25 0
- codex-b239-s25 0
- codex-b240-s25 0
- codex-b241-s25 0
- codex-b243-s25 0
- codex-b246-s25 0
- codex-b247-s25 0
- codex-b249-s25 0
- codex-b250-s25 0
- codex-b252-s25 0
- codex-b254-s25 0
- codex-b255-s25 0
- codex-b256-s25 0
- codex-b257-s25 0
- codex-b258-s25 0
- codex-b259-s25 0
- codex-b260-s25 0
- codex-b261-s25 0
- codex-b262-s25 0
- codex-b263-s25 0
- codex-b264-s25 0
- codex-b266-s25 0
- codex-b267-s25 0
- codex-b268-s25 0
- codex-b269-s25 0
- codex-b270-s25 0
- codex-b271-s25 0
- codex-b272-s25 0
- codex-b455-s25 0
- codex-b549-s25 0
- codex-b551-s25 0
- codex-b556-s25 0
- codex-g11-polskie-nazwy-s25 0
- codex-post12-integ-s25 0
- codex-post12-integ2-s25 0
- codex-post12-integ3-s25 0
- codex-post12-integ4-s25 0
- mistral-review-integration2-s25 0
- mistral-review-w20-vqa-s25 0
