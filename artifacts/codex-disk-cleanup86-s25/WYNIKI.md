# Porządki na dyskach 24.12.2026 • codex-disk-cleanup86-s25

Pomiar końcowy 04:13:57, main d7ad080ebd. GB dziesiętne. Równoległe operacje zmieniały stan dysków.

Dysk | Przed GB | Po GB | Zmiana wolnego GB | Usunięte pliki GB
---|---:|---:|---:|---:
C | 61,271 | 49,586 | -11,685 | 0,000
D | 69,494 | 76,863 | 7,369 | 0,000
E | 78,115 | 81,984 | 3,869 | 6,301

Usunięto tylko E:\kamion-wt\codex-disk-cleanup85-s25 (6 301 093 810 B, exit=0, czyste, merge-base --is-ancestor zwróciło 0). Po DryRun wykonano rmwt.ps1 i git worktree prune. Zniknięcie potwierdzone. W oknie operacji E zyskał 6 393 085 952 B. Gałęzie zachowano.

uv cache prune nie znalazł zbędnych wpisów. Brak cli-try*.log powyżej 50 MiB. Nie usuwano osobno cache w aktywnych, chronionych ani niescalonych katalogach. Brak D:\kamion-archive i D:\kamion-backup. Nie uruchamiano Unity, QA ani testów GIS. Zmiana dotyczy tylko raportu.

## Decyzje lidera

- Pilne C poniżej 50 GB. Po odbiorze sprawdzić możliwość przeniesienia archiwalnych artefaktów i Library win-build. Pozostawiono wszystkie chronione produkty.
- C .claude/worktrees/codex-game-triage126-s25 bez rejestracji, exit=0, niescalony. Najpierw przegląd i scalenie.
- D codex-dwie-usterki-widoku-s25 zniknął z rejestru podczas pracy innych procesów. Przy kontroli pozostały alias i katalog z dist oraz artifacts. Figuruje w merge-skip.txt. Sprawdzić odbiór produktów i zakończenie równoległego sprzątania przed usunięciem pozostałości.

## Pomiary przed usunięciem

Rozmiary logiczne, bez przechodzenia przez linki. Uwzględniono fizyczne cele aliasów C. Skan w ruchu odnotował 3 błędy odczytu, więc wyniki mogą być zaniżone. Library jest częścią worktree. Surowe pomiary w scan.csv i extra.csv obok raportu lidera.

### D:\kamion-wt — do 30 największych

Katalog | GB
---|---:
D:\kamion-wt\codex-publikacja13-s25 | 27,148011
D:\kamion-wt\codex-dwie-usterki-widoku-s25 | 15,364567
D:\kamion-wt\codex-ktl-q15-ladowanie-s25 | 11,464601
D:\kamion-wt\codex-ktl-odbior-unity-s25 | 11,281089
D:\kamion-wt\codex-siatki-pomiar-s25 | 10,201688
D:\kamion-wt\codex-ktl-q5-19-s25 | 9,395794
D:\kamion-wt\tile-podlaskie-067-106-r2-s25 | 7,373053
D:\kamion-wt\tile-podlaskie-079-085-r2-s25 | 7,331982
D:\kamion-wt\tile-podlaskie-063-107-r2-s25 | 7,176157
D:\kamion-wt\mistral-zdjecia-kafli-b-s25 | 6,311821
D:\kamion-wt\mistral-zdjecia-kafli-c-s25 | 6,308799
D:\kamion-wt\mistral-zdjecia-kafli-a-s25 | 6,300976
D:\kamion-wt\codex-ktl-eksport-001-s25 | 6,129625
D:\kamion-wt\codex-g91-b6703-s25 | 6,078098
D:\kamion-wt\codex-g56-b3201-s25 | 5,815172
D:\kamion-wt\codex-post12-integ4-s25 | 4,754038
D:\kamion-wt\codex-post12-integ3-s25 | 4,746411
D:\kamion-wt\codex-przenies-galezie-s25 | 0,000000

### C:\kamion-wt — do 30 największych

Katalog | GB
---|---:
C:\kamion-wt\codex-szersze-drogi-s25 | 21,089098
C:\kamion-wt\codex-ktl-profile-drog-s25 | 8,353264
C:\kamion-wt\tile-podlaskie-062-099-s25 | 8,025496
C:\kamion-wt\tile-podlaskie-088-151-s25 | 7,753422
C:\kamion-wt\tile-podlaskie-062-099-r2-s25 | 7,633204
C:\kamion-wt\codex-petla-fix-01-s25 | 6,736592
C:\kamion-wt\codex-ktl-q11-las-szwy-s25 | 6,317332
C:\kamion-wt\codex-playmode-ktl-s25 | 6,312411
C:\kamion-wt\codex-szerokosci-reszta-s25 | 6,307006
C:\kamion-wt\codex-disk-cleanup86-s25 | 6,301678
C:\kamion-wt\codex-odbior-kursow-s25 | 6,300903
C:\kamion-wt\codex-etap3-plan-s25 | 6,131402
C:\kamion-wt\tile-podlaskie-104-151-r2-s25 | 6,062054
C:\kamion-wt\codex-g80-b5601-s25 | 6,054945
C:\kamion-wt\tile-podlaskie-069-118-s25 | 6,004944
C:\kamion-wt\codex-g70-b4614-s25 | 5,985836
C:\kamion-wt\codex-g63-b3907-s25 | 5,890431
C:\kamion-wt\codex-g63-b3903-s25 | 5,880098

### C:\Users\matma\Documents\Claude\kamion\.claude\worktrees — do 30 największych

Katalog | GB
---|---:
REPO\.claude\worktrees\win-build | 67,416577
REPO\.claude\worktrees\agent-a492e5af856a32ed3 | 11,823904
REPO\.claude\worktrees\mistral-runnery-net-s25 | 10,318042
REPO\.claude\worktrees\agent-a1e9a7a0a869fb425 | 8,484100
REPO\.claude\worktrees\tile-podlaskie-090-138-s25 | 7,965310
REPO\.claude\worktrees\tile-dk65-grajewo-22-s25 | 7,385310
REPO\.claude\worktrees\tile-dk65-grajewo-23-s25 | 6,894483
REPO\.claude\worktrees\mistral-waskie-drogi-pomiar-s25 | 6,802027
REPO\.claude\worktrees\mistral-domy-na-drodze-s25 | 6,765897
REPO\.claude\worktrees\mistral-place-odbioru-s25 | 6,343106
REPO\.claude\worktrees\helium-starty-ofert-s25 | 6,316810
REPO\.claude\worktrees\helium-ktl-droga-teren-s25 | 6,304151
REPO\.claude\worktrees\mistral-limity-tras-s25 | 6,303298
REPO\.claude\worktrees\helium-strzalki-pasow-s25 | 6,302650
REPO\.claude\worktrees\helium-znaki-miejsca-s25 | 6,301089
REPO\.claude\worktrees\mistral-zatrzymania-obrazu-s25 | 6,300981
REPO\.claude\worktrees\mistral-start-kursu-przeglad-s25 | 6,300909
REPO\.claude\worktrees\helium-ktl-092-092-s25 | 6,300539
REPO\.claude\worktrees\helium-znaki-naprawa-s25 | 6,299322
REPO\.claude\worktrees\mistral-znaki-poprawki-s25 | 6,298309
REPO\.claude\worktrees\mistral-znaki-oferty-s25 | 6,298125
REPO\.claude\worktrees\mistral-szerokosc-poprawki2-s25 | 6,298096
REPO\.claude\worktrees\mistral-szerokosc-poprawki-s25 | 6,297684
REPO\.claude\worktrees\helium-dzialki-szybkosc-s25 | 6,297349
REPO\.claude\worktrees\helium-budynki-na-jezdni-s25 | 6,297276
REPO\.claude\worktrees\opus-przeglad-dzialki-s25 | 6,297228
REPO\.claude\worktrees\grok-przeglad-tekstury-s25 | 6,296119
REPO\.claude\worktrees\mistral-backlog-stan-s25 | 6,284654
REPO\.claude\worktrees\codex-ktl-eksport-036-s25 | 6,243752
REPO\.claude\worktrees\codex-ktl-eksport-040-s25 | 6,243751

### E:\kamion-wt — do 30 największych

Katalog | GB
---|---:
E:\kamion-wt\build12-s25 | 203,835877
E:\kamion-wt\codex-oferty-przebudowa-s25 | 57,927824
E:\kamion-wt\codex-ktl-q13-player-s25 | 17,610071
E:\kamion-wt\codex-grajewo-build-s25 | 13,514791
E:\kamion-wt\codex-ktl-q16-zimny-start-s25 | 13,182724
E:\kamion-wt\codex-ktl-q14-knyszyn-s25 | 11,462648
E:\kamion-wt\codex-ktl-q12-obraz-s25 | 8,768774
E:\kamion-wt\codex-main-unity4-s25 | 8,661166
E:\kamion-wt\tile-podlaskie-089-153-s25 | 7,896502
E:\kamion-wt\tile-podlaskie-091-136-s25 | 7,744861
E:\kamion-wt\codex-siatki-wspolne-s25 | 6,314508
E:\kamion-wt\codex-slepe-pasy-s25 | 6,307431
E:\kamion-wt\codex-disk-cleanup85-s25 | 6,301094
E:\kamion-wt\codex-kafle-komplet-s25 | 6,300972
E:\kamion-wt\codex-ktl-luki-naprawa-s25 | 6,280340
E:\kamion-wt\codex-ktl-eksport-027-s25 | 6,225421
E:\kamion-wt\codex-g71-b4703-s25 | 5,991964
E:\kamion-wt\codex-g11-polskie-nazwy-s25 | 4,949317
E:\kamion-wt\grok-odczyt | 2,015780
E:\kamion-wt\codex-place-odbioru-s25 | 0,000000
E:\kamion-wt\codex-podlasie-produkty54-s25 | 0,000000

### C:\Users\matma\Documents\Claude\kamion\artifacts — do 30 największych

Katalog | GB
---|---:
REPO\artifacts\codex-oferty-przebudowa-s25 | 29,113304
REPO\artifacts\codex-kafle-przebudowa12-s25 | 13,501689
REPO\artifacts\codex-dw669-publikacja-s25 | 4,934759
REPO\artifacts\codex-main-unity-s25 | 4,586379
REPO\artifacts\codex-przeglad-szerokosci3-s25 | 3,157479
REPO\artifacts\codex-siatki-integracja-s25 | 2,880471
REPO\artifacts\codex-bramy-dw669-s25 | 2,428900
REPO\artifacts\codex-main-unity2-s25 | 2,418451
REPO\artifacts\codex-petla-odbior3-s25 | 2,224296
REPO\artifacts\codex-limity-predkosci-s25 | 1,825286
REPO\artifacts\codex-tekstury-wspolne-s25 | 1,074990
REPO\artifacts\tile-podlaskie-115-077-s25 | 0,978972
REPO\artifacts\codex-ktl-q10-odbior-s25 | 0,903917
REPO\artifacts\codex-ktl-q5-02-s25 | 0,756773
REPO\artifacts\codex-dojazd-do-doku-s25 | 0,755180
REPO\artifacts\codex-siatki-pomiar-s25 | 0,723663
REPO\artifacts\tile-podlaskie-097-122-r2-s25 | 0,646678
REPO\artifacts\tile-podlaskie-072-101-s25 | 0,494979
REPO\artifacts\tile-podlaskie-086-136-s25 | 0,478765
REPO\artifacts\codex-main-unity4-s25 | 0,389615
REPO\artifacts\codex-ktl-q4-05-s25 | 0,366550
REPO\artifacts\lead-s25 | 0,354350
REPO\artifacts\codex-grajewo-naprawa-s25 | 0,314141
REPO\artifacts\codex-ktl-q15-ladowanie-s25 | 0,233357
REPO\artifacts\codex-disk-cleanup73-s25 | 0,214014
REPO\artifacts\codex-truck-merge-s25 | 0,208673
REPO\artifacts\neon-paving-s24-out | 0,206380
REPO\artifacts\fields2-s24 | 0,206299
REPO\artifacts\codex-odbior-g39-g41-s25 | 0,202978
REPO\artifacts\neon-farfield-s24 | 0,198532

### Library — do 30 największych

Katalog | GB
---|---:
E:\kamion-wt\build12-s25 | 48,942055
REPO\.claude\worktrees\win-build | 18,830891
D:\kamion-wt\codex-dwie-usterki-widoku-s25 | 3,504892
REPO\.claude\worktrees\agent-a492e5af856a32ed3 | 2,878327
E:\kamion-wt\codex-main-unity4-s25 | 2,313926
REPO\.claude\worktrees\agent-a1e9a7a0a869fb425 | 0,580965
C:\kamion-wt\codex-playmode-ktl-s25 | 0,006883

## Niescalone gałęzie lokalne z exit — 223, w tym 219 z kodem 0

Kod zakończenia dotyczy CLI. Przed scaleniem potrzebny jest przegląd wyniku.

Gałąź | exit
---|---:
codex-b092-s25 | 0
codex-b092fix-s25 | 0
codex-b103-s25 | 0
codex-b106-s25 | 0
codex-b113-s25 | 0
codex-b113fix-s25 | 0
codex-b116-s25 | 0
codex-b116fix-s25 | 0
codex-b131-s25 | 0
codex-b134-s25 | 0
codex-b135-s25 | 0
codex-b135fix-s25 | 0
codex-b136-s25 | 0
codex-b136fix-s25 | 0
codex-b137-s25 | 0
codex-b137fix-s25 | 0
codex-b138-s25 | 0
codex-b139-s25 | 0
codex-b141-s25 | 0
codex-b142-s25 | 0
codex-b144-s25 | 0
codex-b146-s25 | 0
codex-b147-s25 | 0
codex-b152-s25 | 0
codex-b153-s25 | 0
codex-b154-s25 | 0
codex-b155-s25 | 0
codex-b155fix-s25 | 0
codex-b156-s25 | 0
codex-b156fix-s25 | 0
codex-b157-s25 | 0
codex-b157fix-s25 | 0
codex-b158-s25 | 0
codex-b158fix-s25 | 0
codex-b162-s25 | 0
codex-b163-s25 | 0
codex-b165-s25 | 0
codex-b165fix-s25 | 0
codex-b167-s25 | 0
codex-b168-s25 | 0
codex-b169-s25 | 0
codex-b169fix-s25 | 0
codex-b170-s25 | 0
codex-b171-s25 | 0
codex-b171fix-s25 | 0
codex-b172-s25 | 0
codex-b173-s25 | 0
codex-b174-s25 | 0
codex-b175-s25 | 0
codex-b176-s25 | 0
codex-b177-s25 | 0
codex-b181-s25 | 0
codex-b186-s25 | 0
codex-b188-s25 | 0
codex-b189-s25 | 0
codex-b189fix-s25 | 0
codex-b190-s25 | 0
codex-b191-s25 | 0
codex-b192-s25 | 0
codex-b193-s25 | 0
codex-b194-s25 | 0
codex-b195-s25 | 0
codex-b195fix-s25 | 0
codex-b196-s25 | 0
codex-b197-s25 | 0
codex-b198-s25 | 0
codex-b199-s25 | 0
codex-b199fix-s25 | 0
codex-b200-s25 | 0
codex-b201-s25 | 0
codex-b206-s25 | 0
codex-b207-s25 | 0
codex-b208-s25 | 0
codex-b209-s25 | 0
codex-b210-s25 | 0
codex-b211-s25 | 0
codex-b212-s25 | 0
codex-b213-s25 | 0
codex-b229-s25 | 0
codex-b231-s25 | 0
codex-b234-s25 | 0
codex-b239-s25 | 0
codex-b240-s25 | 0
codex-b241-s25 | 0
codex-b243-s25 | 0
codex-b246-s25 | 0
codex-b247-s25 | 0
codex-b249-s25 | 0
codex-b250-s25 | 0
codex-b252-s25 | 0
codex-b254-s25 | 0
codex-b255-s25 | 0
codex-b256-s25 | 0
codex-b257-s25 | 0
codex-b258-s25 | 0
codex-b259-s25 | 0
codex-b260-s25 | 0
codex-b261-s25 | 0
codex-b262-s25 | 0
codex-b263-s25 | 0
codex-b264-s25 | 0
codex-b266-s25 | 0
codex-b267-s25 | 0
codex-b268-s25 | 0
codex-b269-s25 | 0
codex-b270-s25 | 0
codex-b271-s25 | 0
codex-b272-s25 | 0
codex-b455-s25 | 0
codex-b549-s25 | 0
codex-b551-s25 | 0
codex-b556-s25 | 0
codex-etap3-plan-s25 | 0
codex-g11-polskie-nazwy-s25 | 0
codex-g121-b9712-s25 | 0
codex-g50-b2609-s25 | 0
codex-g51-b2701-s25 | 0
codex-g51-b2702-s25 | 0
codex-g51-b2715-s25 | 0
codex-g54-b3001-s25 | 0
codex-g56-b3201-s25 | 0
codex-g56-b3207-s25 | 0
codex-g56-b3210-s25 | 0
codex-g56-b3214-s25 | 0
codex-g63-b3903-s25 | 0
codex-g63-b3907-s25 | 0
codex-g70-b4614-s25 | 0
codex-g71-b4703-s25 | 0
codex-g80-b5601-s25 | 0
codex-g91-b6703-s25 | 0
codex-game-triage126-s25 | 0
codex-grajewo-build-s25 | 0
codex-ktl-eksport-001-s25 | 0
codex-ktl-eksport-002-s25 | 0
codex-ktl-eksport-004-s25 | 0
codex-ktl-eksport-007-s25 | 0
codex-ktl-eksport-008-s25 | 0
codex-ktl-eksport-010-s25 | 0
codex-ktl-eksport-012-s25 | 0
codex-ktl-eksport-014-s25 | 0
codex-ktl-eksport-016-s25 | 0
codex-ktl-eksport-018-s25 | 0
codex-ktl-eksport-020-s25 | 0
codex-ktl-eksport-027-s25 | 0
codex-ktl-eksport-030-s25 | 0
codex-ktl-eksport-031-s25 | 0
codex-ktl-eksport-032-s25 | 0
codex-ktl-eksport-033-s25 | 0
codex-ktl-eksport-034-s25 | 0
codex-ktl-eksport-035-s25 | 0
codex-ktl-eksport-036-s25 | 0
codex-ktl-eksport-037-s25 | 0
codex-ktl-eksport-038-s25 | 0
codex-ktl-eksport-039-s25 | 0
codex-ktl-eksport-040-s25 | 0
codex-ktl-eksport-042-s25 | 0
codex-ktl-luki-naprawa-s25 | 1
codex-ktl-odbior-unity-s25 | 0
codex-ktl-profile-drog-s25 | 0
codex-ktl-q11-las-szwy-s25 | 0
codex-ktl-q12-obraz-s25 | 0
codex-ktl-q13-player-s25 | 0
codex-ktl-q14-knyszyn-s25 | 0
codex-ktl-q15-ladowanie-s25 | 0
codex-ktl-q16-zimny-start-s25 | 0
codex-ktl-q5-19-s25 | 0
codex-oferty-przebudowa-s25 | 0
codex-petla-fix-01-s25 | 0
codex-place-odbioru-s25 | 0
codex-playmode-ktl-s25 | 0
codex-podlasie-produkty56-s25 | 0
codex-post12-integ-s25 | 0
codex-post12-integ2-s25 | 0
codex-post12-integ3-s25 | 0
codex-post12-integ4-s25 | 0
codex-przeglad-galezi-s25 | 0
codex-publikacja13-s25 | 0
codex-rozwidlenia-znak-s25 | 0
codex-siatki-pomiar-s25 | 0
codex-siatki-wspolne-s25 | 0
codex-szerokosci-reszta-s25 | 0
codex-szersze-drogi-s25 | 0
codex-tykocin-obrys-s25 | 0
grok-przeglad-tekstury-s25 | 0
helium-budynki-na-jezdni-s25 | 0
helium-dzialki-szybkosc-s25 | 0
helium-ktl-092-092-s25 | 0
helium-ktl-droga-teren-s25 | 0
helium-starty-ofert-s25 | 0
helium-strzalki-pasow-s25 | 0
helium-znaki-miejsca-s25 | 0
helium-znaki-naprawa-s25 | 0
mistral-backlog-stan-s25 | 0
mistral-domy-na-drodze-s25 | 0
mistral-limity-tras-s25 | 0
mistral-place-odbioru-s25 | 0
mistral-review-integration2-s25 | 0
mistral-review-w20-vqa-s25 | 0
mistral-runnery-net-s25 | 0
mistral-start-kursu-przeglad-s25 | 0
mistral-szerokosc-poprawki-s25 | 0
mistral-szerokosc-poprawki2-s25 | 0
mistral-waskie-drogi-pomiar-s25 | 0
mistral-zatrzymania-obrazu-s25 | 0
mistral-zdjecia-kafli-a-s25 | 0
mistral-zdjecia-kafli-b-s25 | 0
mistral-zdjecia-kafli-c-s25 | 0
mistral-znaki-oferty-s25 | 3
mistral-znaki-poprawki-s25 | 0
opus-przeglad-dzialki-s25 | 3
tile-dk65-grajewo-22-s25 | 0
tile-dk65-grajewo-23-s25 | 3
tile-podlaskie-062-099-r2-s25 | 0
tile-podlaskie-062-099-s25 | 0
tile-podlaskie-063-107-r2-s25 | 0
tile-podlaskie-067-106-r2-s25 | 0
tile-podlaskie-069-118-s25 | 0
tile-podlaskie-079-085-r2-s25 | 0
tile-podlaskie-088-151-s25 | 0
tile-podlaskie-089-153-s25 | 0
tile-podlaskie-090-138-s25 | 0
tile-podlaskie-091-136-s25 | 0
tile-podlaskie-104-151-r2-s25 | 0
