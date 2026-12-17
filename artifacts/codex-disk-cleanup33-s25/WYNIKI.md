# Porządki C, D i E — 17.12.2026

Stan z godz. 16:21 czasu lokalnego. Usunięto 58 worktree. Wszystkie ścieżki sprawdzono ponownie na dysku i w rejestrze Git. Gałęzie zachowano. Punkt odniesienia dla końcowej listy niescalonych to main 8dcffbf5ac.

| Dysk | Wolne przed (GB) | Wolne po (GB) | Zmiana (GB) | Worktree usunięte | Rozmiar logiczny (GB) |
|---|---:|---:|---:|---:|---:|
| C | 152.378 | 159.652 | 7.274 | 37 | 217.821 |
| D | 104.775 | 168.465 | 63.69 | 6 | 34.912 |
| E | 111.643 | 179.441 | 67.798 | 15 | 87.273 |

GB = 10⁹ bajtów. Pierwszy pomiar o 13:57. Równolegle trwały inne prace. Zmiana wolnego miejsca obejmuje ich skutki. Rozmiary logiczne nie uwzględniają współdzielenia bloków. Skan rozłożony w czasie, bez przechodzenia przez junctiony i inne punkty ponownej analizy.

Sprawdzano exit=, kolejki lidera, pliki p i p2 w lokalizacji Git Bash i C:\tmp, wyłączenia, procesy, gałąź, stan zmian i git merge-base --is-ancestor przed rmwt.ps1. Wykonano DryRun i git worktree prune po sprawdzeniu planu. Końcowo 0 osieroconych katalogów i 23 aktywnych zleceń.

## Decyzje lidera

1. Sprawdź lokalną zmianę STATUS.md w codex-disk-cleanup32-s25 przed usunięciem (5,785 GB logicznie).
2. Przejrzyj listę poniżej i scal zaakceptowane wyniki. Zachowaj ochronę kafli do odbioru.
3. Ustal retencję największych artefaktów po odbiorze. D:\kamion-archive i D:\kamion-backup nie występowały w katalogu głównym D: podczas kontroli.

Nie usuwano osobno cache Unity w chronionych ani niescalonych worktree. Library z codex-odbior-g51-g53-s25 zniknęła wraz z katalogiem. Brak cli-try*.log powyżej 50 MiB w skanie. Pominięto uv cache prune, bo cache znajduje się w profilu użytkownika poza repo. Bez Unity, visual-qa i testów GIS. Zmiana dotyczy porządków i raportu. STATUS.md uzupełniono lokalnie poza commitem.

## Usunięte z D i C

- 5.805318 GB • D:\kamion-wt\codex-podlasie-auto-kafle-02-s25
- 5.819836 GB • D:\kamion-wt\codex-g55-b3114-s25
- 5.819837 GB • D:\kamion-wt\codex-g55-b3110-s25
- 5.799104 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-produkty12-s25
- 5.784854 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-auto-kafle-s25
- 5.784859 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-game-triage57-s25
- 5.784898 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-game-triage56-s25
- 5.784906 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-game-triage55-s25
- 5.793672 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3015-s25
- 5.797996 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3014-s25
- 5.797987 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3013-s25
- 5.797667 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3012-s25
- 5.797988 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3011-s25
- 5.797993 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3010-s25
- 5.797993 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3009-s25
- 5.797981 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3008-s25
- 5.797984 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3007-s25
- 5.797993 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3006-s25
- 5.798001 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3005-s25
- 5.797978 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3004-s25
- 5.797987 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3003-s25
- 5.797996 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3002-s25
- 5.589906 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g40-b1614-s25

## Usunięte z E oraz uzupełnienia C i D

- 5.825987 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g56-b3205-s25
- 5.826313 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g56-b3206-s25
- 5.826312 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g56-b3208-s25
- 5.826313 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g56-b3209-s25
- 5.826319 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g56-b3211-s25
- 5.826323 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g56-b3212-s25
- 5.825856 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g56-b3213-s25
- 5.825859 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g57-b3301-s25

## Dalsze usunięcia z D i E

- 5.819857 GB • D:\kamion-wt\codex-g56-b3203-s25
- 5.81013 GB • E:\kamion-wt\codex-g55-b3101-s25
- 5.809792 GB • E:\kamion-wt\codex-g55-b3102-s25
- 5.815695 GB • E:\kamion-wt\codex-g55-b3105-s25
- 5.815692 GB • E:\kamion-wt\codex-g55-b3106-s25
- 5.815698 GB • E:\kamion-wt\codex-g55-b3107-s25
- 5.819834 GB • E:\kamion-wt\codex-g55-b3108-s25
- 5.819508 GB • E:\kamion-wt\codex-g55-b3109-s25
- 5.819837 GB • E:\kamion-wt\codex-g55-b3111-s25
- 5.819842 GB • E:\kamion-wt\codex-g55-b3113-s25
- 5.819842 GB • E:\kamion-wt\codex-g55-b3115-s25
- 5.819885 GB • E:\kamion-wt\codex-g56-b3204-s25
- 5.82151 GB • E:\kamion-wt\codex-g57-b3302-s25
- 5.82151 GB • E:\kamion-wt\codex-g57-b3303-s25

## Osierocona pozostałość po rmwt

- 8.927791 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-odbior-g51-g53-s25

Git wyrejestrował worktree, ale zbyt długa ścieżka przerwała kasowanie. Pozostałość zmalała z 1,983399 do 0,487605 GB w trakcie innych prac. Po ponownej kontroli statusu, procesów, kolejek, rejestru, linków i scalenia usunąłem ostatnią część. Brak katalogu potwierdzony.

## Ostatnia partia G57

- 5.82151 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g57-b3306-s25
- 5.825873 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g57-b3307-s25
- 5.821591 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g57-b3309-s25
- 5.824518 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g57-b3311-s25
- 5.822343 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g57-b3312-s25
- 5.8228 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g57-b3313-s25
- 5.822344 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g57-b3314-s25
- 5.827151 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g57-b3315-s25
- 5.821509 GB • D:\kamion-wt\codex-g57-b3305-s25
- 5.825922 GB • D:\kamion-wt\codex-g57-b3308-s25
- 5.82151 GB • E:\kamion-wt\codex-g57-b3304-s25
- 5.822343 GB • E:\kamion-wt\codex-g57-b3310-s25

## Cache Pythona

Usunięto 740 plików (43461490 B) z ignorowanych cache w katalogu głównym i pod tests, scripts, tools lub src. Sprawdzono brak śledzonych plików i linków. Zlecenia objęte czyszczeniem • codex-g54-b3001-s25 codex-g55-b3103-s25 codex-g55-b3104-s25 codex-g55-b3112-s25 codex-g56-b3201-s25 codex-g56-b3207-s25 codex-g56-b3210-s25 codex-g56-b3214-s25 codex-g56-b3215-s25 codex-podlasie-produkty13-s25.

## Przed porządkami • worktree • do 30 największych

- 203.835877 GB • E:\kamion-wt\build12-s25
- 67.416577 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build
- 12.987399 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-bialystok-dojlidy-gorne-s25
- 11.823904 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3
- 8.927791 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-odbior-g51-g53-s25
- 8.802472 GB • D:\kamion-wt\tile-podlaskie-095-134-s25
- 8.749629 GB • E:\kamion-wt\tile-podlaskie-063-098-s25
- 8.554189 GB • D:\kamion-wt\tile-podlaskie-096-130-s25
- 8.4841 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425
- 7.842539 GB • D:\kamion-wt\tile-podlaskie-066-104-s25
- 7.838061 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-067-093-s25
- 7.78109 GB • D:\kamion-wt\tile-podlaskie-065-103-s25
- 7.639832 GB • E:\kamion-wt\tile-podlaskie-067-095-s25
- 7.63528 GB • E:\kamion-wt\tile-podlaskie-067-107-s25
- 7.631933 GB • E:\kamion-wt\tile-podlaskie-067-094-s25
- 7.624921 GB • E:\kamion-wt\tile-podlaskie-066-095-s25
- 7.615758 GB • E:\kamion-wt\tile-podlaskie-093-134-s25
- 7.601465 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-068-092-s25
- 7.53228 GB • E:\kamion-wt\tile-podlaskie-092-134-s25
- 7.528079 GB • D:\kamion-wt\tile-podlaskie-096-131-s25
- 7.520155 GB • D:\kamion-wt\tile-podlaskie-096-132-s25
- 7.503749 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-105-073-s25
- 7.492943 GB • E:\kamion-wt\tile-podlaskie-095-133-s25
- 7.472439 GB • D:\kamion-wt\tile-podlaskie-065-102-s25
- 7.464151 GB • D:\kamion-wt\tile-podlaskie-063-099-s25
- 7.456595 GB • D:\kamion-wt\tile-podlaskie-096-133-s25
- 7.422014 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-068-091-s25
- 7.357643 GB • D:\kamion-wt\tile-podlaskie-065-096-s25
- 7.303685 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-069-091-s25
- 7.230035 GB • D:\kamion-wt\tile-podlaskie-063-096-s25

## Przed porządkami • artifacts • do 30 największych

- 38.756125 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\codex-podlasie-odbior2-s25
- 16.63765 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\codex-podlasie-odbior3-s25
- 10.039926 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\codex-podlasie-prep2-s25
- 4.226638 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\codex-gpu-vqa-podlasie-s25
- 3.269479 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\codex-podlasie-prep-s25
- 2.082305 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\codex-disk-cleanup17-s25
- 1.643733 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\build12-s25
- 1.638994 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\budget-w7-s24
- 1.483577 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\fields-s24
- 1.39357 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\s8-north-s24
- 1.248828 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\banks-verges-s24
- 1.196131 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\tile-bialystok-pieczurki-s25
- 1.136364 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\plaza-barn-fix-s24
- 1.005139 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\regen-wave-15-s25
- 0.970988 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\vegetation-r3
- 0.921074 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\odbior-bialystok-bagnowka-s25
- 0.920142 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\codex-disk-cleanup19-s25
- 0.919333 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\impostor-rebake-s24
- 0.904682 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\klattow-s24
- 0.891056 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\odbior-bialystok-zawady-zachod-s25
- 0.870737 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\full-build-3-s24
- 0.852186 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\road-surface-s24
- 0.82236 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-091-091-s25
- 0.816253 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\full-build-4-s24
- 0.813217 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\odbior-bialystok-dojlidy-stoczni-s25
- 0.804663 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\hv-wires-s24
- 0.79912 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\dk8-s8-s24
- 0.77278 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g25-anulowanie-s25
- 0.772616 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\g25-anulowanie-s25
- 0.767908 GB • C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-104-127-s25

## Przed porządkami • Library • do 30 największych

- 48.942055 GB • E:\kamion-wt\build12-s25\game\Library
- 18.830891 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build\game\Library
- 2.878327 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3\game\Library
- 2.676382 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-odbior-g51-g53-s25\game\Library
- 0.580965 GB • C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425\game\Library

Library stanowi część rozmiaru worktree.

## Niescalone gałęzie lokalne z końcowym exit= • 175

Dopasowanie po nazwie gałęzi i katalogu zlecenia. Kod różny od zera wymaga kontroli przed odbiorem.

- codex-b092-s25 • exit=0 2026-12-03T21:24:57
- codex-b092fix-s25 • exit=0 2026-12-03T22:27:07
- codex-b103-s25 • exit=0 2026-12-03T21:23:58
- codex-b106-s25 • exit=0 2026-12-03T21:23:22
- codex-b113-s25 • exit=0 2026-12-03T21:26:00
- codex-b113fix-s25 • exit=0 2026-12-03T22:25:57
- codex-b116-s25 • exit=0 2026-12-03T21:25:45
- codex-b116fix-s25 • exit=0 2026-12-03T22:25:32
- codex-b131-s25 • exit=0 2026-12-03T21:31:01
- codex-b134-s25 • exit=0 2026-12-03T21:46:08
- codex-b135-s25 • exit=0 2026-12-03T21:39:06
- codex-b135fix-s25 • exit=0 2026-12-03T22:30:11
- codex-b136-s25 • exit=0 2026-12-03T21:46:06
- codex-b136fix-s25 • exit=0 2026-12-03T22:41:30
- codex-b137-s25 • exit=0 2026-12-03T21:51:44
- codex-b137fix-s25 • exit=0 2026-12-03T23:06:51
- codex-b138-s25 • exit=0 2026-12-03T21:38:08
- codex-b139-s25 • exit=0 2026-12-03T21:51:23
- codex-b141-s25 • exit=0 2026-12-03T21:46:45
- codex-b142-s25 • exit=0 2026-12-03T21:49:45
- codex-b144-s25 • exit=0 2026-12-03T21:48:49
- codex-b146-s25 • exit=0 2026-12-03T21:38:22
- codex-b147-s25 • exit=0 2026-12-03T21:48:30
- codex-b152-s25 • exit=0 2026-12-03T21:52:14
- codex-b153-s25 • exit=0 2026-12-03T21:54:35
- codex-b154-s25 • exit=0 2026-12-03T22:27:41
- codex-b155-s25 • exit=0 2026-12-03T22:29:53
- codex-b155fix-s25 • exit=0 2026-12-03T23:04:32
- codex-b156-s25 • exit=0 2026-12-03T22:31:38
- codex-b156fix-s25 • exit=0 2026-12-03T23:53:52
- codex-b157-s25 • exit=0 2026-12-03T22:30:10
- codex-b157fix-s25 • exit=0 2026-12-03T23:05:30
- codex-b158-s25 • exit=0 2026-12-03T22:33:13
- codex-b158fix-s25 • exit=0 2026-12-03T23:53:07
- codex-b162-s25 • exit=0 2026-12-03T22:28:21
- codex-b163-s25 • exit=0 2026-12-03T22:30:41
- codex-b165-s25 • exit=0 2026-12-03T22:34:25
- codex-b165fix-s25 • exit=0 2026-12-03T23:55:29
- codex-b167-s25 • exit=0 2026-12-03T22:39:46
- codex-b168-s25 • exit=0 2026-12-03T22:39:05
- codex-b169-s25 • exit=0 2026-12-03T22:28:57
- codex-b169fix-s25 • exit=0 2026-12-03T23:06:31
- codex-b170-s25 • exit=0 2026-12-03T22:33:19
- codex-b171-s25 • exit=0 2026-12-03T22:29:08
- codex-b171fix-s25 • exit=0 2026-12-03T23:06:06
- codex-b172-s25 • exit=0 2026-12-03T22:36:20
- codex-b173-s25 • exit=0 2026-12-03T22:33:06
- codex-b174-s25 • exit=0 2026-12-03T23:08:09
- codex-b175-s25 • exit=0 2026-12-03T23:09:56
- codex-b176-s25 • exit=0 2026-12-03T23:09:21
- codex-b177-s25 • exit=0 2026-12-03T23:09:47
- codex-b181-s25 • exit=0 2026-12-03T23:15:47
- codex-b186-s25 • exit=0 2026-12-03T23:28:15
- codex-b188-s25 • exit=0 2026-12-03T23:13:09
- codex-b189-s25 • exit=0 2026-12-03T23:13:52
- codex-b189fix-s25 • exit=0 2026-12-03T23:54:55
- codex-b190-s25 • exit=0 2026-12-03T23:10:19
- codex-b191-s25 • exit=0 2026-12-03T23:23:45
- codex-b192-s25 • exit=0 2026-12-03T23:24:02
- codex-b193-s25 • exit=0 2026-12-03T23:23:55
- codex-b194-s25 • exit=0 2026-12-03T23:54:40
- codex-b195-s25 • exit=0 2026-12-03T23:55:40
- codex-b195fix-s25 • exit=0 2026-12-04T00:54:00
- codex-b196-s25 • exit=0 2026-12-03T23:58:02
- codex-b197-s25 • exit=0 2026-12-03T23:58:15
- codex-b198-s25 • exit=0 2026-12-04T00:01:09
- codex-b199-s25 • exit=0 2026-12-04T00:00:52
- codex-b199fix-s25 • exit=0 2026-12-04T00:52:55
- codex-b200-s25 • exit=0 2026-12-04T00:04:39
- codex-b201-s25 • exit=0 2026-12-04T00:03:20
- codex-b206-s25 • exit=0 2026-12-03T23:58:17
- codex-b207-s25 • exit=0 2026-12-04T00:06:58
- codex-b208-s25 • exit=0 2026-12-04T00:13:19
- codex-b209-s25 • exit=0 2026-12-04T00:15:10
- codex-b210-s25 • exit=0 2026-12-04T00:15:17
- codex-b211-s25 • exit=0 2026-12-04T00:11:49
- codex-b212-s25 • exit=0 2026-12-04T00:15:30
- codex-b213-s25 • exit=0 2026-12-04T00:13:39
- codex-b229-s25 • exit=0 2026-12-04T00:38:43
- codex-b231-s25 • exit=0 2026-12-04T00:48:42
- codex-b234-s25 • exit=0 2026-12-04T01:29:27
- codex-b239-s25 • exit=0 2026-12-04T01:38:43
- codex-b240-s25 • exit=0 2026-12-04T01:40:17
- codex-b241-s25 • exit=0 2026-12-04T01:36:51
- codex-b243-s25 • exit=0 2026-12-04T01:34:55
- codex-b246-s25 • exit=0 2026-12-04T01:39:28
- codex-b247-s25 • exit=0 2026-12-04T01:41:23
- codex-b249-s25 • exit=0 2026-12-04T01:40:58
- codex-b250-s25 • exit=0 2026-12-04T01:41:32
- codex-b252-s25 • exit=0 2026-12-04T01:42:34
- codex-b254-s25 • exit=0 2026-12-04T02:07:30
- codex-b255-s25 • exit=0 2026-12-04T02:13:52
- codex-b256-s25 • exit=0 2026-12-04T02:05:07
- codex-b257-s25 • exit=0 2026-12-04T02:12:13
- codex-b258-s25 • exit=0 2026-12-04T02:14:42
- codex-b259-s25 • exit=0 2026-12-04T02:17:44
- codex-b260-s25 • exit=0 2026-12-04T02:03:43
- codex-b261-s25 • exit=0 2026-12-04T02:02:10
- codex-b262-s25 • exit=0 2026-12-04T02:13:50
- codex-b263-s25 • exit=0 2026-12-04T02:20:17
- codex-b264-s25 • exit=0 2026-12-04T02:14:09
- codex-b266-s25 • exit=0 2026-12-04T01:59:32
- codex-b267-s25 • exit=0 2026-12-04T02:06:28
- codex-b268-s25 • exit=0 2026-12-04T02:16:29
- codex-b269-s25 • exit=0 2026-12-04T02:18:08
- codex-b270-s25 • exit=0 2026-12-04T02:23:17
- codex-b271-s25 • exit=0 2026-12-04T02:28:46
- codex-b272-s25 • exit=0 2026-12-04T02:22:40
- codex-b455-s25 • exit=0 2026-12-05T01:52:51
- codex-b549-s25 • exit=0 2026-12-06T04:57:27
- codex-b551-s25 • exit=0 2026-12-06T05:25:54
- codex-b556-s25 • exit=0 2026-12-06T06:53:38
- codex-g11-polskie-nazwy-s25 • exit=0 2026-12-12T14:57:09
- codex-g45-b2114-s25 • exit=0 2026-12-17T04:46:49
- codex-g46-b2202-s25 • exit=0 2026-12-17T06:49:22
- codex-g46-b2208-s25 • exit=0 2026-12-17T06:54:06
- codex-g46-b2211-s25 • exit=0 2026-12-17T06:56:41
- codex-g46-b2213-s25 • exit=0 2026-12-17T06:58:27
- codex-g46-b2215-s25 • exit=0 2026-12-17T06:59:43
- codex-g47-b2314-s25 • exit=0 2026-12-17T07:15:25
- codex-g48-b2405-s25 • exit=0 2026-12-17T07:26:05
- codex-g48-b2406-s25 • exit=0 2026-12-17T07:26:05
- codex-g48-b2412-s25 • exit=0 2026-12-17T07:30:07
- codex-g49-b2502-s25 • exit=0 2026-12-17T07:40:15
- codex-g49-b2505-s25 • exit=0 2026-12-17T07:43:19
- codex-g49-b2508-s25 • exit=0 2026-12-17T08:18:16
- codex-g49-b2510-s25 • exit=0 2026-12-17T08:20:03
- codex-g49-b2515-s25 • exit=0 2026-12-17T08:23:49
- codex-g50-b2605-s25 • exit=0 2026-12-17T08:07:19
- codex-g50-b2607-s25 • exit=0 2026-12-17T08:08:41
- codex-g50-b2609-s25 • exit=0 2026-12-17T08:10:21
- codex-g51-b2701-s25 • exit=0 2026-12-17T08:25:46
- codex-g51-b2702-s25 • exit=0 2026-12-17T08:26:31
- codex-g51-b2703-s25 • exit=0 2026-12-17T08:27:13
- codex-g51-b2715-s25 • exit=0 2026-12-17T08:36:45
- codex-g52-b2802-s25 • exit=0 2026-12-17T08:50:15
- codex-g52-b2803-s25 • exit=0 2026-12-17T08:53:59
- codex-g53-b2901-s25 • exit=0 2026-12-17T09:37:44
- codex-g53-b2911-s25 • exit=0 2026-12-17T09:53:57
- codex-g54-b3001-s25 • exit=0 2026-12-17T11:27:53
- codex-g55-b3103-s25 • exit=0 2026-12-17T13:34:43
- codex-g55-b3104-s25 • exit=0 2026-12-17T13:39:28
- codex-g55-b3112-s25 • exit=0 2026-12-17T14:17:25
- codex-g56-b3201-s25 • exit=0 2026-12-17T14:30:01
- codex-g56-b3202-s25 • exit=0 2026-12-17T14:34:49
- codex-g56-b3207-s25 • exit=0 2026-12-17T14:43:14
- codex-g56-b3210-s25 • exit=0 2026-12-17T14:46:15
- codex-g56-b3214-s25 • exit=0 2026-12-17T14:49:19
- codex-g56-b3215-s25 • exit=0 2026-12-17T14:50:11
- codex-game-triage58-s25 • exit=0 2026-12-17T16:15:24
- codex-game-triage59-s25 • exit=0 2026-12-17T16:16:59
- codex-game-triage60-s25 • exit=0 2026-12-17T16:17:37
- codex-podlasie-auto-kafle-03-s25 • exit=0 2026-12-17T16:10:57
- codex-podlasie-produkty13-s25 • exit=0 2026-12-17T15:36:41
- codex-podlasie-produkty4-s25 • exit=0 2026-12-17T06:44:34
- codex-podlasie-produkty5-s25 • exit=0 2026-12-17T06:45:35
- codex-podlasie-produkty6-s25 • exit=0 2026-12-17T06:44:38
- codex-podlasie-produkty8-s25 • exit=0 2026-12-17T06:46:59
- codex-podlasie-produkty9-s25 • exit=0 2026-12-17T06:47:30
- codex-post12-integ-s25 • exit=0 2026-12-03T23:15:56
- codex-post12-integ2-s25 • exit=0 2026-12-04T00:52:24
- codex-post12-integ3-s25 • exit=0 2026-12-04T03:30:48
- codex-post12-integ4-s25 • exit=0 2026-12-04T05:34:49
- mistral-review-integration2-s25 • exit=0 2026-12-02T22:11:57
- mistral-review-w20-vqa-s25 • exit=0 2026-12-02T20:18:32
- tile-podlaskie-061-109-s25 • exit=0 2026-12-17T16:06:36
- tile-podlaskie-062-108-s25 • exit=0 2026-12-17T15:59:59
- tile-podlaskie-063-098-s25 • exit=0 2026-12-17T12:18:59
- tile-podlaskie-063-099-s25 • exit=0 2026-12-17T11:55:01
- tile-podlaskie-071-087-s25 • exit=0 2026-12-17T10:04:35
- tile-podlaskie-088-145-s25 • exit=0 2026-12-17T16:05:43
- tile-podlaskie-088-146-s25 • exit=0 2026-12-17T16:12:01
- tile-podlaskie-089-138-s25 • exit=0 2026-12-17T16:18:00
- tile-podlaskie-094-134-s25 • exit=0 2026-12-17T12:53:18
- tile-podlaskie-104-074-s25 • exit=0 2026-12-17T12:10:13
