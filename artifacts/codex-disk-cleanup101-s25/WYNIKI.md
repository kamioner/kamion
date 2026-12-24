# Porządki 24.12.2026 • codex-disk-cleanup101-s25

Wolne miejsce w GB dziesiętnych. Zmiany obejmują równoległą pracę. Odzysk z tego zadania 0 GB.

| Dysk | Przed | Po | Zmiana |
|---|---:|---:|---:|
| C | 81.164 | 74.746 | -6.418 |
| D | 48.335 | 48.334 | -0.001 |
| E | 80.223 | 79.824 | -0.399 |

Nie znaleziono zakończonych i scalonych worktree do usunięcia. Lista usuniętych pusta. Git branch --merged main, ostatni wpis cli.status, kolejki i ochrona lidera sprawdzone. Dwa grok są zablokowane w Git. Poza rejestrem pozostały chronione oferty, szersze drogi i Dojlidy oraz codex-game-triage126-s25 (exit=0, merge-base --is-ancestor względem main zwrócił 1). Brak D:/kamion-archive i D:/kamion-backup.

uv cache prune nie znalazł zbędnych wpisów. Brak cli-try*.log powyżej 50 MB. Brak dostępnych Library, Temp, obj i __pycache__. Automatyczna kontrola odrzuciła rekurencyjne usunięcie dwóch .pytest_cache poza bieżącym worktree (komunikat blocked by policy). Pozostało po 7158 B w codex-podlasie-produkty75-s25 i 76-s25.

## Decyzja lidera

Na D: codex-kafle-poprawki-s25 (43,84 GB) ma started. Po odbiorze sprawdzić możliwość scalenia codex-publikacja13-s25 (27,15 GB) i obu post12-integ3/4 (łącznie 9,50 GB). Rozmiary logiczne. Sprawdzić również pozostałości triage126. Następna komenda po przeglądzie wyników i scaleniu:

    git merge-base --is-ancestor codex-publikacja13-s25 main

## Pomiary przed • do 30 największych w każdej grupie

Bajty logiczne, bez przechodzenia przez wewnętrzne dowiązania. Library wchodzi w rozmiar worktree. Fizyczne cele aliasów liczone raz.

### WT (115)

    203835876722  E:\kamion-wt\build12-s25
    67416577007  C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build
    51360391324  E:\kamion-wt\codex-kafle-komplet-s25
    43837250394  D:\kamion-wt\codex-kafle-poprawki-s25
    27148010786  D:\kamion-wt\codex-publikacja13-s25
    26394291124  C:\kamion-wt\codex-kafle-ogon-s25
    17671282780  E:\kamion-wt\codex-odbior-nowe-kafle-s25
    17610071335  E:\kamion-wt\codex-ktl-q13-player-s25
    13514791240  E:\kamion-wt\codex-grajewo-build-s25
    13182723510  E:\kamion-wt\codex-ktl-q16-zimny-start-s25
    11823904239  C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3
    11464600980  D:\kamion-wt\codex-ktl-q15-ladowanie-s25
    11462648331  E:\kamion-wt\codex-ktl-q14-knyszyn-s25
    11281089181  D:\kamion-wt\codex-ktl-odbior-unity-s25
    10313738798  C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25
    10201688213  D:\kamion-wt\codex-siatki-pomiar-s25
    9395793987  D:\kamion-wt\codex-ktl-q5-19-s25
    8768774499  E:\kamion-wt\codex-ktl-q12-obraz-s25
    8484099738  C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425
    8353264366  C:\kamion-wt\codex-ktl-profile-drog-s25
    8025496209  C:\kamion-wt\tile-podlaskie-062-099-s25
    7965309538  C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-090-138-s25
    7896502484  E:\kamion-wt\tile-podlaskie-089-153-s25
    7753422125  C:\kamion-wt\tile-podlaskie-088-151-s25
    7744861082  E:\kamion-wt\tile-podlaskie-091-136-s25
    7633204314  C:\kamion-wt\tile-podlaskie-062-099-r2-s25
    7385309905  C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-22-s25
    7373052649  D:\kamion-wt\tile-podlaskie-067-106-r2-s25
    7331982281  D:\kamion-wt\tile-podlaskie-079-085-r2-s25
    7176156930  D:\kamion-wt\tile-podlaskie-063-107-r2-s25

### Library (13)

    48942055242  E:\kamion-wt\build12-s25\game\Library
    18830890837  C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build\game\Library
    3507716135  D:\kamion-wt\codex-kafle-poprawki-s25\game\Library
    2950586045  E:\kamion-wt\codex-kafle-komplet-s25\artifacts\q\game\Library
    2878327423  C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3\game\Library
    580964730  C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425\game\Library
    6882529  E:\kamion-wt\codex-odbior-nowe-kafle-s25\artifacts\q\game\Library
    6882529  E:\kamion-wt\codex-ktl-q16-zimny-start-s25\artifacts\iso\game\Library
    6882529  E:\kamion-wt\codex-ktl-q14-knyszyn-s25\artifacts\iso\game\Library
    6882529  D:\kamion-wt\codex-publikacja13-s25\artifacts\q\game\Library
    6882529  D:\kamion-wt\codex-ktl-q15-ladowanie-s25\artifacts\iso\game\Library
    6882529  C:\kamion-wt\codex-ktl-profile-drog-s25\artifacts\iso\game\Library
    6882529  C:\kamion-wt\codex-kafle-ogon-s25\artifacts\q\game\Library

### artifacts (6013)

    13501689189  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-kafle-przebudowa12-s25
    4934759050  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-dw669-publikacja-s25
    4586379175  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity-s25
    3157478954  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-przeglad-szerokosci3-s25
    2880471309  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-siatki-integracja-s25
    2761734775  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity4-s25
    2428900286  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-bramy-dw669-s25
    2418450573  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity2-s25
    2224296065  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-petla-odbior3-s25
    1825286419  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-limity-predkosci-s25
    1257366594  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-nowe-kafle-s25
    1074990269  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-tekstury-wspolne-s25
    978972491  C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-115-077-s25
    903916986  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q10-odbior-s25
    756773313  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q5-02-s25
    755179880  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-dojazd-do-doku-s25
    723663019  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-siatki-pomiar-s25
    646677935  C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-097-122-r2-s25
    494978893  C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-072-101-s25
    478764540  C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-086-136-s25
    366550408  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q4-05-s25
    354362687  C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25
    314141204  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-grajewo-naprawa-s25
    233356927  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q15-ladowanie-s25
    214013621  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-disk-cleanup73-s25
    208673016  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-truck-merge-s25
    206379960  C:\Users\matma\Documents\Claude\kamion\artifacts\neon-paving-s24-out
    206299015  C:\Users\matma\Documents\Claude\kamion\artifacts\fields2-s24
    202977956  C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-g39-g41-s25
    198531550  C:\Users\matma\Documents\Claude\kamion\artifacts\neon-farfield-s24

## Niescalone gałęzie z exit= (227)

Dopasowanie po nazwie lokalnej gałęzi i katalogu artefaktów. Kod inny niż zero wymaga sprawdzenia.

    codex-b092-s25  exit=0 2026-12-03T21:24:57
    codex-b092fix-s25  exit=0 2026-12-03T22:27:07
    codex-b103-s25  exit=0 2026-12-03T21:23:58
    codex-b106-s25  exit=0 2026-12-03T21:23:22
    codex-b113-s25  exit=0 2026-12-03T21:26:00
    codex-b113fix-s25  exit=0 2026-12-03T22:25:57
    codex-b116-s25  exit=0 2026-12-03T21:25:45
    codex-b116fix-s25  exit=0 2026-12-03T22:25:32
    codex-b131-s25  exit=0 2026-12-03T21:31:01
    codex-b134-s25  exit=0 2026-12-03T21:46:08
    codex-b135-s25  exit=0 2026-12-03T21:39:06
    codex-b135fix-s25  exit=0 2026-12-03T22:30:11
    codex-b136-s25  exit=0 2026-12-03T21:46:06
    codex-b136fix-s25  exit=0 2026-12-03T22:41:30
    codex-b137-s25  exit=0 2026-12-03T21:51:44
    codex-b137fix-s25  exit=0 2026-12-03T23:06:51
    codex-b138-s25  exit=0 2026-12-03T21:38:08
    codex-b139-s25  exit=0 2026-12-03T21:51:23
    codex-b141-s25  exit=0 2026-12-03T21:46:45
    codex-b142-s25  exit=0 2026-12-03T21:49:45
    codex-b144-s25  exit=0 2026-12-03T21:48:49
    codex-b146-s25  exit=0 2026-12-03T21:38:22
    codex-b147-s25  exit=0 2026-12-03T21:48:30
    codex-b152-s25  exit=0 2026-12-03T21:52:14
    codex-b153-s25  exit=0 2026-12-03T21:54:35
    codex-b154-s25  exit=0 2026-12-03T22:27:41
    codex-b155-s25  exit=0 2026-12-03T22:29:53
    codex-b155fix-s25  exit=0 2026-12-03T23:04:32
    codex-b156-s25  exit=0 2026-12-03T22:31:38
    codex-b156fix-s25  exit=0 2026-12-03T23:53:52
    codex-b157-s25  exit=0 2026-12-03T22:30:10
    codex-b157fix-s25  exit=0 2026-12-03T23:05:30
    codex-b158-s25  exit=0 2026-12-03T22:33:13
    codex-b158fix-s25  exit=0 2026-12-03T23:53:07
    codex-b162-s25  exit=0 2026-12-03T22:28:21
    codex-b163-s25  exit=0 2026-12-03T22:30:41
    codex-b165-s25  exit=0 2026-12-03T22:34:25
    codex-b165fix-s25  exit=0 2026-12-03T23:55:29
    codex-b167-s25  exit=0 2026-12-03T22:39:46
    codex-b168-s25  exit=0 2026-12-03T22:39:05
    codex-b169-s25  exit=0 2026-12-03T22:28:57
    codex-b169fix-s25  exit=0 2026-12-03T23:06:31
    codex-b170-s25  exit=0 2026-12-03T22:33:19
    codex-b171-s25  exit=0 2026-12-03T22:29:08
    codex-b171fix-s25  exit=0 2026-12-03T23:06:06
    codex-b172-s25  exit=0 2026-12-03T22:36:20
    codex-b173-s25  exit=0 2026-12-03T22:33:06
    codex-b174-s25  exit=0 2026-12-03T23:08:09
    codex-b175-s25  exit=0 2026-12-03T23:09:56
    codex-b176-s25  exit=0 2026-12-03T23:09:21
    codex-b177-s25  exit=0 2026-12-03T23:09:47
    codex-b181-s25  exit=0 2026-12-03T23:15:47
    codex-b186-s25  exit=0 2026-12-03T23:28:15
    codex-b188-s25  exit=0 2026-12-03T23:13:09
    codex-b189-s25  exit=0 2026-12-03T23:13:52
    codex-b189fix-s25  exit=0 2026-12-03T23:54:55
    codex-b190-s25  exit=0 2026-12-03T23:10:19
    codex-b191-s25  exit=0 2026-12-03T23:23:45
    codex-b192-s25  exit=0 2026-12-03T23:24:02
    codex-b193-s25  exit=0 2026-12-03T23:23:55
    codex-b194-s25  exit=0 2026-12-03T23:54:40
    codex-b195-s25  exit=0 2026-12-03T23:55:40
    codex-b195fix-s25  exit=0 2026-12-04T00:54:00
    codex-b196-s25  exit=0 2026-12-03T23:58:02
    codex-b197-s25  exit=0 2026-12-03T23:58:15
    codex-b198-s25  exit=0 2026-12-04T00:01:09
    codex-b199-s25  exit=0 2026-12-04T00:00:52
    codex-b199fix-s25  exit=0 2026-12-04T00:52:55
    codex-b200-s25  exit=0 2026-12-04T00:04:39
    codex-b201-s25  exit=0 2026-12-04T00:03:20
    codex-b206-s25  exit=0 2026-12-03T23:58:17
    codex-b207-s25  exit=0 2026-12-04T00:06:58
    codex-b208-s25  exit=0 2026-12-04T00:13:19
    codex-b209-s25  exit=0 2026-12-04T00:15:10
    codex-b210-s25  exit=0 2026-12-04T00:15:17
    codex-b211-s25  exit=0 2026-12-04T00:11:49
    codex-b212-s25  exit=0 2026-12-04T00:15:30
    codex-b213-s25  exit=0 2026-12-04T00:13:39
    codex-b229-s25  exit=0 2026-12-04T00:38:43
    codex-b231-s25  exit=0 2026-12-04T00:48:42
    codex-b234-s25  exit=0 2026-12-04T01:29:27
    codex-b239-s25  exit=0 2026-12-04T01:38:43
    codex-b240-s25  exit=0 2026-12-04T01:40:17
    codex-b241-s25  exit=0 2026-12-04T01:36:51
    codex-b243-s25  exit=0 2026-12-04T01:34:55
    codex-b246-s25  exit=0 2026-12-04T01:39:28
    codex-b247-s25  exit=0 2026-12-04T01:41:23
    codex-b249-s25  exit=0 2026-12-04T01:40:58
    codex-b250-s25  exit=0 2026-12-04T01:41:32
    codex-b252-s25  exit=0 2026-12-04T01:42:34
    codex-b254-s25  exit=0 2026-12-04T02:07:30
    codex-b255-s25  exit=0 2026-12-04T02:13:52
    codex-b256-s25  exit=0 2026-12-04T02:05:07
    codex-b257-s25  exit=0 2026-12-04T02:12:13
    codex-b258-s25  exit=0 2026-12-04T02:14:42
    codex-b259-s25  exit=0 2026-12-04T02:17:44
    codex-b260-s25  exit=0 2026-12-04T02:03:43
    codex-b261-s25  exit=0 2026-12-04T02:02:10
    codex-b262-s25  exit=0 2026-12-04T02:13:50
    codex-b263-s25  exit=0 2026-12-04T02:20:17
    codex-b264-s25  exit=0 2026-12-04T02:14:09
    codex-b266-s25  exit=0 2026-12-04T01:59:32
    codex-b267-s25  exit=0 2026-12-04T02:06:28
    codex-b268-s25  exit=0 2026-12-04T02:16:29
    codex-b269-s25  exit=0 2026-12-04T02:18:08
    codex-b270-s25  exit=0 2026-12-04T02:23:17
    codex-b271-s25  exit=0 2026-12-04T02:28:46
    codex-b272-s25  exit=0 2026-12-04T02:22:40
    codex-b455-s25  exit=0 2026-12-05T01:52:51
    codex-b549-s25  exit=0 2026-12-06T04:57:27
    codex-b551-s25  exit=0 2026-12-06T05:25:54
    codex-b556-s25  exit=0 2026-12-06T06:53:38
    codex-disk-cleanup100-s25  exit=0 2026-12-24T17:55:58
    codex-etap3-plan-s25  exit=0 2026-12-19T19:06:15
    codex-g11-polskie-nazwy-s25  exit=0 2026-12-12T14:57:09
    codex-g121-b9712-s25  exit=0 2026-12-19T20:07:14
    codex-g50-b2609-s25  exit=0 2026-12-17T08:10:21
    codex-g51-b2701-s25  exit=0 2026-12-17T08:25:46
    codex-g51-b2702-s25  exit=0 2026-12-17T08:26:31
    codex-g51-b2715-s25  exit=0 2026-12-17T08:36:45
    codex-g54-b3001-s25  exit=0 2026-12-17T11:27:53
    codex-g56-b3201-s25  exit=0 2026-12-17T14:30:01
    codex-g56-b3207-s25  exit=0 2026-12-17T14:43:14
    codex-g56-b3210-s25  exit=0 2026-12-17T14:46:15
    codex-g56-b3214-s25  exit=0 2026-12-17T14:49:19
    codex-g63-b3903-s25  exit=0 2026-12-17T23:10:03
    codex-g63-b3907-s25  exit=0 2026-12-17T23:15:37
    codex-g70-b4614-s25  exit=0 2026-12-18T11:08:50
    codex-g71-b4703-s25  exit=0 2026-12-18T11:33:42
    codex-g80-b5601-s25  exit=0 2026-12-18T18:57:10
    codex-g91-b6703-s25  exit=0 2026-12-19T02:25:38
    codex-game-triage126-s25  exit=0 2026-12-19T20:18:19
    codex-grajewo-build-s25  exit=0 2026-12-22T03:01:51
    codex-kafle-ogon-s25  exit=0 2026-12-24T13:12:20
    codex-ktl-eksport-001-s25  exit=0 2026-12-20T00:06:13
    codex-ktl-eksport-002-s25  exit=0 2026-12-20T00:30:15
    codex-ktl-eksport-004-s25  exit=0 2026-12-19T23:23:49
    codex-ktl-eksport-007-s25  exit=0 2026-12-19T23:18:43
    codex-ktl-eksport-008-s25  exit=0 2026-12-20T00:23:48
    codex-ktl-eksport-010-s25  exit=0 2026-12-19T23:36:54
    codex-ktl-eksport-012-s25  exit=0 2026-12-20T08:54:07
    codex-ktl-eksport-014-s25  exit=0 2026-12-20T08:55:13
    codex-ktl-eksport-016-s25  exit=0 2026-12-20T08:59:16
    codex-ktl-eksport-018-s25  exit=0 2026-12-20T08:53:35
    codex-ktl-eksport-020-s25  exit=0 2026-12-20T08:55:02
    codex-ktl-eksport-027-s25  exit=0 2026-12-20T10:20:42
    codex-ktl-eksport-030-s25  exit=0 2026-12-20T10:36:59
    codex-ktl-eksport-031-s25  exit=0 2026-12-20T11:04:39
    codex-ktl-eksport-032-s25  exit=0 2026-12-20T11:12:05
    codex-ktl-eksport-033-s25  exit=0 2026-12-20T11:05:19
    codex-ktl-eksport-034-s25  exit=0 2026-12-20T11:05:41
    codex-ktl-eksport-035-s25  exit=0 2026-12-20T11:08:57
    codex-ktl-eksport-036-s25  exit=0 2026-12-20T11:20:55
    codex-ktl-eksport-037-s25  exit=0 2026-12-20T11:21:22
    codex-ktl-eksport-038-s25  exit=0 2026-12-20T11:20:42
    codex-ktl-eksport-039-s25  exit=0 2026-12-20T11:21:29
    codex-ktl-eksport-040-s25  exit=0 2026-12-20T11:27:23
    codex-ktl-eksport-042-s25  exit=0 2026-12-20T11:36:39
    codex-ktl-luki-naprawa-s25  exit=1 2026-12-22T03:43:38
    codex-ktl-odbior-unity-s25  exit=0 2026-12-21T13:31:52
    codex-ktl-profile-drog-s25  exit=0 2026-12-23T16:15:10
    codex-ktl-q11-las-szwy-s25  exit=0 2026-12-22T19:07:44
    codex-ktl-q12-obraz-s25  exit=0 2026-12-22T20:47:45
    codex-ktl-q13-player-s25  exit=0 2026-12-23T00:11:47
    codex-ktl-q14-knyszyn-s25  exit=0 2026-12-23T01:19:38
    codex-ktl-q15-ladowanie-s25  exit=0 2026-12-23T03:35:52
    codex-ktl-q16-zimny-start-s25  exit=0 2026-12-23T10:47:54
    codex-ktl-q5-19-s25  exit=0 2026-12-21T15:26:34
    codex-odbior-nowe-kafle-s25  exit=0 2026-12-24T17:40:44
    codex-oferty-przebudowa-s25  exit=0 2026-12-24T03:18:06
    codex-petla-fix-01-s25  exit=0 2026-12-20T12:35:39
    codex-place-odbioru-s25  exit=0 2026-12-23T23:13:16
    codex-playmode-ktl-s25  exit=0 2026-12-23T23:11:33
    codex-podlasie-produkty75-s25  exit=0 2026-12-24T17:52:09
    codex-podlasie-produkty76-s25  exit=0 2026-12-24T18:14:47
    codex-post12-integ-s25  exit=0 2026-12-03T23:15:56
    codex-post12-integ2-s25  exit=0 2026-12-04T00:52:24
    codex-post12-integ3-s25  exit=0 2026-12-04T03:30:48
    codex-post12-integ4-s25  exit=0 2026-12-04T05:34:49
    codex-przeglad-galezi-s25  exit=0 2026-12-23T22:55:19
    codex-publikacja13-s25  exit=0 2026-12-23T03:59:23
    codex-rozwidlenia-znak-s25  exit=0 2026-12-23T22:56:29
    codex-siatki-pomiar-s25  exit=0 2026-12-22T13:01:23
    codex-siatki-wspolne-s25  exit=0 2026-12-22T08:32:17
    codex-slepe-pasy-s25  exit=0 2026-12-24T04:26:41
    codex-szerokosci-reszta-s25  exit=0 2026-12-23T23:19:37
    codex-tykocin-obrys-s25  exit=0 2026-12-23T22:54:53
    grok-przeglad-tekstury-s25  exit=0 2026-12-22T07:52:36
    helium-budynki-na-jezdni-s25  exit=0 2026-12-22T16:02:40
    helium-dzialki-szybkosc-s25  exit=0 2026-12-22T15:40:56
    helium-ktl-092-092-s25  exit=0 2026-12-23T08:01:52
    helium-ktl-droga-teren-s25  exit=0 2026-12-23T02:06:32
    helium-starty-ofert-s25  exit=0 2026-12-23T07:58:53
    helium-strzalki-pasow-s25  exit=0 2026-12-23T07:58:48
    helium-znaki-miejsca-s25  exit=0 2026-12-22T23:38:57
    helium-znaki-naprawa-s25  exit=0 2026-12-23T00:28:27
    mistral-backlog-stan-s25  exit=0 2026-12-22T04:10:41
    mistral-domy-na-drodze-s25  exit=0 2026-12-23T03:48:10
    mistral-limity-tras-s25  exit=0 2026-12-23T08:16:41
    mistral-place-odbioru-s25  exit=0 2026-12-23T11:21:04
    mistral-review-integration2-s25  exit=0 2026-12-02T22:11:57
    mistral-review-w20-vqa-s25  exit=0 2026-12-02T20:18:32
    mistral-runnery-net-s25  exit=0 2026-12-21T23:52:52
    mistral-start-kursu-przeglad-s25  exit=0 2026-12-23T08:52:55
    mistral-szerokosc-poprawki-s25  exit=0 2026-12-22T19:38:44
    mistral-szerokosc-poprawki2-s25  exit=0 2026-12-22T21:16:42
    mistral-waskie-drogi-pomiar-s25  exit=0 2026-12-23T15:47:54
    mistral-zatrzymania-obrazu-s25  exit=0 2026-12-23T16:48:40
    mistral-zdjecia-kafli-a-s25  exit=0 2026-12-23T21:13:21
    mistral-zdjecia-kafli-b-s25  exit=0 2026-12-23T21:12:00
    mistral-zdjecia-kafli-c-s25  exit=0 2026-12-23T21:37:34
    mistral-znaki-oferty-s25  exit=3 2026-12-22T21:20:37
    mistral-znaki-poprawki-s25  exit=0 2026-12-22T23:14:00
    opus-przeglad-dzialki-s25  exit=3 2026-12-22T16:58:02
    tile-dk65-grajewo-22-s25  exit=0 2026-12-20T01:25:21
    tile-dk65-grajewo-23-s25  exit=3 2026-12-20T02:51:05
    tile-podlaskie-062-099-r2-s25  exit=0 2026-12-18T23:33:29
    tile-podlaskie-062-099-s25  exit=0 2026-12-18T09:28:08
    tile-podlaskie-063-107-r2-s25  exit=0 2026-12-18T23:20:14
    tile-podlaskie-067-106-r2-s25  exit=0 2026-12-18T23:32:17
    tile-podlaskie-069-118-s25  exit=0 2026-12-18T12:33:34
    tile-podlaskie-079-085-r2-s25  exit=0 2026-12-18T23:41:20
    tile-podlaskie-088-151-s25  exit=0 2026-12-18T10:14:50
    tile-podlaskie-089-153-s25  exit=0 2026-12-18T09:40:41
    tile-podlaskie-090-138-s25  exit=0 2026-12-18T16:52:40
    tile-podlaskie-091-136-s25  exit=0 2026-12-18T18:23:06
    tile-podlaskie-104-151-r2-s25  exit=0 2026-12-19T00:02:59
