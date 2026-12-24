# Porządki 24.12.2026 • codex-disk-cleanup99-s25

Porównanie z main 7bfc9080b5. Usunięto 0 worktree, 0 gałęzi i 0 B na każdym dysku. Zmiany wolnego miejsca obejmują równoległą pracę. Żaden zarejestrowany worktree ze statusem exit nie był scalony. Bez rmwt i prune.

| Dysk | Przed GB | Po GB | Zmiana GB |
|---|---:|---:|---:|
| C | 79,531 | 79,532 | 0,001 |
| D | 54,735 | 54,735 | 0,000 |
| E | 68,803 | 64,149 | -4,654 |

## Decyzje i ograniczenia

- D i E bez sierot. C zachowano tile-bialystok-dojlidy-gorne-s25 oraz codex-game-triage126-s25 (483 346 342 B, niescalona gałąź, różnice w trzech plikach według raportu nr 98). Pozostawiono także niedziałające aliasy oferty-przebudowa i szersze-drogi.
- Brak D:/kamion-archive i D:/kamion-backup. Nie znaleziono cli-try*.log powyżej 50 MB. Cache uv poza repo w AppData, pominięty.
- Główne Library chronione lub aktywne. W sześciu kopiach game/Library pod artifacts/iso lub artifacts/q znaleziono po 13 031 plików .meta, zachowano. Brak pozostałych Temp, obj i __pycache__ w skanowanych zakończonych, niechronionych worktree.
- Automatyczna kontrola odrzuciła usunięcie .pytest_cache jako blocked by policy. Pozostały po 7158 B w codex-kafle-ogon-s25 i codex-podlasie-produkty73-s25.
- Tylko raport w commicie, postęp ujęty tutaj. Bez zmian gry, Unity, visual-qa i testów GIS.

## Następny krok lidera

Uruchomić git log --oneline main..codex-publikacja13-s25 i sprawdzić odbiór produktów na D przed scaleniem. Na C ocenić retencję artifacts/q/game/Library w codex-kafle-ogon-s25 (2,870 GB logicznie). Przed usunięciem ponownie sprawdzić kolejki, status i git merge-base --is-ancestor dla wybranej gałęzi.

## Pomiary przed sprzątaniem

Do 30 największych katalogów na grupę. GB = 10⁹ B logicznych, bez dowiązań i niedostępnych plików. Fizyczne katalogi aliasów liczone raz. Library wchodzi też do sumy worktree.

### D:\kamion-wt

- 43,837250 GB  codex-kafle-poprawki-s25
- 27,148011 GB  codex-publikacja13-s25
- 11,464601 GB  codex-ktl-q15-ladowanie-s25
- 11,281089 GB  codex-ktl-odbior-unity-s25
- 10,201688 GB  codex-siatki-pomiar-s25
- 9,395794 GB  codex-ktl-q5-19-s25
- 7,373053 GB  tile-podlaskie-067-106-r2-s25
- 7,331982 GB  tile-podlaskie-079-085-r2-s25
- 7,176157 GB  tile-podlaskie-063-107-r2-s25
- 6,311821 GB  mistral-zdjecia-kafli-b-s25
- 6,308799 GB  mistral-zdjecia-kafli-c-s25
- 6,300976 GB  mistral-zdjecia-kafli-a-s25
- 6,129625 GB  codex-ktl-eksport-001-s25
- 6,077845 GB  codex-g91-b6703-s25
- 5,815082 GB  codex-g56-b3201-s25
- 4,754038 GB  codex-post12-integ4-s25
- 4,746100 GB  codex-post12-integ3-s25

### E:\kamion-wt

- 203,835877 GB  build12-s25
- 49,012220 GB  codex-kafle-komplet-s25
- 23,034922 GB  codex-odbior-nowe-kafle-s25
- 17,610071 GB  codex-ktl-q13-player-s25
- 13,514791 GB  codex-grajewo-build-s25
- 13,182724 GB  codex-ktl-q16-zimny-start-s25
- 11,462648 GB  codex-ktl-q14-knyszyn-s25
- 8,768774 GB  codex-ktl-q12-obraz-s25
- 7,896502 GB  tile-podlaskie-089-153-s25
- 7,744861 GB  tile-podlaskie-091-136-s25
- 6,314508 GB  codex-siatki-wspolne-s25
- 6,307423 GB  codex-slepe-pasy-s25
- 6,301985 GB  codex-podlasie-produkty73-s25
- 6,301936 GB  codex-disk-cleanup99-s25
- 6,280340 GB  codex-ktl-luki-naprawa-s25
- 6,225421 GB  codex-ktl-eksport-027-s25
- 5,991704 GB  codex-g71-b4703-s25
- 4,949317 GB  codex-g11-polskie-nazwy-s25
- 2,574611 GB  codex-podlasie-produkty74-s25
- 2,015780 GB  grok-odczyt

### C:\kamion-wt

- 29,257670 GB  codex-kafle-ogon-s25
- 8,353264 GB  codex-ktl-profile-drog-s25
- 8,025496 GB  tile-podlaskie-062-099-s25
- 7,753422 GB  tile-podlaskie-088-151-s25
- 7,633204 GB  tile-podlaskie-062-099-r2-s25
- 6,736592 GB  codex-petla-fix-01-s25
- 6,317332 GB  codex-ktl-q11-las-szwy-s25
- 6,301942 GB  codex-disk-cleanup98-s25
- 6,300903 GB  codex-odbior-kursow-s25
- 6,131402 GB  codex-etap3-plan-s25
- 6,062054 GB  tile-podlaskie-104-151-r2-s25
- 6,054677 GB  codex-g80-b5601-s25
- 6,004944 GB  tile-podlaskie-069-118-s25
- 5,985639 GB  codex-g70-b4614-s25
- 5,890178 GB  codex-g63-b3907-s25
- 5,879845 GB  codex-g63-b3903-s25

### C:\Users\matma\Documents\Claude\kamion\.claude\worktrees

- 67,416577 GB  win-build
- 11,823904 GB  agent-a492e5af856a32ed3
- 10,313739 GB  mistral-runnery-net-s25
- 8,484100 GB  agent-a1e9a7a0a869fb425
- 7,965310 GB  tile-podlaskie-090-138-s25
- 7,385310 GB  tile-dk65-grajewo-22-s25
- 6,894483 GB  tile-dk65-grajewo-23-s25
- 6,802020 GB  mistral-waskie-drogi-pomiar-s25
- 6,765897 GB  mistral-domy-na-drodze-s25
- 6,343106 GB  mistral-place-odbioru-s25
- 6,316810 GB  helium-starty-ofert-s25
- 6,304151 GB  helium-ktl-droga-teren-s25
- 6,303298 GB  mistral-limity-tras-s25
- 6,302650 GB  helium-strzalki-pasow-s25
- 6,301089 GB  helium-znaki-miejsca-s25
- 6,300981 GB  mistral-zatrzymania-obrazu-s25
- 6,300909 GB  mistral-start-kursu-przeglad-s25
- 6,300539 GB  helium-ktl-092-092-s25
- 6,299322 GB  helium-znaki-naprawa-s25
- 6,298309 GB  mistral-znaki-poprawki-s25
- 6,298125 GB  mistral-znaki-oferty-s25
- 6,298096 GB  mistral-szerokosc-poprawki2-s25
- 6,297684 GB  mistral-szerokosc-poprawki-s25
- 6,297349 GB  helium-dzialki-szybkosc-s25
- 6,297276 GB  helium-budynki-na-jezdni-s25
- 6,297228 GB  opus-przeglad-dzialki-s25
- 6,296119 GB  grok-przeglad-tekstury-s25
- 6,284654 GB  mistral-backlog-stan-s25
- 6,243752 GB  codex-ktl-eksport-036-s25
- 6,243751 GB  codex-ktl-eksport-040-s25

### game/Library

- 48,942055 GB  build12-s25
- 18,830891 GB  win-build
- 3,507716 GB  codex-kafle-poprawki-s25
- 2,878327 GB  agent-a492e5af856a32ed3
- 0,580965 GB  agent-a1e9a7a0a869fb425

### artifacts

- 13,501689 GB  codex-kafle-przebudowa12-s25
- 4,934759 GB  codex-dw669-publikacja-s25
- 4,586379 GB  codex-main-unity-s25
- 3,157479 GB  codex-przeglad-szerokosci3-s25
- 2,880471 GB  codex-siatki-integracja-s25
- 2,761735 GB  codex-main-unity4-s25
- 2,428900 GB  codex-bramy-dw669-s25
- 2,418451 GB  codex-main-unity2-s25
- 2,224296 GB  codex-petla-odbior3-s25
- 1,825286 GB  codex-limity-predkosci-s25
- 1,074990 GB  codex-tekstury-wspolne-s25
- 0,978972 GB  tile-podlaskie-115-077-s25
- 0,903917 GB  codex-ktl-q10-odbior-s25
- 0,756773 GB  codex-ktl-q5-02-s25
- 0,755180 GB  codex-dojazd-do-doku-s25
- 0,723663 GB  codex-siatki-pomiar-s25
- 0,646678 GB  tile-podlaskie-097-122-r2-s25
- 0,494979 GB  tile-podlaskie-072-101-s25
- 0,478765 GB  tile-podlaskie-086-136-s25
- 0,366550 GB  codex-ktl-q4-05-s25
- 0,354362 GB  lead-s25
- 0,314141 GB  codex-grajewo-naprawa-s25
- 0,233357 GB  codex-ktl-q15-ladowanie-s25
- 0,214014 GB  codex-disk-cleanup73-s25
- 0,208673 GB  codex-truck-merge-s25
- 0,206380 GB  neon-paving-s24-out
- 0,206299 GB  fields2-s24
- 0,202978 GB  codex-odbior-g39-g41-s25
- 0,198532 GB  neon-farfield-s24
- 0,197774 GB  codex-b268-s25

## Niescalone z exit w badanych katalogach (103)

Kod różny od zera wymaga sprawdzenia błędu. Lista obejmuje również chronione wyniki.

- codex-disk-cleanup98-s25  exit=0
- codex-etap3-plan-s25  exit=0
- codex-g11-polskie-nazwy-s25  exit=0
- codex-g121-b9712-s25  exit=0
- codex-g50-b2609-s25  exit=0
- codex-g51-b2701-s25  exit=0
- codex-g51-b2702-s25  exit=0
- codex-g51-b2715-s25  exit=0
- codex-g54-b3001-s25  exit=0
- codex-g56-b3201-s25  exit=0
- codex-g56-b3207-s25  exit=0
- codex-g56-b3210-s25  exit=0
- codex-g56-b3214-s25  exit=0
- codex-g63-b3903-s25  exit=0
- codex-g63-b3907-s25  exit=0
- codex-g70-b4614-s25  exit=0
- codex-g71-b4703-s25  exit=0
- codex-g80-b5601-s25  exit=0
- codex-g91-b6703-s25  exit=0
- codex-game-triage126-s25  exit=0
- codex-grajewo-build-s25  exit=0
- codex-kafle-ogon-s25  exit=0
- codex-ktl-eksport-001-s25  exit=0
- codex-ktl-eksport-002-s25  exit=0
- codex-ktl-eksport-004-s25  exit=0
- codex-ktl-eksport-007-s25  exit=0
- codex-ktl-eksport-008-s25  exit=0
- codex-ktl-eksport-010-s25  exit=0
- codex-ktl-eksport-012-s25  exit=0
- codex-ktl-eksport-014-s25  exit=0
- codex-ktl-eksport-016-s25  exit=0
- codex-ktl-eksport-018-s25  exit=0
- codex-ktl-eksport-020-s25  exit=0
- codex-ktl-eksport-027-s25  exit=0
- codex-ktl-eksport-030-s25  exit=0
- codex-ktl-eksport-031-s25  exit=0
- codex-ktl-eksport-032-s25  exit=0
- codex-ktl-eksport-033-s25  exit=0
- codex-ktl-eksport-034-s25  exit=0
- codex-ktl-eksport-035-s25  exit=0
- codex-ktl-eksport-036-s25  exit=0
- codex-ktl-eksport-037-s25  exit=0
- codex-ktl-eksport-038-s25  exit=0
- codex-ktl-eksport-039-s25  exit=0
- codex-ktl-eksport-040-s25  exit=0
- codex-ktl-eksport-042-s25  exit=0
- codex-ktl-luki-naprawa-s25  exit=1
- codex-ktl-odbior-unity-s25  exit=0
- codex-ktl-profile-drog-s25  exit=0
- codex-ktl-q11-las-szwy-s25  exit=0
- codex-ktl-q12-obraz-s25  exit=0
- codex-ktl-q13-player-s25  exit=0
- codex-ktl-q14-knyszyn-s25  exit=0
- codex-ktl-q15-ladowanie-s25  exit=0
- codex-ktl-q16-zimny-start-s25  exit=0
- codex-ktl-q5-19-s25  exit=0
- codex-petla-fix-01-s25  exit=0
- codex-podlasie-produkty73-s25  exit=0
- codex-post12-integ3-s25  exit=0
- codex-post12-integ4-s25  exit=0
- codex-publikacja13-s25  exit=0
- codex-siatki-pomiar-s25  exit=0
- codex-siatki-wspolne-s25  exit=0
- codex-slepe-pasy-s25  exit=0
- grok-przeglad-tekstury-s25  exit=0
- helium-budynki-na-jezdni-s25  exit=0
- helium-dzialki-szybkosc-s25  exit=0
- helium-ktl-092-092-s25  exit=0
- helium-ktl-droga-teren-s25  exit=0
- helium-starty-ofert-s25  exit=0
- helium-strzalki-pasow-s25  exit=0
- helium-znaki-miejsca-s25  exit=0
- helium-znaki-naprawa-s25  exit=0
- mistral-backlog-stan-s25  exit=0
- mistral-domy-na-drodze-s25  exit=0
- mistral-limity-tras-s25  exit=0
- mistral-place-odbioru-s25  exit=0
- mistral-runnery-net-s25  exit=0
- mistral-start-kursu-przeglad-s25  exit=0
- mistral-szerokosc-poprawki-s25  exit=0
- mistral-szerokosc-poprawki2-s25  exit=0
- mistral-waskie-drogi-pomiar-s25  exit=0
- mistral-zatrzymania-obrazu-s25  exit=0
- mistral-zdjecia-kafli-a-s25  exit=0
- mistral-zdjecia-kafli-b-s25  exit=0
- mistral-zdjecia-kafli-c-s25  exit=0
- mistral-znaki-oferty-s25  exit=3
- mistral-znaki-poprawki-s25  exit=0
- opus-przeglad-dzialki-s25  exit=3
- tile-bialystok-dojlidy-gorne-s25  exit=0
- tile-dk65-grajewo-22-s25  exit=0
- tile-dk65-grajewo-23-s25  exit=3
- tile-podlaskie-062-099-r2-s25  exit=0
- tile-podlaskie-062-099-s25  exit=0
- tile-podlaskie-063-107-r2-s25  exit=0
- tile-podlaskie-067-106-r2-s25  exit=0
- tile-podlaskie-069-118-s25  exit=0
- tile-podlaskie-079-085-r2-s25  exit=0
- tile-podlaskie-088-151-s25  exit=0
- tile-podlaskie-089-153-s25  exit=0
- tile-podlaskie-090-138-s25  exit=0
- tile-podlaskie-091-136-s25  exit=0
- tile-podlaskie-104-151-r2-s25  exit=0
