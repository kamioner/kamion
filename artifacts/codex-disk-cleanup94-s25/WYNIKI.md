# Porządki 24.12.2026

| Dysk | Wolne na początku, GiB |
|---|---:|
| C | 46,62 |
| D | 45,78 |
| E | 73,00 |

## Kontrola przed usuwaniem

Wykryłem niezależne procesy usuwania na E. Procesy Git 27468 i 18160 od 11:33:11 usuwały chroniony codex-oferty-przebudowa-s25. Moje zlecenie ruszyło o 11:38. PID 41256 usuwał codex-podlasie-produkty62-s25. Próba git worktree prune -n -v wskazała także chronioną rejestrację. Nie wykonuję globalnego prune przy takim wyniku.

## Scalone worktree

Sprawdziłem listy z lead-s25, pliki p i p2 w lokalizacjach tymczasowych, dokument przejęcia lidera oraz cli.status. Dla codex-disk-cleanup92-s25 próba rmwt.ps1 -DryRun wskazała katalog na E i alias, właściwe wywołanie odmówiło z powodu braku .git. Następnie rejestracje obu scalonych katalogów zniknęły poza moim procesem. Nie odtwarzałem wpisów. Gałęzie zostawiłem.

## Osierocone katalogi

- Usunąłem E:\kamion-wt\codex-disk-cleanup92-s25 i alias. Rozmiar 1 697 473 573 B. Zweryfikowałem exit=0, merge-base --is-ancestor względem main, brak wpisu Git, pliku .git, aktywnego procesu z nazwą zadania i wewnętrznych linków.
- Usunąłem pozostałość E:\kamion-wt\codex-podlasie-produkty62-s25 i alias po tych samych kontrolach. Zmierzyłem 4 334 357 168 B bezpośrednio przed usunięciem. Niescalony codex-game-triage126-s25 pozostawiłem mimo braku rejestracji.

Po zniknięciu wpisów ponowiłem próbę prune. Wynik był pusty, więc uruchomiłem git worktree prune. Nie usunąłem żadnej gałęzi.

## Cache i logi

uv cache prune nie znalazł zbędnych wpisów. Nie znalazłem __pycache__ ani .pytest_cache do usunięcia. Trzy zagnieżdżone Library w artifacts kopii roboczych q15-ladowanie, publikacja13 i q14-knyszyn zawierały .meta. Pozostawiłem je. Podczas skanu cache zniknął katalog codex-podlasie-produkty63-s25. Główne Library należały do chronionych lub działających zleceń. W skanowanych katalogach brak cli-try*.log powyżej 50 MiB, więc nie powstały ZIP-y.

## Inwentaryzacja rozpoczęta przed sprzątaniem

Rozmiary logiczne w GiB bez przechodzenia przez junctiony i dowiązania. Pomiar trwał równolegle z cudzymi operacjami, więc wiersze pochodzą z różnych chwil. Library wchodzi w rozmiar worktree. W skanie 116 katalogów worktree uwzględniłem też fizyczne ścieżki C:\kamion-wt. Dla 5994 katalogów artifacts pominąłem linki oraz build11-s25, build12-s25, record, codex-redo-runner-s25 i codex-plac-magazynu-s25.

### Największe katalogi — razem

| GiB | Katalog |
|---:|---|
| 189,837 | `E:\kamion-wt\build12-s25` |
| 62,787 | `REPO\.claude\worktrees\win-build` |
| 45,581 | `E:\kamion-wt\build12-s25\game\Library` |
| 40,822 | `D:\kamion-wt\codex-kafle-poprawki-s25` |
| 37,661 | `E:\kamion-wt\codex-kafle-komplet-s25` |
| 27,248 | `C:\kamion-wt\codex-kafle-ogon-s25` |
| 25,284 | `D:\kamion-wt\codex-publikacja13-s25` |
| 17,538 | `REPO\.claude\worktrees\win-build\game\Library` |
| 16,401 | `E:\kamion-wt\codex-ktl-q13-player-s25` |
| 12,587 | `E:\kamion-wt\codex-grajewo-build-s25` |
| 12,574 | `REPO\artifacts\codex-kafle-przebudowa12-s25` |
| 12,277 | `E:\kamion-wt\codex-ktl-q16-zimny-start-s25` |
| 11,012 | `REPO\.claude\worktrees\agent-a492e5af856a32ed3` |
| 10,677 | `D:\kamion-wt\codex-ktl-q15-ladowanie-s25` |
| 10,675 | `E:\kamion-wt\codex-ktl-q14-knyszyn-s25` |
| 10,506 | `D:\kamion-wt\codex-ktl-odbior-unity-s25` |
| 9,605 | `REPO\.claude\worktrees\mistral-runnery-net-s25` |
| 9,501 | `D:\kamion-wt\codex-siatki-pomiar-s25` |
| 8,751 | `D:\kamion-wt\codex-ktl-q5-19-s25` |
| 8,167 | `E:\kamion-wt\codex-ktl-q12-obraz-s25` |
| 7,901 | `REPO\.claude\worktrees\agent-a1e9a7a0a869fb425` |
| 7,780 | `C:\kamion-wt\codex-ktl-profile-drog-s25` |
| 7,474 | `C:\kamion-wt\tile-podlaskie-062-099-s25` |
| 7,418 | `REPO\.claude\worktrees\tile-podlaskie-090-138-s25` |
| 7,354 | `E:\kamion-wt\tile-podlaskie-089-153-s25` |
| 7,221 | `C:\kamion-wt\tile-podlaskie-088-151-s25` |
| 7,213 | `E:\kamion-wt\tile-podlaskie-091-136-s25` |
| 7,109 | `C:\kamion-wt\tile-podlaskie-062-099-r2-s25` |
| 6,878 | `REPO\.claude\worktrees\tile-dk65-grajewo-22-s25` |
| 6,867 | `D:\kamion-wt\tile-podlaskie-067-106-r2-s25` |

### Największe katalogi — C

| GiB | Katalog |
|---:|---|
| 62,787 | `REPO\.claude\worktrees\win-build` |
| 27,248 | `C:\kamion-wt\codex-kafle-ogon-s25` |
| 11,012 | `REPO\.claude\worktrees\agent-a492e5af856a32ed3` |
| 9,605 | `REPO\.claude\worktrees\mistral-runnery-net-s25` |
| 7,901 | `REPO\.claude\worktrees\agent-a1e9a7a0a869fb425` |
| 7,780 | `C:\kamion-wt\codex-ktl-profile-drog-s25` |
| 7,474 | `C:\kamion-wt\tile-podlaskie-062-099-s25` |
| 7,418 | `REPO\.claude\worktrees\tile-podlaskie-090-138-s25` |
| 7,221 | `C:\kamion-wt\tile-podlaskie-088-151-s25` |
| 7,109 | `C:\kamion-wt\tile-podlaskie-062-099-r2-s25` |
| 6,878 | `REPO\.claude\worktrees\tile-dk65-grajewo-22-s25` |
| 6,421 | `REPO\.claude\worktrees\tile-dk65-grajewo-23-s25` |
| 6,335 | `REPO\.claude\worktrees\mistral-waskie-drogi-pomiar-s25` |
| 6,301 | `REPO\.claude\worktrees\mistral-domy-na-drodze-s25` |
| 6,274 | `C:\kamion-wt\codex-petla-fix-01-s25` |
| 5,907 | `REPO\.claude\worktrees\mistral-place-odbioru-s25` |
| 5,883 | `C:\kamion-wt\codex-ktl-q11-las-szwy-s25` |
| 5,883 | `REPO\.claude\worktrees\helium-starty-ofert-s25` |
| 5,871 | `REPO\.claude\worktrees\helium-ktl-droga-teren-s25` |
| 5,870 | `REPO\.claude\worktrees\mistral-limity-tras-s25` |
| 5,870 | `REPO\.claude\worktrees\helium-strzalki-pasow-s25` |
| 5,868 | `REPO\.claude\worktrees\helium-znaki-miejsca-s25` |
| 5,868 | `REPO\.claude\worktrees\mistral-zatrzymania-obrazu-s25` |
| 5,868 | `REPO\.claude\worktrees\mistral-start-kursu-przeglad-s25` |
| 5,868 | `C:\kamion-wt\codex-odbior-kursow-s25` |
| 5,868 | `REPO\.claude\worktrees\helium-ktl-092-092-s25` |
| 5,867 | `REPO\.claude\worktrees\helium-znaki-naprawa-s25` |
| 5,866 | `REPO\.claude\worktrees\mistral-znaki-poprawki-s25` |
| 5,866 | `REPO\.claude\worktrees\mistral-znaki-oferty-s25` |
| 5,866 | `REPO\.claude\worktrees\mistral-szerokosc-poprawki2-s25` |

### Największe katalogi — D

| GiB | Katalog |
|---:|---|
| 40,822 | `D:\kamion-wt\codex-kafle-poprawki-s25` |
| 25,284 | `D:\kamion-wt\codex-publikacja13-s25` |
| 10,677 | `D:\kamion-wt\codex-ktl-q15-ladowanie-s25` |
| 10,506 | `D:\kamion-wt\codex-ktl-odbior-unity-s25` |
| 9,501 | `D:\kamion-wt\codex-siatki-pomiar-s25` |
| 8,751 | `D:\kamion-wt\codex-ktl-q5-19-s25` |
| 6,867 | `D:\kamion-wt\tile-podlaskie-067-106-r2-s25` |
| 6,828 | `D:\kamion-wt\tile-podlaskie-079-085-r2-s25` |
| 6,683 | `D:\kamion-wt\tile-podlaskie-063-107-r2-s25` |
| 5,878 | `D:\kamion-wt\mistral-zdjecia-kafli-b-s25` |
| 5,876 | `D:\kamion-wt\mistral-zdjecia-kafli-c-s25` |
| 5,869 | `D:\kamion-wt\codex-disk-cleanup94-s25` |
| 5,868 | `D:\kamion-wt\mistral-zdjecia-kafli-a-s25` |
| 5,709 | `D:\kamion-wt\codex-ktl-eksport-001-s25` |
| 5,660 | `D:\kamion-wt\codex-g91-b6703-s25` |
| 5,416 | `D:\kamion-wt\codex-g56-b3201-s25` |
| 4,428 | `D:\kamion-wt\codex-post12-integ4-s25` |
| 4,420 | `D:\kamion-wt\codex-post12-integ3-s25` |

### Największe katalogi — E

| GiB | Katalog |
|---:|---|
| 189,837 | `E:\kamion-wt\build12-s25` |
| 37,661 | `E:\kamion-wt\codex-kafle-komplet-s25` |
| 16,401 | `E:\kamion-wt\codex-ktl-q13-player-s25` |
| 12,587 | `E:\kamion-wt\codex-grajewo-build-s25` |
| 12,277 | `E:\kamion-wt\codex-ktl-q16-zimny-start-s25` |
| 10,675 | `E:\kamion-wt\codex-ktl-q14-knyszyn-s25` |
| 8,167 | `E:\kamion-wt\codex-ktl-q12-obraz-s25` |
| 7,354 | `E:\kamion-wt\tile-podlaskie-089-153-s25` |
| 7,213 | `E:\kamion-wt\tile-podlaskie-091-136-s25` |
| 5,881 | `E:\kamion-wt\codex-siatki-wspolne-s25` |
| 5,874 | `E:\kamion-wt\codex-slepe-pasy-s25` |
| 5,869 | `E:\kamion-wt\codex-podlasie-produkty62-s25` |
| 5,849 | `E:\kamion-wt\codex-ktl-luki-naprawa-s25` |
| 5,798 | `E:\kamion-wt\codex-ktl-eksport-027-s25` |
| 5,580 | `E:\kamion-wt\codex-g71-b4703-s25` |
| 5,495 | `E:\kamion-wt\codex-oferty-przebudowa-s25` |
| 4,609 | `E:\kamion-wt\codex-g11-polskie-nazwy-s25` |
| 1,877 | `E:\kamion-wt\grok-odczyt` |
| 1,581 | `E:\kamion-wt\codex-disk-cleanup92-s25` |
| 0,449 | `E:\kamion-wt\codex-podlasie-produkty63-s25` |

### Największe katalogi — art

| GiB | Katalog |
|---:|---|
| 12,574 | `REPO\artifacts\codex-kafle-przebudowa12-s25` |
| 4,596 | `REPO\artifacts\codex-dw669-publikacja-s25` |
| 4,271 | `REPO\artifacts\codex-main-unity-s25` |
| 2,941 | `REPO\artifacts\codex-przeglad-szerokosci3-s25` |
| 2,683 | `REPO\artifacts\codex-siatki-integracja-s25` |
| 2,572 | `REPO\artifacts\codex-main-unity4-s25` |
| 2,262 | `REPO\artifacts\codex-bramy-dw669-s25` |
| 2,252 | `REPO\artifacts\codex-main-unity2-s25` |
| 2,072 | `REPO\artifacts\codex-petla-odbior3-s25` |
| 1,700 | `REPO\artifacts\codex-limity-predkosci-s25` |
| 1,001 | `REPO\artifacts\codex-tekstury-wspolne-s25` |
| 0,912 | `REPO\artifacts\tile-podlaskie-115-077-s25` |
| 0,842 | `REPO\artifacts\codex-ktl-q10-odbior-s25` |
| 0,705 | `REPO\artifacts\codex-ktl-q5-02-s25` |
| 0,703 | `REPO\artifacts\codex-dojazd-do-doku-s25` |
| 0,674 | `REPO\artifacts\codex-siatki-pomiar-s25` |
| 0,602 | `REPO\artifacts\tile-podlaskie-097-122-r2-s25` |
| 0,461 | `REPO\artifacts\tile-podlaskie-072-101-s25` |
| 0,446 | `REPO\artifacts\tile-podlaskie-086-136-s25` |
| 0,341 | `REPO\artifacts\codex-ktl-q4-05-s25` |
| 0,330 | `REPO\artifacts\lead-s25` |
| 0,293 | `REPO\artifacts\codex-grajewo-naprawa-s25` |
| 0,217 | `REPO\artifacts\codex-ktl-q15-ladowanie-s25` |
| 0,199 | `REPO\artifacts\codex-disk-cleanup73-s25` |
| 0,194 | `REPO\artifacts\codex-truck-merge-s25` |
| 0,192 | `REPO\artifacts\neon-paving-s24-out` |
| 0,192 | `REPO\artifacts\fields2-s24` |
| 0,189 | `REPO\artifacts\codex-odbior-g39-g41-s25` |
| 0,185 | `REPO\artifacts\neon-farfield-s24` |
| 0,184 | `REPO\artifacts\codex-b268-s25` |

### Największe katalogi — Library

| GiB | Katalog |
|---:|---|
| 45,581 | `E:\kamion-wt\build12-s25\game\Library` |
| 17,538 | `REPO\.claude\worktrees\win-build\game\Library` |
| 3,267 | `D:\kamion-wt\codex-kafle-poprawki-s25\game\Library` |
| 2,681 | `REPO\.claude\worktrees\agent-a492e5af856a32ed3\game\Library` |
| 0,541 | `REPO\.claude\worktrees\agent-a1e9a7a0a869fb425\game\Library` |

## Bilans końcowy

Pomiar 2026-12-24T13:33:04, GiB. Zmiana obejmuje wszystkie procesy.

| Dysk | Przed | Po | Zmiana |
|---|---:|---:|---:|
| C | 46,62 | 77,91 | 31,29 |
| D | 45,78 | 45,02 | -0,76 |
| E | 73,00 | 89,56 | 16,56 |

Usunąłem dwa osierocone katalogi na E i ich aliasy, łącznie 6 031 830 741 B (6,03 GB, 5,62 GiB logicznie). Brak D:\kamion-archive i D:\kamion-backup pod wskazanymi ścieżkami. Bez zmian gry, testów GIS, Unity i visual-qa. W commitach tylko raport. STATUS.md pozostaje lokalny.

## Decyzje lidera

1. Pilnie sprawdzić kopie prywatnych produktów codex-oferty-przebudowa-s25. Pod koniec nie było już fizycznego katalogu na E. Gałąź pozostała. Sprawdzić również codex-szersze-drogi-s25, którego katalog na C przestał być widoczny podczas pomiaru.
2. Na D ocenić wynik codex-publikacja13-s25 (25,28 GiB logicznie). Po odbiorze i scaleniu ponownie sprawdzić ochronę i uruchomić rmwt.ps1 -DryRun. Na C przejrzeć zakończone gałęzie z rankingu. Zweryfikować prywatne wyniki przed usuwaniem.

## Niescalone gałęzie z końcowym exit — 224

Według git branch --no-merged main i ostatniego wiersza cli.status. Sukces procesu dla 220 gałęzi. Pozostałe wymagają sprawdzenia błędu. Lista obejmuje również gałęzie bez worktree.

- codex-b092-s25 (exit=0)
- codex-b092fix-s25 (exit=0)
- codex-b103-s25 (exit=0)
- codex-b106-s25 (exit=0)
- codex-b113-s25 (exit=0)
- codex-b113fix-s25 (exit=0)
- codex-b116-s25 (exit=0)
- codex-b116fix-s25 (exit=0)
- codex-b131-s25 (exit=0)
- codex-b134-s25 (exit=0)
- codex-b135-s25 (exit=0)
- codex-b135fix-s25 (exit=0)
- codex-b136-s25 (exit=0)
- codex-b136fix-s25 (exit=0)
- codex-b137-s25 (exit=0)
- codex-b137fix-s25 (exit=0)
- codex-b138-s25 (exit=0)
- codex-b139-s25 (exit=0)
- codex-b141-s25 (exit=0)
- codex-b142-s25 (exit=0)
- codex-b144-s25 (exit=0)
- codex-b146-s25 (exit=0)
- codex-b147-s25 (exit=0)
- codex-b152-s25 (exit=0)
- codex-b153-s25 (exit=0)
- codex-b154-s25 (exit=0)
- codex-b155-s25 (exit=0)
- codex-b155fix-s25 (exit=0)
- codex-b156-s25 (exit=0)
- codex-b156fix-s25 (exit=0)
- codex-b157-s25 (exit=0)
- codex-b157fix-s25 (exit=0)
- codex-b158-s25 (exit=0)
- codex-b158fix-s25 (exit=0)
- codex-b162-s25 (exit=0)
- codex-b163-s25 (exit=0)
- codex-b165-s25 (exit=0)
- codex-b165fix-s25 (exit=0)
- codex-b167-s25 (exit=0)
- codex-b168-s25 (exit=0)
- codex-b169-s25 (exit=0)
- codex-b169fix-s25 (exit=0)
- codex-b170-s25 (exit=0)
- codex-b171-s25 (exit=0)
- codex-b171fix-s25 (exit=0)
- codex-b172-s25 (exit=0)
- codex-b173-s25 (exit=0)
- codex-b174-s25 (exit=0)
- codex-b175-s25 (exit=0)
- codex-b176-s25 (exit=0)
- codex-b177-s25 (exit=0)
- codex-b181-s25 (exit=0)
- codex-b186-s25 (exit=0)
- codex-b188-s25 (exit=0)
- codex-b189-s25 (exit=0)
- codex-b189fix-s25 (exit=0)
- codex-b190-s25 (exit=0)
- codex-b191-s25 (exit=0)
- codex-b192-s25 (exit=0)
- codex-b193-s25 (exit=0)
- codex-b194-s25 (exit=0)
- codex-b195-s25 (exit=0)
- codex-b195fix-s25 (exit=0)
- codex-b196-s25 (exit=0)
- codex-b197-s25 (exit=0)
- codex-b198-s25 (exit=0)
- codex-b199-s25 (exit=0)
- codex-b199fix-s25 (exit=0)
- codex-b200-s25 (exit=0)
- codex-b201-s25 (exit=0)
- codex-b206-s25 (exit=0)
- codex-b207-s25 (exit=0)
- codex-b208-s25 (exit=0)
- codex-b209-s25 (exit=0)
- codex-b210-s25 (exit=0)
- codex-b211-s25 (exit=0)
- codex-b212-s25 (exit=0)
- codex-b213-s25 (exit=0)
- codex-b229-s25 (exit=0)
- codex-b231-s25 (exit=0)
- codex-b234-s25 (exit=0)
- codex-b239-s25 (exit=0)
- codex-b240-s25 (exit=0)
- codex-b241-s25 (exit=0)
- codex-b243-s25 (exit=0)
- codex-b246-s25 (exit=0)
- codex-b247-s25 (exit=0)
- codex-b249-s25 (exit=0)
- codex-b250-s25 (exit=0)
- codex-b252-s25 (exit=0)
- codex-b254-s25 (exit=0)
- codex-b255-s25 (exit=0)
- codex-b256-s25 (exit=0)
- codex-b257-s25 (exit=0)
- codex-b258-s25 (exit=0)
- codex-b259-s25 (exit=0)
- codex-b260-s25 (exit=0)
- codex-b261-s25 (exit=0)
- codex-b262-s25 (exit=0)
- codex-b263-s25 (exit=0)
- codex-b264-s25 (exit=0)
- codex-b266-s25 (exit=0)
- codex-b267-s25 (exit=0)
- codex-b268-s25 (exit=0)
- codex-b269-s25 (exit=0)
- codex-b270-s25 (exit=0)
- codex-b271-s25 (exit=0)
- codex-b272-s25 (exit=0)
- codex-b455-s25 (exit=0)
- codex-b549-s25 (exit=0)
- codex-b551-s25 (exit=0)
- codex-b556-s25 (exit=0)
- codex-etap3-plan-s25 (exit=0)
- codex-g11-polskie-nazwy-s25 (exit=0)
- codex-g121-b9712-s25 (exit=0)
- codex-g50-b2609-s25 (exit=0)
- codex-g51-b2701-s25 (exit=0)
- codex-g51-b2702-s25 (exit=0)
- codex-g51-b2715-s25 (exit=0)
- codex-g54-b3001-s25 (exit=0)
- codex-g56-b3201-s25 (exit=0)
- codex-g56-b3207-s25 (exit=0)
- codex-g56-b3210-s25 (exit=0)
- codex-g56-b3214-s25 (exit=0)
- codex-g63-b3903-s25 (exit=0)
- codex-g63-b3907-s25 (exit=0)
- codex-g70-b4614-s25 (exit=0)
- codex-g71-b4703-s25 (exit=0)
- codex-g80-b5601-s25 (exit=0)
- codex-g91-b6703-s25 (exit=0)
- codex-game-triage126-s25 (exit=0)
- codex-grajewo-build-s25 (exit=0)
- codex-kafle-ogon-s25 (exit=0)
- codex-ktl-eksport-001-s25 (exit=0)
- codex-ktl-eksport-002-s25 (exit=0)
- codex-ktl-eksport-004-s25 (exit=0)
- codex-ktl-eksport-007-s25 (exit=0)
- codex-ktl-eksport-008-s25 (exit=0)
- codex-ktl-eksport-010-s25 (exit=0)
- codex-ktl-eksport-012-s25 (exit=0)
- codex-ktl-eksport-014-s25 (exit=0)
- codex-ktl-eksport-016-s25 (exit=0)
- codex-ktl-eksport-018-s25 (exit=0)
- codex-ktl-eksport-020-s25 (exit=0)
- codex-ktl-eksport-027-s25 (exit=0)
- codex-ktl-eksport-030-s25 (exit=0)
- codex-ktl-eksport-031-s25 (exit=0)
- codex-ktl-eksport-032-s25 (exit=0)
- codex-ktl-eksport-033-s25 (exit=0)
- codex-ktl-eksport-034-s25 (exit=0)
- codex-ktl-eksport-035-s25 (exit=0)
- codex-ktl-eksport-036-s25 (exit=0)
- codex-ktl-eksport-037-s25 (exit=0)
- codex-ktl-eksport-038-s25 (exit=0)
- codex-ktl-eksport-039-s25 (exit=0)
- codex-ktl-eksport-040-s25 (exit=0)
- codex-ktl-eksport-042-s25 (exit=0)
- codex-ktl-luki-naprawa-s25 (exit=1)
- codex-ktl-odbior-unity-s25 (exit=0)
- codex-ktl-profile-drog-s25 (exit=0)
- codex-ktl-q11-las-szwy-s25 (exit=0)
- codex-ktl-q12-obraz-s25 (exit=0)
- codex-ktl-q13-player-s25 (exit=0)
- codex-ktl-q14-knyszyn-s25 (exit=0)
- codex-ktl-q15-ladowanie-s25 (exit=0)
- codex-ktl-q16-zimny-start-s25 (exit=0)
- codex-ktl-q5-19-s25 (exit=0)
- codex-oferty-przebudowa-s25 (exit=0)
- codex-petla-fix-01-s25 (exit=0)
- codex-place-odbioru-s25 (exit=0)
- codex-playmode-ktl-s25 (exit=0)
- codex-podlasie-produkty66-s25 (exit=0)
- codex-post12-integ-s25 (exit=0)
- codex-post12-integ2-s25 (exit=0)
- codex-post12-integ3-s25 (exit=0)
- codex-post12-integ4-s25 (exit=0)
- codex-przeglad-galezi-s25 (exit=0)
- codex-publikacja13-s25 (exit=0)
- codex-rozwidlenia-znak-s25 (exit=0)
- codex-siatki-pomiar-s25 (exit=0)
- codex-siatki-wspolne-s25 (exit=0)
- codex-slepe-pasy-s25 (exit=0)
- codex-szerokosci-reszta-s25 (exit=0)
- codex-tykocin-obrys-s25 (exit=0)
- grok-przeglad-tekstury-s25 (exit=0)
- helium-budynki-na-jezdni-s25 (exit=0)
- helium-dzialki-szybkosc-s25 (exit=0)
- helium-ktl-092-092-s25 (exit=0)
- helium-ktl-droga-teren-s25 (exit=0)
- helium-starty-ofert-s25 (exit=0)
- helium-strzalki-pasow-s25 (exit=0)
- helium-znaki-miejsca-s25 (exit=0)
- helium-znaki-naprawa-s25 (exit=0)
- mistral-backlog-stan-s25 (exit=0)
- mistral-domy-na-drodze-s25 (exit=0)
- mistral-limity-tras-s25 (exit=0)
- mistral-place-odbioru-s25 (exit=0)
- mistral-review-integration2-s25 (exit=0)
- mistral-review-w20-vqa-s25 (exit=0)
- mistral-runnery-net-s25 (exit=0)
- mistral-start-kursu-przeglad-s25 (exit=0)
- mistral-szerokosc-poprawki-s25 (exit=0)
- mistral-szerokosc-poprawki2-s25 (exit=0)
- mistral-waskie-drogi-pomiar-s25 (exit=0)
- mistral-zatrzymania-obrazu-s25 (exit=0)
- mistral-zdjecia-kafli-a-s25 (exit=0)
- mistral-zdjecia-kafli-b-s25 (exit=0)
- mistral-zdjecia-kafli-c-s25 (exit=0)
- mistral-znaki-oferty-s25 (exit=3)
- mistral-znaki-poprawki-s25 (exit=0)
- opus-przeglad-dzialki-s25 (exit=3)
- tile-dk65-grajewo-22-s25 (exit=0)
- tile-dk65-grajewo-23-s25 (exit=3)
- tile-podlaskie-062-099-r2-s25 (exit=0)
- tile-podlaskie-062-099-s25 (exit=0)
- tile-podlaskie-063-107-r2-s25 (exit=0)
- tile-podlaskie-067-106-r2-s25 (exit=0)
- tile-podlaskie-069-118-s25 (exit=0)
- tile-podlaskie-079-085-r2-s25 (exit=0)
- tile-podlaskie-088-151-s25 (exit=0)
- tile-podlaskie-089-153-s25 (exit=0)
- tile-podlaskie-090-138-s25 (exit=0)
- tile-podlaskie-091-136-s25 (exit=0)
- tile-podlaskie-104-151-r2-s25 (exit=0)
