# Porządki 12.12.2026 — codex-disk-cleanup3-s25
## Wynik 2026-12-12 13:02:04
Usunięto 5 worktree przez rmwt po DryRun i sprawdzeniu merge-base, 8 osieroconych katalogów oraz 21 katalogów cache. Łącznie 43396073723 B logicznie. Zmiana wolnego miejsca obejmuje równoległe operacje innych procesów.

|Dysk|Przed (B)|Po (B)|Zmiana (GB)|
|---|---:|---:|---:|
|C|34935717888|77091274752|42.156|
|D|91782852608|91782852608|0|
|E|193936760832|185734705152|-8.202|

## Decyzje lidera
- D — sprawdzić codex-post12-integ3-s25 i codex-post12-integ4-s25 przed scaleniem (łącznie 9,51 GB, bez Library).
- E — codex-g2-kalibracja-osi-s25 (4,35 GB) chroniony przez p i p2.
- C — potwierdzić archiwizację kafli tile-bialystok-bacieczki-polnoc-s25 i tile-bialystok-dojlidy-stoczni-s25 (łącznie 12,02 GB). Pozostawiono generated i prywatne derived. Sprawdzić retencję artifacts/regen-wave-20-s25 (14,52 GB).
- Nie uruchamiano Unity, visual-qa ani testów GIS. Zmiany dotyczą tylko porządków i raportu.

## Przed pomiarem (bajty wolne, 12/12/2026 12:54:08)
- C 34935717888
- D 91782852608
- E 193936760832

## Top 30 katalogów i osobny wykaz Library
Bajty logiczne, bez dowiązań i nazw chronionych. Library wliczone w worktree. Dane zmienne podczas skanu.

|Katalog|Bajty|
|---|---:|
|C:\Users\matma\Documents\Claude\kamion\artifacts\regen-wave-20-s25|14523318211|
|E:\kamion-wt\tile-bialystok-antoniuk-s25|14222783486|
|C:\Users\matma\Documents\Claude\kamion\artifacts\regen-wave-19-s25|13879171996|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-bialystok-dojlidy-gorne-s25|10092579299|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-bialystok-dojlidy-solniczki-s25|10090988983|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-bagnowka-sowlany-s25|9974488212|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-bialystok-piaski-s25|9593221355|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-bialystok-starosielce-klepacze-s25|8603710756|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-bagnowka-s25|8099427313|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-regen-generatory-s25|7890751166|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-dojlidy-stoczni-s25|7864126894|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-bacieczki-polnoc-s25|7673478148|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-bialystok-integ2-s25|7521890252|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25|7118922299|
|D:\kamion-wt\codex-g3-oferty-na-mapie-s25|7109419400|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-plynnosc-s25|7085690953|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-pieczurki-grabowka-s25|6906292165|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-starosielce-zachod-s25|6898205913|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-bacieczki-dobrzyniewo-s25|6891896944|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-zawady-zachod-s25|6867904985|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-dw676-suprasl-01-s25|6858520430|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-krywlany-olmonty-s25|6849593974|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-bialystok-dojlidy-stoczni-s25|6597786578|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-bema-s25|6393220798|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-dw676-suprasl-02-s25|6289106666|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-dojlidy-zabludowska-s25|6184236170|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-dw676-suprasl-03-s25|6183348510|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-dojlidy-izabelin-s25|6149014106|
|C:\Users\matma\Documents\Claude\kamion\artifacts\codex-slope2-w669-s25|5830495486|
|C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-skorupy-s25|5827400542|

### Library oraz archiwum i kopia (tylko pomiar)
- D:\kamion-wt\codex-g3-oferty-na-mapie-s25\game\Library 2256381697 B
- E:\kamion-wt\codex-g2-kalibracja-osi-s25\game\Library 2225117858 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-bialystok-integ-s25\game\Library 1491425797 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-bialystok-integ2-s25\game\Library 2587196511 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g3-anulowanie-przypisania-s25\game\Library 1493590516 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g4-ziarno-high-s25\game\Library 1491487651 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g5-dzialki-s25\game\Library 1491492172 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g6-plynnosc-kabiny-s25\game\Library 1491563115 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g6-profil-startowy-s25\game\Library 1491526727 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g7-hamowanie-s25\game\Library 1491562100 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g7-koniec-drogi-s25\game\Library 1491542757 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-plynnosc-s25\game\Library 2226290052 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\game\Library 2259264229 B
- D:\kamion-archive 32161422455 B
- D:\kamion-backup 92643203977 B

## Usunięte zarejestrowane worktree na C (rozmiar przed)
D bez kwalifikujących się worktree. Gałęzie zachowane.
- codex-b997-s25 4936243246 B
- codex-backlog-r310-s25 4936315293 B
- codex-bialystok-plan2-s25 4937897663 B
- codex-game-triage10-s25 4935968608 B
- research-bialystok-ulice-s25 4954907227 B

## Osierocone katalogi na C (bajty i commit scalenia)
- codex-bialystok-integ-s25 1728151930 B (ae64600f4 merge: codex-bialystok-integ-s25)
- codex-g3-anulowanie-przypisania-s25 1781531059 B (0c83ae947 merge: codex-g3-anulowanie-przypisania-s25)
- codex-g4-ziarno-high-s25 1779631836 B (b128ab87e merge: codex-g4-ziarno-high-s25)
- codex-g5-dzialki-s25 1778478140 B (e5895b1cf merge: codex-g5-dzialki-s25)
- codex-g6-plynnosc-kabiny-s25 1781887637 B (427676ec4 merge: codex-g6-plynnosc-kabiny-s25)
- codex-g6-profil-startowy-s25 1780618649 B (5c2156c2a merge: codex-g6-profil-startowy-s25)
- codex-g7-hamowanie-s25 1787865486 B (2ceeb61f9 merge: codex-g7-hamowanie-s25)
- codex-g7-koniec-drogi-s25 1781919040 B (003644e3f merge: codex-g7-koniec-drogi-s25)

## Cache i logi
uv cache prune nie znalazł zbędnych wpisów. Brak cli-try*.log powyżej 50 MiB w skanie. Poniżej usunięte cache (B).
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-plynnosc-s25\.pytest_cache 14571 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-plynnosc-s25\game\Library 2226290052 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-plynnosc-s25\tests\gis\__pycache__ 442652 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-plynnosc-s25\tools\worldgen\__pycache__ 28558 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-plynnosc-s25\tools\worldgen\qa\__pycache__ 81037 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-plynnosc-s25\tools\worldgen\roads\__pycache__ 1100531 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-plynnosc-s25\tools\worldgen\streetscape\__pycache__ 2691689 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-plynnosc-s25\tools\worldgen\terrain_mesh\__pycache__ 67468 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\.pytest_cache 16951 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\game\Library 2259264229 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\scripts\__pycache__ 165368 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\tests\dist\__pycache__ 44126 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\tests\gis\__pycache__ 430893 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\tests\scripts\__pycache__ 15588 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\tools\ui\__pycache__ 9570 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\tools\worldgen\__pycache__ 28558 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\tools\worldgen\navgraph\__pycache__ 88257 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\tools\worldgen\qa\__pycache__ 18123 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\tools\worldgen\roads\__pycache__ 1100531 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\tools\worldgen\streetscape\__pycache__ 2691689 B
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g8-start-s8-s25\tools\worldgen\terrain_mesh\__pycache__ 67468 B

## Niescalone gałęzie lokalne z exit= (120)
Stan względem main 6adcb60bf, poza wyłączeniami. Kod różny od zera wymaga sprawdzenia.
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
- codex-g8-plynnosc-s25 — exit=0 2026-12-12T12:50:35
- codex-g8-start-s8-s25 — exit=0 2026-12-12T12:54:08
- codex-post12-integ-s25 — exit=0 2026-12-03T23:15:56
- codex-post12-integ2-s25 — exit=0 2026-12-04T00:52:24
- codex-post12-integ3-s25 — exit=0 2026-12-04T03:30:48
- codex-post12-integ4-s25 — exit=0 2026-12-04T05:34:49
- mistral-review-integration2-s25 — exit=0 2026-12-02T22:11:57
- mistral-review-w20-vqa-s25 — exit=0 2026-12-02T20:18:32
