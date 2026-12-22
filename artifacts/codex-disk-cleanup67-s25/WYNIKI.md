# Porządki 22.12.2026 • codex-disk-cleanup67-s25

| Dysk | Wolne przed (GB) | Po (GB) | Zmiana netto (GB) |
|---|---:|---:|---:|
| C | 228,7655 | 233,7934 | 5,0280 |
| D | 148,1804 | 148,1804 | -0,0000 |
| E | 181,6435 | 181,0939 | -0,5496 |

Zmiany netto obejmują równoległe zapisy i usunięcia. Usunięto jeden worktree, wykonano git worktree prune, gałęzie zachowano. uv cache prune usunął 3905 plików (157,3 MiB). W skanie bez linków brak cli-try*.log powyżej 50 MiB. Nie usuwano cache z niescalonych, aktywnych lub chronionych worktree. Bez Unity, visual-qa i testów GIS, zmiana wyłącznie raportowa.

## Do decyzji lidera

- C: codex-game-triage126-s25 (0,483 GB) bez rejestracji, niescalony. Sprawdzić wynik przed usunięciem.
- E: codex-petla-odbior2-s25 (1,050 GB, w tym Library 0,555 GB) bez rejestracji, scalony. Proces pwsh 61376 odnosił się do katalogu, a PackageCache zawiera 8804 pliki .meta. Pozostawiono katalog i alias. Chroniony tile-bialystok-dojlidy-gorne-s25 pozostaje bez zmian.
- Najpierw sprawdzić różnice gałęzi z exit=0 przez git log main..NAZWA --oneline. Po odbiorze i scaleniu powtórzyć kwalifikację do rmwt. Kod wyjścia nie potwierdza jakości wyniku.

Pomiar przed sprzątaniem. GB dziesiętne, logiczne rozmiary plików bez przechodzenia przez linki wewnętrzne. Pomiar trwał podczas pracy innych procesów, więc obejmuje też katalogi później usunięte przez innych. Pełne dane w dirs.csv i before.csv obok kopii raportu. D:/kamion-archive i D:/kamion-backup nie istnieją pod wskazanymi ścieżkami.

## Worktree i pozostałości — do 30 największych

| GB | Katalog |
|---:|---|
| 203,836 | `E:\kamion-wt\build12-s25` |
| 67,417 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build` |
| 20,168 | `E:\kamion-wt\codex-petla-odbior3-s25` |
| 17,924 | `E:\kamion-wt\codex-tekstury-wspolne-s25` |
| 17,648 | `C:\kamion-wt\codex-grajewo-naprawa-s25` |
| 17,008 | `E:\kamion-wt\codex-grajewo-build-s25` |
| 14,810 | `E:\kamion-wt\codex-ktl-q9-wydajnosc-s25` |
| 11,824 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3` |
| 11,281 | `D:\kamion-wt\codex-ktl-odbior-unity-s25` |
| 10,318 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25` |
| 9,396 | `D:\kamion-wt\codex-ktl-q5-19-s25` |
| 9,005 | `C:\kamion-wt\codex-gis-testy-s25` |
| 8,484 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425` |
| 8,025 | `C:\kamion-wt\tile-podlaskie-062-099-s25` |
| 7,965 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-090-138-s25` |
| 7,897 | `E:\kamion-wt\tile-podlaskie-089-153-s25` |
| 7,753 | `C:\kamion-wt\tile-podlaskie-088-151-s25` |
| 7,745 | `E:\kamion-wt\tile-podlaskie-091-136-s25` |
| 7,633 | `C:\kamion-wt\tile-podlaskie-062-099-r2-s25` |
| 7,538 | `C:\kamion-wt\tile-podlaskie-068-116-s25` |
| 7,385 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-22-s25` |
| 7,373 | `D:\kamion-wt\tile-podlaskie-067-106-r2-s25` |
| 7,332 | `D:\kamion-wt\tile-podlaskie-079-085-r2-s25` |
| 7,176 | `D:\kamion-wt\tile-podlaskie-063-107-r2-s25` |
| 6,894 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-23-s25` |
| 6,737 | `C:\kamion-wt\codex-petla-fix-01-s25` |
| 6,296 | `D:\kamion-wt\codex-disk-cleanup67-s25` |
| 6,296 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-las-zasieg-s25` |
| 6,288 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\grok-woda-szew-s25` |
| 6,288 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-q10-04-poprawki-s25` |

## Artefakty — do 30 największych

| GB | Katalog |
|---:|---|
| 3,245 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-kafle-przebudowa12-s25` |
| 1,075 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-tekstury-wspolne-s25` |
| 0,979 | `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-115-077-s25` |
| 0,757 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q5-02-s25` |
| 0,647 | `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-097-122-r2-s25` |
| 0,495 | `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-072-101-s25` |
| 0,479 | `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-086-136-s25` |
| 0,367 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q4-05-s25` |
| 0,353 | `C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25` |
| 0,213 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-grajewo-naprawa-s25` |
| 0,209 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-truck-merge-s25` |
| 0,206 | `C:\Users\matma\Documents\Claude\kamion\artifacts\neon-paving-s24-out` |
| 0,206 | `C:\Users\matma\Documents\Claude\kamion\artifacts\fields2-s24` |
| 0,203 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-g39-g41-s25` |
| 0,199 | `C:\Users\matma\Documents\Claude\kamion\artifacts\neon-farfield-s24` |
| 0,198 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-b268-s25` |
| 0,196 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-g45-g47-s25` |
| 0,192 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-b975-s25` |
| 0,189 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-g42-g44-s25` |
| 0,188 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-g48-g50-s25` |
| 0,187 | `C:\Users\matma\Documents\Claude\kamion\artifacts\monument2-s24` |
| 0,186 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-pc-low-ab-s25` |
| 0,186 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-g51-g53-s25` |
| 0,181 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-g36-g38-s25` |
| 0,179 | `C:\Users\matma\Documents\Claude\kamion\artifacts\rut-far-s24` |
| 0,179 | `C:\Users\matma\Documents\Claude\kamion\artifacts\tykocin-plaza-s24` |
| 0,179 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-b978-s25` |
| 0,175 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-g21-s25` |
| 0,175 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-backlog-r305-s25` |
| 0,174 | `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-dash-items-s24` |

## game/Library wliczone w worktree — do 30 największych

| GB | Katalog |
|---:|---|
| 48,942 | `E:\kamion-wt\build12-s25` |
| 18,831 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build` |
| 5,363 | `E:\kamion-wt\codex-petla-odbior3-s25` |
| 3,994 | `E:\kamion-wt\codex-tekstury-wspolne-s25` |
| 3,622 | `E:\kamion-wt\codex-ktl-q9-wydajnosc-s25` |
| 3,493 | `E:\kamion-wt\codex-grajewo-build-s25` |
| 2,878 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3` |
| 0,581 | `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425` |
| 0,555 | `E:\kamion-wt\codex-petla-odbior2-s25` |


Usunięto przez rmwt.ps1 po dry-run i kontroli is-ancestor main — `C:/kamion-wt/codex-disk-cleanup66-s25`, 6 280 339 623 B, exit=1, czysty Git. Gałąź zachowana.

## Niescalone gałęzie z końcowym exit=0 (190), również bez worktree

- codex-audyt-k02-sprzatanie-s25 — exit=0 2026-12-20T10:00:50
- codex-b092-s25 — exit=0 2026-12-03T21:24:57
- codex-b092fix-s25 — exit=0 2026-12-03T22:27:07
- codex-b103-s25 — exit=0 2026-12-03T21:23:58
- codex-b106-s25 — exit=0 2026-12-03T21:23:22
- codex-b113-s25 — exit=0 2026-12-03T21:26:00
- codex-b113fix-s25 — exit=0 2026-12-03T22:25:57
- codex-b116-s25 — exit=0 2026-12-03T21:25:45
- codex-b116fix-s25 — exit=0 2026-12-03T22:25:32
- codex-b131-s25 — exit=0 2026-12-03T21:31:01
- codex-b134-s25 — exit=0 2026-12-03T21:46:08
- codex-b135-s25 — exit=0 2026-12-03T21:39:06
- codex-b135fix-s25 — exit=0 2026-12-03T22:30:11
- codex-b136-s25 — exit=0 2026-12-03T21:46:06
- codex-b136fix-s25 — exit=0 2026-12-03T22:41:30
- codex-b137-s25 — exit=0 2026-12-03T21:51:44
- codex-b137fix-s25 — exit=0 2026-12-03T23:06:51
- codex-b138-s25 — exit=0 2026-12-03T21:38:08
- codex-b139-s25 — exit=0 2026-12-03T21:51:23
- codex-b141-s25 — exit=0 2026-12-03T21:46:45
- codex-b142-s25 — exit=0 2026-12-03T21:49:45
- codex-b144-s25 — exit=0 2026-12-03T21:48:49
- codex-b146-s25 — exit=0 2026-12-03T21:38:22
- codex-b147-s25 — exit=0 2026-12-03T21:48:30
- codex-b152-s25 — exit=0 2026-12-03T21:52:14
- codex-b153-s25 — exit=0 2026-12-03T21:54:35
- codex-b154-s25 — exit=0 2026-12-03T22:27:41
- codex-b155-s25 — exit=0 2026-12-03T22:29:53
- codex-b155fix-s25 — exit=0 2026-12-03T23:04:32
- codex-b156-s25 — exit=0 2026-12-03T22:31:38
- codex-b156fix-s25 — exit=0 2026-12-03T23:53:52
- codex-b157-s25 — exit=0 2026-12-03T22:30:10
- codex-b157fix-s25 — exit=0 2026-12-03T23:05:30
- codex-b158-s25 — exit=0 2026-12-03T22:33:13
- codex-b158fix-s25 — exit=0 2026-12-03T23:53:07
- codex-b162-s25 — exit=0 2026-12-03T22:28:21
- codex-b163-s25 — exit=0 2026-12-03T22:30:41
- codex-b165-s25 — exit=0 2026-12-03T22:34:25
- codex-b165fix-s25 — exit=0 2026-12-03T23:55:29
- codex-b167-s25 — exit=0 2026-12-03T22:39:46
- codex-b168-s25 — exit=0 2026-12-03T22:39:05
- codex-b169-s25 — exit=0 2026-12-03T22:28:57
- codex-b169fix-s25 — exit=0 2026-12-03T23:06:31
- codex-b170-s25 — exit=0 2026-12-03T22:33:19
- codex-b171-s25 — exit=0 2026-12-03T22:29:08
- codex-b171fix-s25 — exit=0 2026-12-03T23:06:06
- codex-b172-s25 — exit=0 2026-12-03T22:36:20
- codex-b173-s25 — exit=0 2026-12-03T22:33:06
- codex-b174-s25 — exit=0 2026-12-03T23:08:09
- codex-b175-s25 — exit=0 2026-12-03T23:09:56
- codex-b176-s25 — exit=0 2026-12-03T23:09:21
- codex-b177-s25 — exit=0 2026-12-03T23:09:47
- codex-b181-s25 — exit=0 2026-12-03T23:15:47
- codex-b186-s25 — exit=0 2026-12-03T23:28:15
- codex-b188-s25 — exit=0 2026-12-03T23:13:09
- codex-b189-s25 — exit=0 2026-12-03T23:13:52
- codex-b189fix-s25 — exit=0 2026-12-03T23:54:55
- codex-b190-s25 — exit=0 2026-12-03T23:10:19
- codex-b191-s25 — exit=0 2026-12-03T23:23:45
- codex-b192-s25 — exit=0 2026-12-03T23:24:02
- codex-b193-s25 — exit=0 2026-12-03T23:23:55
- codex-b194-s25 — exit=0 2026-12-03T23:54:40
- codex-b195-s25 — exit=0 2026-12-03T23:55:40
- codex-b195fix-s25 — exit=0 2026-12-04T00:54:00
- codex-b196-s25 — exit=0 2026-12-03T23:58:02
- codex-b197-s25 — exit=0 2026-12-03T23:58:15
- codex-b198-s25 — exit=0 2026-12-04T00:01:09
- codex-b199-s25 — exit=0 2026-12-04T00:00:52
- codex-b199fix-s25 — exit=0 2026-12-04T00:52:55
- codex-b200-s25 — exit=0 2026-12-04T00:04:39
- codex-b201-s25 — exit=0 2026-12-04T00:03:20
- codex-b206-s25 — exit=0 2026-12-03T23:58:17
- codex-b207-s25 — exit=0 2026-12-04T00:06:58
- codex-b208-s25 — exit=0 2026-12-04T00:13:19
- codex-b209-s25 — exit=0 2026-12-04T00:15:10
- codex-b210-s25 — exit=0 2026-12-04T00:15:17
- codex-b211-s25 — exit=0 2026-12-04T00:11:49
- codex-b212-s25 — exit=0 2026-12-04T00:15:30
- codex-b213-s25 — exit=0 2026-12-04T00:13:39
- codex-b229-s25 — exit=0 2026-12-04T00:38:43
- codex-b231-s25 — exit=0 2026-12-04T00:48:42
- codex-b234-s25 — exit=0 2026-12-04T01:29:27
- codex-b239-s25 — exit=0 2026-12-04T01:38:43
- codex-b240-s25 — exit=0 2026-12-04T01:40:17
- codex-b241-s25 — exit=0 2026-12-04T01:36:51
- codex-b243-s25 — exit=0 2026-12-04T01:34:55
- codex-b246-s25 — exit=0 2026-12-04T01:39:28
- codex-b247-s25 — exit=0 2026-12-04T01:41:23
- codex-b249-s25 — exit=0 2026-12-04T01:40:58
- codex-b250-s25 — exit=0 2026-12-04T01:41:32
- codex-b252-s25 — exit=0 2026-12-04T01:42:34
- codex-b254-s25 — exit=0 2026-12-04T02:07:30
- codex-b255-s25 — exit=0 2026-12-04T02:13:52
- codex-b256-s25 — exit=0 2026-12-04T02:05:07
- codex-b257-s25 — exit=0 2026-12-04T02:12:13
- codex-b258-s25 — exit=0 2026-12-04T02:14:42
- codex-b259-s25 — exit=0 2026-12-04T02:17:44
- codex-b260-s25 — exit=0 2026-12-04T02:03:43
- codex-b261-s25 — exit=0 2026-12-04T02:02:10
- codex-b262-s25 — exit=0 2026-12-04T02:13:50
- codex-b263-s25 — exit=0 2026-12-04T02:20:17
- codex-b264-s25 — exit=0 2026-12-04T02:14:09
- codex-b266-s25 — exit=0 2026-12-04T01:59:32
- codex-b267-s25 — exit=0 2026-12-04T02:06:28
- codex-b268-s25 — exit=0 2026-12-04T02:16:29
- codex-b269-s25 — exit=0 2026-12-04T02:18:08
- codex-b270-s25 — exit=0 2026-12-04T02:23:17
- codex-b271-s25 — exit=0 2026-12-04T02:28:46
- codex-b272-s25 — exit=0 2026-12-04T02:22:40
- codex-b455-s25 — exit=0 2026-12-05T01:52:51
- codex-b549-s25 — exit=0 2026-12-06T04:57:27
- codex-b551-s25 — exit=0 2026-12-06T05:25:54
- codex-b556-s25 — exit=0 2026-12-06T06:53:38
- codex-etap3-plan-s25 — exit=0 2026-12-19T19:06:15
- codex-g11-polskie-nazwy-s25 — exit=0 2026-12-12T14:57:09
- codex-g121-b9712-s25 — exit=0 2026-12-19T20:07:14
- codex-g50-b2609-s25 — exit=0 2026-12-17T08:10:21
- codex-g51-b2701-s25 — exit=0 2026-12-17T08:25:46
- codex-g51-b2702-s25 — exit=0 2026-12-17T08:26:31
- codex-g51-b2715-s25 — exit=0 2026-12-17T08:36:45
- codex-g54-b3001-s25 — exit=0 2026-12-17T11:27:53
- codex-g56-b3201-s25 — exit=0 2026-12-17T14:30:01
- codex-g56-b3207-s25 — exit=0 2026-12-17T14:43:14
- codex-g56-b3210-s25 — exit=0 2026-12-17T14:46:15
- codex-g56-b3214-s25 — exit=0 2026-12-17T14:49:19
- codex-g63-b3903-s25 — exit=0 2026-12-17T23:10:03
- codex-g63-b3907-s25 — exit=0 2026-12-17T23:15:37
- codex-g70-b4614-s25 — exit=0 2026-12-18T11:08:50
- codex-g71-b4703-s25 — exit=0 2026-12-18T11:33:42
- codex-g80-b5601-s25 — exit=0 2026-12-18T18:57:10
- codex-g91-b6703-s25 — exit=0 2026-12-19T02:25:38
- codex-game-triage122-s25 — exit=0 2026-12-20T01:32:37
- codex-game-triage126-s25 — exit=0 2026-12-19T20:18:19
- codex-grajewo-build-s25 — exit=0 2026-12-22T03:01:51
- codex-ktl-eksport-001-s25 — exit=0 2026-12-20T00:06:13
- codex-ktl-eksport-002-s25 — exit=0 2026-12-20T00:30:15
- codex-ktl-eksport-003-s25 — exit=0 2026-12-20T08:46:12
- codex-ktl-eksport-004-s25 — exit=0 2026-12-19T23:23:49
- codex-ktl-eksport-006-s25 — exit=0 2026-12-20T08:35:21
- codex-ktl-eksport-007-s25 — exit=0 2026-12-19T23:18:43
- codex-ktl-eksport-008-s25 — exit=0 2026-12-20T00:23:48
- codex-ktl-eksport-009-s25 — exit=0 2026-12-20T08:49:34
- codex-ktl-eksport-010-s25 — exit=0 2026-12-19T23:36:54
- codex-ktl-eksport-012-s25 — exit=0 2026-12-20T08:54:07
- codex-ktl-eksport-014-s25 — exit=0 2026-12-20T08:55:13
- codex-ktl-eksport-016-s25 — exit=0 2026-12-20T08:59:16
- codex-ktl-eksport-018-s25 — exit=0 2026-12-20T08:53:35
- codex-ktl-eksport-020-s25 — exit=0 2026-12-20T08:55:02
- codex-ktl-eksport-027-s25 — exit=0 2026-12-20T10:20:42
- codex-ktl-eksport-030-s25 — exit=0 2026-12-20T10:36:59
- codex-ktl-eksport-031-s25 — exit=0 2026-12-20T11:04:39
- codex-ktl-eksport-032-s25 — exit=0 2026-12-20T11:12:05
- codex-ktl-eksport-033-s25 — exit=0 2026-12-20T11:05:19
- codex-ktl-eksport-034-s25 — exit=0 2026-12-20T11:05:41
- codex-ktl-eksport-035-s25 — exit=0 2026-12-20T11:08:57
- codex-ktl-eksport-036-s25 — exit=0 2026-12-20T11:20:55
- codex-ktl-eksport-037-s25 — exit=0 2026-12-20T11:21:22
- codex-ktl-eksport-038-s25 — exit=0 2026-12-20T11:20:42
- codex-ktl-eksport-039-s25 — exit=0 2026-12-20T11:21:29
- codex-ktl-eksport-040-s25 — exit=0 2026-12-20T11:27:23
- codex-ktl-eksport-042-s25 — exit=0 2026-12-20T11:36:39
- codex-ktl-odbior-unity-s25 — exit=0 2026-12-21T13:31:52
- codex-ktl-q5-19-s25 — exit=0 2026-12-21T15:26:34
- codex-petla-fix-01-s25 — exit=0 2026-12-20T12:35:39
- codex-post12-integ-s25 — exit=0 2026-12-03T23:15:56
- codex-post12-integ2-s25 — exit=0 2026-12-04T00:52:24
- codex-post12-integ3-s25 — exit=0 2026-12-04T03:30:48
- codex-post12-integ4-s25 — exit=0 2026-12-04T05:34:49
- codex-tekstury-wspolne-s25 — exit=0 2026-12-22T07:27:22
- grok-woda-szew-s25 — exit=0 2026-12-22T07:33:16
- helium-las-zasieg-s25 — exit=0 2026-12-22T07:28:29
- helium-rozmiar-dalej-s25 — exit=0 2026-12-22T07:48:00
- mistral-backlog-stan-s25 — exit=0 2026-12-22T04:10:41
- mistral-plan-importu81-s25 — exit=0 2026-12-22T07:49:29
- mistral-review-integration2-s25 — exit=0 2026-12-02T22:11:57
- mistral-review-w20-vqa-s25 — exit=0 2026-12-02T20:18:32
- mistral-runnery-net-s25 — exit=0 2026-12-21T23:52:52
- tile-dk65-grajewo-22-s25 — exit=0 2026-12-20T01:25:21
- tile-podlaskie-062-099-r2-s25 — exit=0 2026-12-18T23:33:29
- tile-podlaskie-062-099-s25 — exit=0 2026-12-18T09:28:08
- tile-podlaskie-063-107-r2-s25 — exit=0 2026-12-18T23:20:14
- tile-podlaskie-067-106-r2-s25 — exit=0 2026-12-18T23:32:17
- tile-podlaskie-068-116-s25 — exit=0 2026-12-17T22:09:18
- tile-podlaskie-069-118-s25 — exit=0 2026-12-18T12:33:34
- tile-podlaskie-079-085-r2-s25 — exit=0 2026-12-18T23:41:20
- tile-podlaskie-088-151-s25 — exit=0 2026-12-18T10:14:50
- tile-podlaskie-089-153-s25 — exit=0 2026-12-18T09:40:41
- tile-podlaskie-090-138-s25 — exit=0 2026-12-18T16:52:40
- tile-podlaskie-091-136-s25 — exit=0 2026-12-18T18:23:06
- tile-podlaskie-104-151-r2-s25 — exit=0 2026-12-19T00:02:59

## Niescalone z błędem (3)

- codex-gis-testy-s25 — exit=1 2026-12-22T04:24:47
- codex-ktl-luki-naprawa-s25 — exit=1 2026-12-22T03:43:38
- tile-dk65-grajewo-23-s25 — exit=3 2026-12-20T02:51:05
