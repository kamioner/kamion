# Porządki 25.12.2026 • codex-disk-cleanup122-s25

Wolne przed pracą w bajtach — C 44839247872, D 51623776256, E 48725192704.
Sprawdzono instrukcje lidera, kolejki, statusy i rejestr Git. Pierwszy odczyt wykazał tylko dwa zakończone scalone worktree, oba chronione przez rmwt.ps1 (codex-odbior-13-s25 i codex-luk-wiadukt-s25). Bez usuwania worktree i gałęzi.

Poza rejestrem pozostają tile-bialystok-dojlidy-gorne-s25 (ochrona) i codex-game-triage126-s25 (exit=0, merge-base --is-ancestor zwróciło 1, zachowano do odbioru). Oba katalogi grok z odłączonym HEAD są zarejestrowane i zablokowane. Próba git worktree prune --dry-run -v nie wskazała nic do usunięcia.

## Wynik
Nie usunięto żadnego worktree, gałęzi ani katalogu. Odzysk z operacji na każdym dysku wyniósł 0 GB. Zmiany wolnego miejsca obejmują równoległą pracę. GB = 10⁹ B.

| Dysk | Przed GB | Po GB | Zmiana GB |
|---|---:|---:|---:|
| C | 44.839 | 44.487 | -0.353 |
| D | 51.624 | 51.624 | 0 |
| E | 48.725 | 48.715 | -0.01 |

uv cache prune nie znalazł zbędnych wpisów. Brak cli-try*.log >50 MB w skanowanych artefaktach. Wszystkie wykryte Library chronione. W zakończonych zleceniach poza ochroną znaleziono tylko codex-integ-gra-s25/.pytest_cache (7158 B) oraz game/Temp (UnityLockfile, 0 B). Automatyczna kontrola odrzuciła polecenie usunięcia (blocked by policy). Działał proces Unity, więc pozostawiono blokadę. Skan cache pomijał Data, Assets, ProjectSettings, Packages, środowiska, artefakty i node_modules.

## Pomiary przed sprzątaniem
Rozmiary logiczne, bez przechodzenia przez linki. Ścieżki fizyczne worktree z gałęzią, bez main, katalogów poza rejestrem i odłączonych HEAD. Pominięte artefakty build11-s25, build12-s25, record, codex-redo-runner-s25 i codex-plac-magazynu-s25. D:/kamion-archive i D:/kamion-backup były niedostępne (Test-Path False).
### wt — do 30 największych

| GB | Katalog |
|---:|---|
| 203.836 | E:\kamion-wt\build12-s25 |
| 67.417 | .\.claude\worktrees\win-build |
| 59.079 | E:\kamion-wt\codex-kafle-komplet-s25 |
| 41.783 | D:\kamion-wt\codex-kafle-poprawki-s25 |
| 27.148 | D:\kamion-wt\codex-publikacja13-s25 |
| 26.394 | C:\kamion-wt\codex-kafle-ogon-s25 |
| 24.215 | D:\kamion-wt\codex-odbior-13-s25 |
| 17.671 | E:\kamion-wt\codex-odbior-nowe-kafle-s25 |
| 17.61 | E:\kamion-wt\codex-ktl-q13-player-s25 |
| 13.515 | E:\kamion-wt\codex-grajewo-build-s25 |
| 13.183 | E:\kamion-wt\codex-ktl-q16-zimny-start-s25 |
| 12.403 | E:\kamion-wt\codex-luk-wiadukt-s25 |
| 11.824 | .\.claude\worktrees\agent-a492e5af856a32ed3 |
| 11.465 | D:\kamion-wt\codex-ktl-q15-ladowanie-s25 |
| 11.463 | E:\kamion-wt\codex-ktl-q14-knyszyn-s25 |
| 11.281 | D:\kamion-wt\codex-ktl-odbior-unity-s25 |
| 11.101 | E:\kamion-wt\codex-szybszy-generator-s25 |
| 10.314 | .\.claude\worktrees\mistral-runnery-net-s25 |
| 10.202 | D:\kamion-wt\codex-siatki-pomiar-s25 |
| 9.396 | D:\kamion-wt\codex-ktl-q5-19-s25 |
| 8.769 | E:\kamion-wt\codex-ktl-q12-obraz-s25 |
| 8.484 | .\.claude\worktrees\agent-a1e9a7a0a869fb425 |
| 8.353 | C:\kamion-wt\codex-ktl-profile-drog-s25 |
| 8.025 | C:\kamion-wt\tile-podlaskie-062-099-s25 |
| 7.965 | .\.claude\worktrees\tile-podlaskie-090-138-s25 |
| 7.897 | E:\kamion-wt\tile-podlaskie-089-153-s25 |
| 7.753 | C:\kamion-wt\tile-podlaskie-088-151-s25 |
| 7.745 | E:\kamion-wt\tile-podlaskie-091-136-s25 |
| 7.633 | C:\kamion-wt\tile-podlaskie-062-099-r2-s25 |
| 7.385 | .\.claude\worktrees\tile-dk65-grajewo-22-s25 |

### art — do 30 największych

| GB | Katalog |
|---:|---|
| 13.502 | .\artifacts\codex-kafle-przebudowa12-s25 |
| 6.032 | .\artifacts\fala-s26 |
| 5.989 | .\artifacts\codex-integ-gra-s25 |
| 4.935 | .\artifacts\codex-dw669-publikacja-s25 |
| 4.586 | .\artifacts\codex-main-unity-s25 |
| 3.157 | .\artifacts\codex-przeglad-szerokosci3-s25 |
| 3.098 | .\artifacts\codex-main-unity5-s25 |
| 2.88 | .\artifacts\codex-siatki-integracja-s25 |
| 2.762 | .\artifacts\codex-main-unity4-s25 |
| 2.429 | .\artifacts\codex-bramy-dw669-s25 |
| 2.418 | .\artifacts\codex-main-unity2-s25 |
| 2.393 | .\artifacts\build13-s26 |
| 2.224 | .\artifacts\codex-petla-odbior3-s25 |
| 1.825 | .\artifacts\codex-limity-predkosci-s25 |
| 1.257 | .\artifacts\codex-odbior-nowe-kafle-s25 |
| 1.075 | .\artifacts\codex-tekstury-wspolne-s25 |
| 0.979 | .\artifacts\tile-podlaskie-115-077-s25 |
| 0.904 | .\artifacts\codex-ktl-q10-odbior-s25 |
| 0.757 | .\artifacts\codex-ktl-q5-02-s25 |
| 0.755 | .\artifacts\codex-dojazd-do-doku-s25 |
| 0.724 | .\artifacts\codex-siatki-pomiar-s25 |
| 0.647 | .\artifacts\tile-podlaskie-097-122-r2-s25 |
| 0.615 | .\artifacts\codex-pomiar-bez-zdjec-s25 |
| 0.495 | .\artifacts\tile-podlaskie-072-101-s25 |
| 0.479 | .\artifacts\tile-podlaskie-086-136-s25 |
| 0.367 | .\artifacts\codex-ktl-q4-05-s25 |
| 0.354 | .\artifacts\lead-s25 |
| 0.314 | .\artifacts\codex-grajewo-naprawa-s25 |
| 0.241 | .\artifacts\codex-odbior-13-s25 |
| 0.233 | .\artifacts\codex-ktl-q15-ladowanie-s25 |

### Library — do 30 największych

| GB | Katalog |
|---:|---|
| 48.942 | E:\kamion-wt\build12-s25\game\Library |
| 18.831 | .\.claude\worktrees\win-build\game\Library |
| 5.623 | D:\kamion-wt\codex-odbior-13-s25\game\Library |
| 2.878 | .\.claude\worktrees\agent-a492e5af856a32ed3\game\Library |
| 1.451 | D:\kamion-wt\codex-kafle-poprawki-s25\game\Library |
| 0.581 | .\.claude\worktrees\agent-a1e9a7a0a869fb425\game\Library |

## Niescalone gałęzie z exit w zarejestrowanych worktree (99)
Kod wyjścia nie potwierdza odbioru. Osierocone zlecenie opisano powyżej.
- codex-etap3-plan-s25 — exit=0
- codex-g63-b3903-s25 — exit=0
- codex-g63-b3907-s25 — exit=0
- codex-g70-b4614-s25 — exit=0
- codex-g80-b5601-s25 — exit=0
- codex-integ-gra-s25 — exit=0
- codex-kafle-ogon-s25 — exit=0
- codex-ktl-profile-drog-s25 — exit=0
- codex-ktl-q11-las-szwy-s25 — exit=0
- codex-petla-fix-01-s25 — exit=0
- tile-podlaskie-062-099-r2-s25 — exit=0
- tile-podlaskie-062-099-s25 — exit=0
- tile-podlaskie-069-118-s25 — exit=0
- tile-podlaskie-088-151-s25 — exit=0
- tile-podlaskie-104-151-r2-s25 — exit=0
- codex-g121-b9712-s25 — exit=0
- codex-g50-b2609-s25 — exit=0
- codex-g51-b2701-s25 — exit=0
- codex-g51-b2702-s25 — exit=0
- codex-g51-b2715-s25 — exit=0
- codex-g54-b3001-s25 — exit=0
- codex-g56-b3207-s25 — exit=0
- codex-g56-b3210-s25 — exit=0
- codex-g56-b3214-s25 — exit=0
- codex-ktl-eksport-002-s25 — exit=0
- codex-ktl-eksport-004-s25 — exit=0
- codex-ktl-eksport-007-s25 — exit=0
- codex-ktl-eksport-008-s25 — exit=0
- codex-ktl-eksport-010-s25 — exit=0
- codex-ktl-eksport-012-s25 — exit=0
- codex-ktl-eksport-014-s25 — exit=0
- codex-ktl-eksport-016-s25 — exit=0
- codex-ktl-eksport-018-s25 — exit=0
- codex-ktl-eksport-020-s25 — exit=0
- codex-ktl-eksport-030-s25 — exit=0
- codex-ktl-eksport-031-s25 — exit=0
- codex-ktl-eksport-032-s25 — exit=0
- codex-ktl-eksport-033-s25 — exit=0
- codex-ktl-eksport-034-s25 — exit=0
- codex-ktl-eksport-035-s25 — exit=0
- codex-ktl-eksport-036-s25 — exit=0
- codex-ktl-eksport-037-s25 — exit=0
- codex-ktl-eksport-038-s25 — exit=0
- codex-ktl-eksport-039-s25 — exit=0
- codex-ktl-eksport-040-s25 — exit=0
- codex-ktl-eksport-042-s25 — exit=0
- helium-budynki-na-jezdni-s25 — exit=0
- helium-dzialki-szybkosc-s25 — exit=0
- helium-ktl-092-092-s25 — exit=0
- helium-ktl-droga-teren-s25 — exit=0
- helium-starty-ofert-s25 — exit=0
- helium-strzalki-pasow-s25 — exit=0
- helium-znaki-miejsca-s25 — exit=0
- helium-znaki-naprawa-s25 — exit=0
- mistral-backlog-stan-s25 — exit=0
- mistral-domy-na-drodze-s25 — exit=0
- mistral-limity-tras-s25 — exit=0
- mistral-place-odbioru-s25 — exit=0
- mistral-runnery-net-s25 — exit=0
- mistral-start-kursu-przeglad-s25 — exit=0
- mistral-szerokosc-poprawki-s25 — exit=0
- mistral-szerokosc-poprawki2-s25 — exit=0
- mistral-waskie-drogi-pomiar-s25 — exit=0
- mistral-zatrzymania-obrazu-s25 — exit=0
- mistral-znaki-oferty-s25 — exit=3
- mistral-znaki-poprawki-s25 — exit=0
- opus-przeglad-dzialki-s25 — exit=3
- tile-dk65-grajewo-22-s25 — exit=0
- tile-dk65-grajewo-23-s25 — exit=3
- tile-podlaskie-090-138-s25 — exit=0
- codex-g56-b3201-s25 — exit=0
- codex-g91-b6703-s25 — exit=0
- codex-kafle-poprawki-s25 — exit=0
- codex-ktl-eksport-001-s25 — exit=0
- codex-ktl-odbior-unity-s25 — exit=0
- codex-ktl-q15-ladowanie-s25 — exit=0
- codex-ktl-q5-19-s25 — exit=0
- codex-post12-integ3-s25 — exit=0
- codex-post12-integ4-s25 — exit=0
- codex-publikacja13-s25 — exit=0
- codex-siatki-pomiar-s25 — exit=0
- tile-podlaskie-063-107-r2-s25 — exit=0
- tile-podlaskie-067-106-r2-s25 — exit=0
- tile-podlaskie-079-085-r2-s25 — exit=0
- codex-g11-polskie-nazwy-s25 — exit=0
- codex-g71-b4703-s25 — exit=0
- codex-grajewo-build-s25 — exit=0
- codex-kafle-komplet-s25 — exit=130
- codex-ktl-eksport-027-s25 — exit=0
- codex-ktl-luki-naprawa-s25 — exit=1
- codex-ktl-q12-obraz-s25 — exit=0
- codex-ktl-q13-player-s25 — exit=0
- codex-ktl-q14-knyszyn-s25 — exit=0
- codex-ktl-q16-zimny-start-s25 — exit=0
- codex-odbior-nowe-kafle-s25 — exit=0
- codex-siatki-wspolne-s25 — exit=0
- codex-slepe-pasy-s25 — exit=0
- tile-podlaskie-089-153-s25 — exit=0
- tile-podlaskie-091-136-s25 — exit=0

## Decyzje lidera
Najpierw sprawdzić odbiór codex-integ-gra-s25 oraz możliwość archiwizacji artifacts/codex-kafle-przebudowa12-s25 (13,502 GB). Osobno ocenić po publikacji, czy można zwolnić ochronę Library build12-s25 na E i codex-odbior-13-s25 na D. Do tego czasu zachować. Nie uruchamiano Unity, visual-qa ani testów GIS. Zmiana dotyczy tylko raportu.
