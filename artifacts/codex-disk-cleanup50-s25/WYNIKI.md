# Porządki na dyskach 19–20.12.2026

Stan końcowy 2026-12-20T07:40:41, main a53a4fb565. Usunięto 12 worktree. Gałęzie zachowano. Po usuwaniu wykonano git worktree prune.

| Dysk | Wolne przed GB | Wolne po GB | Zmiana netto GB | Usunięte worktree GB |
|---|---:|---:|---:|---:|
| C | 138.997 | 83.83 | -55.167 | 55.164 |
| D | 108.331 | 50.108 | -58.223 | 12.261 |
| E | 5.908 | 52.898 | 46.99 | 6.123 |

GB = 10⁹ B. Zmiana netto obejmuje wszystkie równoległe zapisy i usunięcia. Rozmiary logiczne nie mierzą fizycznie odzyskanych bloków.

## Wolne bajty przed sprzątaniem
C 138996789248
D 108330942464
E 5907816448
Pomiar od 23:38 czasu lokalnego. W trakcie zmienia się liczba worktree. Wznowienie przez fast-forward do 601f6d29dd.

## Usunięte przez rmwt.ps1 (bajty logiczne, bez dowiązań)
- D:\kamion-wt\codex-g120-b9608-s25 — 6123353211 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g120-b9609-s25 — 6125479086 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g120-b9610-s25 — 6123413796 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g120-b9611-s25 — 6123449634 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g120-b9613-s25 — 6125147015 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g120-b9614-s25 — 6123462996 B
- E:\kamion-wt\codex-g114-b9001-s25 — 6123082183 B
Przerwano dalsze usuwanie na E po kolizji z innym procesem rmwt dla codex-g114-b9002-s25. Próba DryRun zgłosiła błąd Data/raw/refs. Tego katalogu nie zaliczam do wyniku.

## Druga kontrola po scaleniu kolejnych gałęzi
- D:\kamion-wt\codex-g122-b9806-s25 — 6137793206 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g122-b9809-s25 — 6137793206 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g122-b9812-s25 — 6137793206 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g123-b9906-s25 — 6137793206 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g126-b10302-s25 — 6129862901 B

## Osierocone katalogi i cache
uv cache prune po zwolnieniu blokady usunął 1225 plików (69,5 MiB). Automatyczna kontrola odrzuciła polecenie rekurencyjnego usunięcia trzech osieroconych katalogów na E (codex-g126-b10214-s25, codex-g126-b10303-s25, codex-ktl-auto-s25). Pozostałe zawierały .meta lub miały odpowiedniki na niescalonych gałęziach. Nie usunąłem osieroconych katalogów.

Automatyczna kontrola odrzuciła też usuwanie cache Unity i Pythona w pozostawionych worktree (blocked by policy). Cache w usuniętych worktree zniknął wraz z nimi. W odczytanych katalogach artifacts nie znaleziono cli-try*.log powyżej 50 MiB. Nie utworzono ZIP. D:\kamion-archive i D:\kamion-backup były niedostępne (ścieżki nie istnieją).

## Weryfikacja
Przez wgpy.cmd uruchomiono pytest dla test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py. Wynik 77/77 w 102,53 s. Brak zmian gry. Nie uruchamiano Unity, generatorów ani visual-qa.

## Niescalone gałęzie ze statusem exit= (165)
Sprawdzono lokalne gałęzie z odpowiadającym im katalogiem artefaktów. Kody różne od zera wymagają weryfikacji. Własną gałąź wznowionego zadania pominięto.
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
- codex-g133-b10906-s25 — exit=0 2026-12-20T07:28:18
- codex-g133-b10913-s25 — exit=0 2026-12-20T07:25:20
- codex-g133-b10915-s25 — exit=0 2026-12-20T07:26:55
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
- codex-ktl-20-ktl_gate-s25 — exit=0 2026-12-20T03:03:44
- codex-ktl-eksport-001-s25 — exit=0 2026-12-20T00:06:13
- codex-ktl-eksport-002-s25 — exit=0 2026-12-20T00:30:15
- codex-ktl-eksport-004-s25 — exit=0 2026-12-19T23:23:49
- codex-ktl-eksport-007-s25 — exit=0 2026-12-19T23:18:43
- codex-ktl-eksport-008-s25 — exit=0 2026-12-20T00:23:48
- codex-ktl-eksport-010-s25 — exit=0 2026-12-19T23:36:54
- codex-ktl-q4-08-s25 — exit=0 2026-12-20T00:34:12
- codex-post12-integ-s25 — exit=0 2026-12-03T23:15:56
- codex-post12-integ2-s25 — exit=0 2026-12-04T00:52:24
- codex-post12-integ3-s25 — exit=0 2026-12-04T03:30:48
- codex-post12-integ4-s25 — exit=0 2026-12-04T05:34:49
- mistral-review-integration2-s25 — exit=0 2026-12-02T22:11:57
- mistral-review-w20-vqa-s25 — exit=0 2026-12-02T20:18:32
- tile-dk65-grajewo-22-s25 — exit=0 2026-12-20T01:25:21
- tile-dk65-grajewo-23-s25 — exit=3 2026-12-20T02:51:05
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
- tile-s19-krynice-01-s25 — exit=3 2026-12-20T05:37:55
- tile-s8-zambrow-04-s25 — exit=3 2026-12-20T05:23:36

## Dalsze decyzje
Zostawić jeden proces sprzątający. Przed kolejnym rmwt ponownie sprawdzić status, kolejki, lokalne zmiany i przodka main. W trakcie pomiaru ruszyła kolejna runda codex-disk-cleanup51-s25. Poniższe nazwy to stan chwilowy, obejmują też później zakończone zlecenia. Osobno rozstrzygnąć odbiór produktów, osierocone kopie z .meta i czyszczenie cache po wyłączeniu Unity.
### merged
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-produkty44-s25 — exit=0 2026-12-20T07:23:39
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk19-sokolka-05-s25 — exit=0 2026-12-20T05:48:51
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk19-sokolka-06-s25 — exit=0 2026-12-20T07:21:19
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk8-korycin-11-s25 — exit=0 2026-12-20T06:46:23
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk8-korycin-12-s25 — exit=0 2026-12-20T07:16:31
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk8-korycin-13-s25 — exit=0 2026-12-20T07:19:37
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk8-korycin-14-s25 — exit=0 2026-12-20T07:18:43
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dw670-02-s25 — exit=0 2026-12-20T05:23:53
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dw670-04-s25 — exit=0 2026-12-20T05:21:28
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dw670-05-s25 — exit=0 2026-12-20T05:57:40
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dw670-06-s25 — exit=0 2026-12-20T05:56:49
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dw670-07-s25 — exit=0 2026-12-20T05:48:00
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dw670-08-s25 — exit=0 2026-12-20T06:20:22
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dw670-09-s25 — exit=0 2026-12-20T06:23:23
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dw670-10-s25 — exit=0 2026-12-20T06:25:20
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dw670-11-s25 — exit=0 2026-12-20T06:48:07
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dw670-12-s25 — exit=0 2026-12-20T06:52:18
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-s8-zambrow-19-s25 — exit=3 2026-12-20T06:28:14
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-s8-zambrow-20-s25 — exit=3 2026-12-20T06:28:14
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-s8-zambrow-21-s25 — exit=3 2026-12-20T06:28:14
- D:\kamion-wt\codex-g129-b10513-s25 — exit=0 2026-12-20T05:29:01
- D:\kamion-wt\codex-g129-b10514-s25 — exit=0 2026-12-20T05:31:02
- D:\kamion-wt\codex-g129-b10515-s25 — exit=0 2026-12-20T05:32:21
- D:\kamion-wt\codex-g131-b10702-s25 — exit=0 2026-12-20T05:36:42
- D:\kamion-wt\codex-g131-b10703-s25 — exit=0 2026-12-20T05:38:38
- D:\kamion-wt\codex-g131-b10705-s25 — exit=0 2026-12-20T05:42:30
- D:\kamion-wt\codex-g131-b10707-s25 — exit=0 2026-12-20T05:44:40
- D:\kamion-wt\codex-g131-b10708-s25 — exit=0 2026-12-20T05:46:02
- D:\kamion-wt\codex-g131-b10710-s25 — exit=0 2026-12-20T05:49:07
- D:\kamion-wt\codex-g131-b10712-s25 — exit=0 2026-12-20T05:52:28
- D:\kamion-wt\codex-g131-b10714-s25 — exit=0 2026-12-20T05:56:05
- D:\kamion-wt\codex-g132-b10802-s25 — exit=0 2026-12-20T06:57:25
- D:\kamion-wt\codex-g132-b10803-s25 — exit=0 2026-12-20T06:58:53
- D:\kamion-wt\codex-g132-b10805-s25 — exit=0 2026-12-20T07:02:13
- D:\kamion-wt\codex-g132-b10806-s25 — exit=0 2026-12-20T07:03:16
- D:\kamion-wt\codex-g132-b10809-s25 — exit=0 2026-12-20T07:06:10
- D:\kamion-wt\codex-g132-b10811-s25 — exit=0 2026-12-20T07:09:20
- D:\kamion-wt\codex-g133-b10908-s25 — exit=0 2026-12-20T06:10:09
- D:\kamion-wt\codex-g133-b10911-s25 — exit=0 2026-12-20T06:41:08
- D:\kamion-wt\codex-g133-b10912-s25 — exit=0 2026-12-20T06:42:39
- E:\kamion-wt\codex-g115-b9115-s25 — exit=0 2026-12-19T21:20:55
- E:\kamion-wt\codex-g119-b9501-s25 — exit=0 2026-12-19T19:43:38
- E:\kamion-wt\codex-g119-b9503-s25 — exit=0 2026-12-19T21:37:34
- E:\kamion-wt\codex-g119-b9504-s25 — exit=0 2026-12-19T21:33:43
- E:\kamion-wt\codex-g119-b9506-s25 — exit=0 2026-12-19T21:25:57
- E:\kamion-wt\codex-g119-b9507-s25 — exit=0 2026-12-19T21:06:43
- E:\kamion-wt\codex-g119-b9512-s25 — exit=0 2026-12-20T01:36:40
- E:\kamion-wt\codex-g121-b9703-s25 — exit=0 2026-12-19T22:47:22
- E:\kamion-wt\codex-g121-b9709-s25 — exit=0 2026-12-19T23:04:31
- E:\kamion-wt\codex-g121-b9710-s25 — exit=0 2026-12-19T23:04:29
- E:\kamion-wt\codex-g121-b9714-s25 — exit=0 2026-12-19T22:45:31
- E:\kamion-wt\codex-g126-b10204-s25 — exit=0 2026-12-20T01:57:59
- E:\kamion-wt\codex-g126-b10207-s25 — exit=0 2026-12-20T04:06:29
- E:\kamion-wt\codex-g127-b11111-s25 — exit=0 2026-12-20T04:57:05
- E:\kamion-wt\codex-g128-b10408-s25 — exit=0 2026-12-20T03:37:33
- E:\kamion-wt\codex-g128-b10409-s25 — exit=0 2026-12-20T03:42:49
- E:\kamion-wt\codex-g128-b10413-s25 — exit=0 2026-12-20T03:58:21
- E:\kamion-wt\codex-g129-b10510-s25 — exit=0 2026-12-20T05:30:23
- E:\kamion-wt\codex-g129-b10512-s25 — exit=0 2026-12-20T05:40:47
- E:\kamion-wt\codex-g130-b10608-s25 — exit=0 2026-12-20T02:44:06
- E:\kamion-wt\codex-g130-b10610-s25 — exit=0 2026-12-20T02:54:54
- E:\kamion-wt\codex-g131-b10706-s25 — exit=0 2026-12-20T05:57:32
- E:\kamion-wt\codex-g133-b10909-s25 — exit=0 2026-12-20T06:43:02
- E:\kamion-wt\codex-g133-b10910-s25 — exit=0 2026-12-20T06:43:47
- E:\kamion-wt\codex-g133-b10914-s25 — exit=0 2026-12-20T06:58:24
- E:\kamion-wt\codex-g134-b11015-s25 — exit=0 2026-12-20T02:25:49
- E:\kamion-wt\codex-game-triage124-s25 — exit=0 2026-12-20T01:29:07
- E:\kamion-wt\codex-game-triage125-s25 — exit=0 2026-12-19T20:50:00
- E:\kamion-wt\codex-ktl-18-worldstreamer-s25 — exit=0 2026-12-19T20:46:56
### orphan
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-game-triage126-s25 — exit=0 2026-12-19T20:18:19
- E:\kamion-wt\codex-g115-b9114-s25 — exit=0 2026-12-19T21:20:54
- E:\kamion-wt\codex-g127-b11114-s25 — exit=0 2026-12-20T04:50:35
- E:\kamion-wt\codex-g129-b10502-s25 — exit=0 2026-12-20T05:06:22
- E:\kamion-wt\codex-game-triage132-s25 — exit=0 2026-12-20T01:42:07
- E:\kamion-wt\codex-korytarze-dokoncz-s25 — exit=0 2026-12-20T03:00:03

## Pomiar rozpoczęty przed sprzątaniem
Skan rozłożony w czasie, bez punktów ponownej analizy. Nie jest jednoczesną migawką. Część katalogów na C i E zniknęła lub była nieczytelna podczas skanu. Rankingi obejmują dodatnie odczyty, mogą być niepełne. Pominięto chronione artefakty build11, build12, record i codex-redo-runner. Library jest częścią rozmiaru worktree.
### C — do 30 największych w bajtach
- 67416577007 — REPO\.claude\worktrees\win-build
- 11823904239 — REPO\.claude\worktrees\agent-a492e5af856a32ed3
- 8698906521 — REPO\.claude\worktrees\codex-ktl-q4-07-s25
- 8484099738 — REPO\.claude\worktrees\agent-a1e9a7a0a869fb425
- 8226335265 — REPO\.claude\worktrees\codex-g126-b10311-s25
- 8220743372 — REPO\.claude\worktrees\codex-g126-b10206-s25
- 8220679073 — REPO\.claude\worktrees\codex-ktl-eksport-010-s25
- 8220518881 — REPO\.claude\worktrees\codex-ktl-eksport-009-s25
- 8220518525 — REPO\.claude\worktrees\codex-ktl-eksport-003-s25
- 8220288571 — REPO\.claude\worktrees\codex-podlasie-produkty44-s25
- 8220279763 — REPO\.claude\worktrees\codex-g126-b10209-s25
- 8220279636 — REPO\.claude\worktrees\codex-g126-b10203-s25
- 8220279476 — REPO\.claude\worktrees\codex-g123-b9915-s25
- 8220279342 — REPO\.claude\worktrees\codex-g126-b10215-s25
- 8220278208 — REPO\.claude\worktrees\codex-g126-b10213-s25
- 8220275014 — REPO\.claude\worktrees\codex-ktl-eksport-006-s25
- 8220274637 — REPO\.claude\worktrees\codex-g126-b10212-s25
- 8220263985 — REPO\.claude\worktrees\codex-g125-b10102-s25
- 8220263985 — REPO\.claude\worktrees\codex-g126-b10314-s25
- 7965309538 — REPO\.claude\worktrees\tile-podlaskie-090-138-s25
- 6895708896 — REPO\.claude\worktrees\codex-ktl-q4-01-s25
- 6826704233 — REPO\.claude\worktrees\codex-ktl-q4-02-s25
- 6653314829 — REPO\.claude\worktrees\codex-ktl-q4-05-s25
- 6226487325 — REPO\.claude\worktrees\tile-bialystok-dojlidy-gorne-s25
- 6134556171 — REPO\.claude\worktrees\codex-g121-b9712-s25
- 6130217862 — REPO\.claude\worktrees\codex-g122-b9812-s25
- 6129633525 — REPO\.claude\worktrees\codex-ktl-eksport-004-s25
- 6129632220 — REPO\.claude\worktrees\codex-ktl-eksport-007-s25
- 6129243912 — REPO\.claude\worktrees\codex-g122-b9809-s25
- 6129240688 — REPO\.claude\worktrees\codex-g122-b9815-s25
### D — do 30 największych w bajtach
- 8680867989 — D:\kamion-wt\codex-ktl-q4-06-s25
- 8220737247 — D:\kamion-wt\codex-g123-b9903-s25
- 8220272636 — D:\kamion-wt\codex-g123-b9906-s25
- 8220268536 — D:\kamion-wt\codex-g123-b9909-s25
- 8220264095 — D:\kamion-wt\codex-disk-cleanup50-s25
- 8219376034 — D:\kamion-wt\codex-g126-b10302-s25
- 8219376034 — D:\kamion-wt\codex-g126-b10301-s25
- 8218854089 — D:\kamion-wt\codex-g123-b9912-s25
- 7373052649 — D:\kamion-wt\tile-podlaskie-067-106-r2-s25
- 7331982281 — D:\kamion-wt\tile-podlaskie-079-085-r2-s25
- 7176156930 — D:\kamion-wt\tile-podlaskie-063-107-r2-s25
- 6128886239 — D:\kamion-wt\codex-g126-b10211-s25
- 6128398944 — D:\kamion-wt\codex-g126-b10208-s25
- 6123353211 — D:\kamion-wt\codex-g120-b9608-s25
- 6078098322 — D:\kamion-wt\codex-g91-b6703-s25
- 5815172345 — D:\kamion-wt\codex-g56-b3201-s25
- 4754037599 — D:\kamion-wt\codex-post12-integ4-s25
- 4746410713 — D:\kamion-wt\codex-post12-integ3-s25
### E — do 30 największych w bajtach
- 203835876722 — E:\kamion-wt\build12-s25
- 8230140950 — E:\kamion-wt\codex-g126-b10207-s25
- 8222984873 — E:\kamion-wt\codex-g126-b10204-s25
- 8220969101 — E:\kamion-wt\codex-game-triage124-s25
- 8220079384 — E:\kamion-wt\codex-g121-b9709-s25
- 8218387548 — E:\kamion-wt\codex-g121-b9714-s25
- 8218361579 — E:\kamion-wt\codex-g121-b9710-s25
- 8218333563 — E:\kamion-wt\codex-g121-b9703-s25
- 8217870443 — E:\kamion-wt\codex-game-triage125-s25
- 8216614298 — E:\kamion-wt\codex-g115-b9112-s25
- 8215324702 — E:\kamion-wt\codex-g115-b9115-s25
- 8215302935 — E:\kamion-wt\codex-g115-b9114-s25
- 8215294914 — E:\kamion-wt\codex-g119-b9507-s25
- 8215256488 — E:\kamion-wt\codex-g119-b9504-s25
- 8214803143 — E:\kamion-wt\codex-g119-b9503-s25
- 8214775197 — E:\kamion-wt\codex-g119-b9501-s25
- 7896502484 — E:\kamion-wt\tile-podlaskie-089-153-s25
- 7744861082 — E:\kamion-wt\tile-podlaskie-091-136-s25
- 6630061874 — E:\kamion-wt\codex-g115-b9111-s25
- 6129873364 — E:\kamion-wt\codex-g119-b9512-s25
- 6127251687 — E:\kamion-wt\codex-ktl-18-worldstreamer-s25
- 6125316524 — E:\kamion-wt\codex-g114-b9008-s25
- 6125297559 — E:\kamion-wt\codex-g114-b9007-s25
- 6124292011 — E:\kamion-wt\codex-g119-b9506-s25
- 6123082787 — E:\kamion-wt\codex-g114-b9003-s25
- 6123082183 — E:\kamion-wt\codex-g114-b9001-s25
- 6123080610 — E:\kamion-wt\codex-g114-b9002-s25
- 5991963531 — E:\kamion-wt\codex-g71-b4703-s25
- 4949317221 — E:\kamion-wt\codex-g11-polskie-nazwy-s25
- 4033034185 — E:\kamion-wt\codex-game-triage132-s25
### artifacts — do 30 największych w bajtach
- 978972491 — REPO\artifacts\tile-podlaskie-115-077-s25
- 646677935 — REPO\artifacts\tile-podlaskie-097-122-r2-s25
- 494978893 — REPO\artifacts\tile-podlaskie-072-101-s25
- 478764540 — REPO\artifacts\tile-podlaskie-086-136-s25
- 366550408 — REPO\artifacts\codex-ktl-q4-05-s25
- 348188459 — REPO\artifacts\lead-s25
- 208673016 — REPO\artifacts\codex-truck-merge-s25
- 206379960 — REPO\artifacts\neon-paving-s24-out
- 206299015 — REPO\artifacts\fields2-s24
- 202977956 — REPO\artifacts\codex-odbior-g39-g41-s25
- 198531550 — REPO\artifacts\neon-farfield-s24
- 197774293 — REPO\artifacts\codex-b268-s25
- 195728315 — REPO\artifacts\codex-odbior-g45-g47-s25
- 192484708 — REPO\artifacts\codex-b975-s25
- 188812201 — REPO\artifacts\codex-odbior-g42-g44-s25
- 187588295 — REPO\artifacts\codex-odbior-g48-g50-s25
- 186736383 — REPO\artifacts\monument2-s24
- 186196232 — REPO\artifacts\codex-pc-low-ab-s25
- 185509156 — REPO\artifacts\codex-odbior-g51-g53-s25
- 180890447 — REPO\artifacts\codex-odbior-g36-g38-s25
- 179462662 — REPO\artifacts\rut-far-s24
- 178892185 — REPO\artifacts\tykocin-plaza-s24
- 178779649 — REPO\artifacts\codex-b978-s25
- 175055351 — REPO\artifacts\codex-odbior-g21-s25
- 174603901 — REPO\artifacts\codex-backlog-r305-s25
- 173781149 — REPO\artifacts\codex-dash-items-s24
- 172929424 — REPO\artifacts\forest-height-s24
- 172330530 — REPO\artifacts\night-polish-s24
- 171589777 — REPO\artifacts\codex-g5-opor-s25
- 171577099 — REPO\artifacts\neon-tykocin-facades-s24
### game/Library — do 30 największych w bajtach
- 48942055242 — E:\kamion-wt\build12-s25
- 18830890837 — REPO\.claude\worktrees\win-build
- 2878327423 — REPO\.claude\worktrees\agent-a492e5af856a32ed3
- 2091039121 — E:\kamion-wt\codex-game-triage125-s25
- 2091039121 — REPO\.claude\worktrees\codex-podlasie-produkty44-s25
- 2091039121 — REPO\.claude\worktrees\codex-ktl-q4-02-s25
- 2091039121 — REPO\.claude\worktrees\codex-ktl-eksport-010-s25
- 2091039121 — REPO\.claude\worktrees\codex-ktl-eksport-009-s25
- 2091039121 — REPO\.claude\worktrees\codex-ktl-eksport-006-s25
- 2091039121 — REPO\.claude\worktrees\codex-ktl-eksport-003-s25
- 2091039121 — REPO\.claude\worktrees\codex-g126-b10314-s25
- 2091039121 — REPO\.claude\worktrees\codex-g126-b10311-s25
- 2091039121 — REPO\.claude\worktrees\codex-g126-b10213-s25
- 2091039121 — REPO\.claude\worktrees\codex-g126-b10212-s25
- 2091039121 — REPO\.claude\worktrees\codex-g126-b10209-s25
- 2091039121 — REPO\.claude\worktrees\codex-g126-b10206-s25
- 2091039121 — REPO\.claude\worktrees\codex-g126-b10203-s25
- 2091039121 — REPO\.claude\worktrees\codex-g125-b10102-s25
- 2091039121 — REPO\.claude\worktrees\codex-g123-b9915-s25
- 2091039121 — REPO\.claude\worktrees\codex-g126-b10215-s25
- 2091039121 — D:\kamion-wt\codex-disk-cleanup50-s25
- 2091039121 — REPO\.claude\worktrees\codex-ktl-q4-01-s25
- 2091039121 — D:\kamion-wt\codex-g123-b9906-s25
- 2091039121 — E:\kamion-wt\codex-g126-b10207-s25
- 2091039121 — E:\kamion-wt\codex-g126-b10204-s25
- 2091039121 — E:\kamion-wt\codex-g121-b9714-s25
- 2091039121 — E:\kamion-wt\codex-g121-b9710-s25
- 2091039121 — E:\kamion-wt\codex-g121-b9709-s25
- 2091039121 — D:\kamion-wt\codex-g123-b9903-s25
- 2091039121 — E:\kamion-wt\codex-g121-b9703-s25
