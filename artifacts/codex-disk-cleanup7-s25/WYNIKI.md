# Porządkowanie dysków 14.12.2026

Start ok. 19:54. Wolne bajty C 64379981824, D 33308024832, E 20023644160. Pomiary logiczne pomijają dowiązania. Równoległe zlecenia zmieniają stan dysków i rejestr Git.

## Usunięte osierocone katalogi na C (bajty logiczne)

- codex-g16-masa-s25 — 1091466429
- codex-g16-wyplata-s25 — 1980199520
- codex-g17-lustra-s25 — 1923342319
- codex-g17-osie-s25 — 1032603438
- codex-g18-klienci-s25 — 1982002741
- codex-g18-luka-s25 — 1093366105
- codex-g18-mleczarnia-s25 — 1982009719
- codex-g18-objazd-s25 — 1982004656
- codex-g18-osie-s25 — 1093360833
- codex-g18-petla-s25 — 1981998207
- codex-g18-powrot-s25 — 1981995906
- codex-g18-rozbryzg-s25 — 1981998674
- codex-g18-rozjazd-s25 — 1981996542
- codex-g18-wiata-s25 — 1981998499
- codex-g18-wsie-s25 — 1093360066
- codex-g18-wycena-s25 — 1982007048
- codex-g18-wylot-s25 — 1982001460
- codex-g18-zapas-s25 — 1981995866
- codex-traffic-02-s25 — 1980107045
- codex-traffic-03-s25 — 1980216305
- odbior-bialystok-bacieczki-polnoc-s25 — 3903366729
- odbior-bialystok-bagnowka-s25 — 3438846408
- odbior-bialystok-pieczurki-grabowka-s25 — 7870433343
- odbior-bialystok-sienkiewicza-s25 — 2867636175
- odbior-bialystok-starosielce-zachod-s25 — 2867485819
- odbior-dw676-suprasl-02-s25 — 3182457641
- odbior-dw676-suprasl-03-s25 — 2840990602

npm cache verify odzyskał 41 986 727 B, pip cache purge usunął 14,7 MB. uv cache prune bez zmian.

## Cache zakończonych zleceń na C

- codex-g19-marza-s25 — 2470058764 B
- codex-g19-odnoga-s25 — 2266312765 B
- codex-odbior-g16-g18-s25 — 2661520519 B

- codex-g19-nabial-s25 — 2470155223 B

Łącznie 9868047271 B w 32 katalogach Library, __pycache__ i .pytest_cache.


## Bilans o 20:46 w bajtach

| Dysk | Przed | Po | Zmiana wolnego miejsca |
|---|---:|---:|---:|
| C | 64379981824 | 134078705664 | 69698723840 |
| D | 33308024832 | 33303568384 | -4456448 |
| E | 20023644160 | 16928804864 | -3094839296 |

Na C usunięto 27 osieroconych katalogów (62 041 248 095 B) oraz cache. Rozmiary logiczne nie uwzględniają współdzielonych bloków. Na D i E usunięto 0 B. Nie było kwalifikujących się zarejestrowanych worktree przy końcowej kontroli. Karty3 i traffic-03 zniknęły z rejestru w trakcie pracy. Nie uruchamiano rmwt ani usuwania gałęzi. Próbne git worktree prune -n -v bez wskazań. Brak cli-try*.log powyżej 50 MB w sprawdzonych artifacts poza wyłączeniami.

## Decyzje lidera

- Kierować nowe zadania na C. Najpierw odebrać produkty kafli na E (247 844 996 775 B katalogów w pomiarze) i D (165 109 989 375 B). Nie jest to prognoza odzysku. Brak Library i Temp w pomierzonych kaflach, nie znaleziono osobnych katalogów tmp w sprawdzonych lokalizacjach. Zachowano stage, derived i generated.
- E codex-g2-kalibracja-osi-s25 ma 4 346 353 610 B i figuruje na listach ochronnych. Na C pozostawiono stage w odbior-bialystok-dojlidy-zabludowska-s25 i odbior-bialystok-pieczurki-s25 oraz prywatne dane tile-bialystok-dojlidy-stoczni-s25.
- D kamion-backup 3 858 118 441 B. D kamion-archive nie znaleziono. Rozważyć archiwizację starych wyników z rankingu dopiero po weryfikacji odbioru.

## Niescalone gałęzie z końcowym exit (kontrola względem 5e303d2ab)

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
- codex-g11-polskie-nazwy-s25 — exit=0 2026-12-12T14:57:09
- codex-g19-nabial-s25 — exit=0 2026-12-14T20:41:01
- codex-post12-integ-s25 — exit=0 2026-12-03T23:15:56
- codex-post12-integ2-s25 — exit=0 2026-12-04T00:52:24
- codex-post12-integ3-s25 — exit=0 2026-12-04T03:30:48
- codex-post12-integ4-s25 — exit=0 2026-12-04T05:34:49
- mistral-review-integration2-s25 — exit=0 2026-12-02T22:11:57
- mistral-review-w20-vqa-s25 — exit=0 2026-12-02T20:18:32
- tile-podlaskie-064-084-s25 — exit=0 2026-12-14T20:22:11
- tile-podlaskie-101-078-s25 — exit=0 2026-12-14T20:36:23
- tile-podlaskie-101-080-s25 — exit=0 2026-12-14T20:36:12
- tile-podlaskie-102-081-s25 — exit=0 2026-12-14T20:23:17

## Pomiary w trakcie pracy

Skan kroczący od 19:55, bez junctionów. Stan sprzed usunięcia osieroconych katalogów uzupełniono z osobnego pomiaru. Część worktree zmieniła się lub zniknęła przed odczytem. Library wchodzi też w rozmiar worktree. Bez Unity, visual-qa i testów GIS, zakres porządkowy.

### C — do 30 największych katalogów w bajtach

- C: win-build — 146236750754
- C: codex-regen-generatory-s25 — 28989238342
- C: tile-bialystok-dojlidy-gorne-s25 — 12987399139
- C: agent-a492e5af856a32ed3 — 11823892192
- C: codex-petla-maczka-s25 — 11810693351
- C: tile-podlaskie-106-090-s25 — 9571192293
- C: agent-a1e9a7a0a869fb425 — 8484099738
- C: codex-g19-nabial-s25 — 7979671512
- C: codex-g19-siec-s25 — 7977490097
- C: odbior-bialystok-pieczurki-grabowka-s25 — 7870433343
- C: codex-g19-kaluza-s25 — 7765026784
- C: tile-podlaskie-105-093-s25 — 7619864088
- C: codex-g19-dach-s25 — 7603185123
- C: codex-g19-nazwa-s25 — 7551052403
- C: tile-podlaskie-104-095-s25 — 7155267531
- C: tile-podlaskie-106-093-s25 — 7098260134
- C: tile-podlaskie-105-094-s25 — 7095469711
- C: tile-podlaskie-105-095-s25 — 7040265812
- C: tile-podlaskie-106-092-s25 — 7034750269
- C: tile-podlaskie-105-090-s25 — 6922538678
- C: tile-podlaskie-106-091-s25 — 6905804370
- C: tile-bialystok-dojlidy-stoczni-s25 — 6597399724
- C: odbior-bialystok-dojlidy-zabludowska-s25 — 6212451017
- C: codex-disk-cleanup7-s25 — 5515549400
- C: codex-g19-plan-s25 — 5501923060
- C: codex-g19-tykocin-s25 — 5498920547
- C: codex-g19-palety-s25 — 5498914933
- C: codex-g19-wizyty-s25 — 5498912562
- C: odbior-bialystok-bacieczki-polnoc-s25 — 3903366729
- C: odbior-bialystok-bagnowka-s25 — 3438846408

### D — do 30 największych katalogów w bajtach

- D: tile-podlaskie-069-087-s25 — 8387507544
- D: tile-podlaskie-100-076-s25 — 7875733820
- D: tile-podlaskie-102-080-s25 — 7101813287
- D: tile-podlaskie-101-079-s25 — 6913404622
- D: tile-podlaskie-101-077-s25 — 6839370786
- D: tile-podlaskie-070-090-s25 — 6774569246
- D: tile-podlaskie-068-086-s25 — 6772940718
- D: tile-podlaskie-101-083-s25 — 6763479878
- D: tile-podlaskie-064-082-s25 — 6756252158
- D: tile-podlaskie-099-075-s25 — 6697240799
- D: tile-podlaskie-102-082-s25 — 6684754323
- D: tile-podlaskie-067-085-s25 — 6669464911
- D: tile-podlaskie-064-084-s25 — 6606492280
- D: tile-podlaskie-069-089-s25 — 6603440455
- D: tile-podlaskie-066-084-s25 — 6553066029
- D: tile-podlaskie-096-068-s25 — 6270661145
- D: tile-podlaskie-092-062-s25 — 6213130019
- D: tile-podlaskie-097-069-s25 — 6175866372
- D: tile-podlaskie-098-070-s25 — 6097347217
- D: tile-podlaskie-094-066-s25 — 6069918317
- D: tile-podlaskie-093-063-s25 — 6069211513
- D: tile-podlaskie-098-072-s25 — 6063873397
- D: tile-podlaskie-093-065-s25 — 6053020593
- D: tile-podlaskie-099-073-s25 — 6052693909
- D: tile-podlaskie-095-067-s25 — 6044736037
- D: codex-build12-integ3-s25 — 5351529866
- D: codex-post12-integ4-s25 — 4759104328
- D: codex-post12-integ3-s25 — 4751441118

### E — do 30 największych katalogów w bajtach

- E: build12-s25 — 203208273877
- E: codex-podlasie-odbior1-s25 — 13072922717
- E: tile-podlaskie-104-089-s25 — 8969482001
- E: tile-podlaskie-103-086-s25 — 8345368499
- E: tile-podlaskie-103-087-s25 — 8313213620
- E: tile-podlaskie-104-087-s25 — 8186182512
- E: tile-podlaskie-066-085-s25 — 8089298436
- E: tile-podlaskie-101-080-s25 — 7455000669
- E: tile-podlaskie-101-082-s25 — 7409272787
- E: tile-podlaskie-098-069-s25 — 7302751593
- E: tile-podlaskie-092-061-s25 — 7297335593
- E: tile-podlaskie-104-096-s25 — 7239736152
- E: tile-podlaskie-095-099-s25 — 7215619036
- E: tile-podlaskie-070-089-s25 — 7145184415
- E: tile-podlaskie-104-088-s25 — 7003988860
- E: tile-podlaskie-105-089-s25 — 6850258387
- E: tile-podlaskie-101-078-s25 — 6832845628
- E: tile-podlaskie-102-081-s25 — 6761383017
- E: tile-podlaskie-102-084-s25 — 6735372715
- E: tile-podlaskie-068-087-s25 — 6731674252
- E: tile-podlaskie-069-088-s25 — 6730604863
- E: tile-podlaskie-102-085-s25 — 6720637351
- E: tile-podlaskie-064-083-s25 — 6709940764
- E: tile-podlaskie-103-085-s25 — 6696267475
- E: tile-podlaskie-100-077-s25 — 6674844975
- E: tile-podlaskie-067-086-s25 — 6641121544
- E: tile-podlaskie-065-084-s25 — 6631139257
- E: tile-podlaskie-102-083-s25 — 6569052476
- E: tile-podlaskie-097-068-s25 — 6179859634
- E: tile-podlaskie-095-066-s25 — 6086885173

### artifacts — do 30 największych katalogów w bajtach

- regen-wave-20-s25 — 14523318211
- regen-wave-19-s25 — 13879171996
- codex-podlasie-prep2-s25 — 10039926117
- codex-bialystok-produkty2-s25 — 9985794102
- odbior-bialystok-dojlidy-kolonia-s25 — 9102770981
- codex-podlasie-odbior1-s25 — 6558073156
- codex-slope2-w669-s25 — 5830495486
- regen-wave-14-s24 — 4201925233
- drive-feel-s24 — 3486543423
- codex-podlasie-prep-s25 — 3269479129
- codex-w19-seams-s25 — 2798496305
- codex-gis-fix-s24 — 2461195814
- patches2-s24 — 2090744830
- vqa-wave5 — 1903314021
- fields4-s24 — 1687873739
- budget-w7-s24 — 1638993631
- fields-s24 — 1483576783
- s8-north-s24 — 1393570120
- banks-verges-s24 — 1248827546
- tile-bialystok-pieczurki-s25 — 1196130782
- plaza-barn-fix-s24 — 1136364102
- regen-wave-15-s25 — 1005138678
- vegetation-r3 — 970987956
- odbior-bialystok-bagnowka-s25 — 921073736
- impostor-rebake-s24 — 919332808
- klattow-s24 — 904681767
- odbior-bialystok-zawady-zachod-s25 — 891055711
- full-build-3-s24 — 870736887
- road-surface-s24 — 852185885
- full-build-4-s24 — 816253066

### Library — do 30 największych katalogów w bajtach

- E: build12-s25 — 49549308329
- C: win-build — 18830890837
- C: codex-petla-maczka-s25 — 3461477164
- E: codex-podlasie-odbior1-s25 — 3418287089
- C: agent-a492e5af856a32ed3 — 2878327423
- C: codex-g19-nabial-s25 — 2465809631
- C: codex-g19-siec-s25 — 2465550525
- C: codex-g19-kaluza-s25 — 2257271311
- E: codex-g2-kalibracja-osi-s25 — 2225117858
- C: codex-g19-dach-s25 — 2093198896
- C: codex-g19-nazwa-s25 — 2052740342
- C: codex-g17-lustra-s25 — 1494288320
- C: codex-g18-rozbryzg-s25 — 1492445404
- C: codex-g18-mleczarnia-s25 — 1492444719
- C: codex-g18-zapas-s25 — 1492443498
- C: codex-g18-klienci-s25 — 1492443226
- C: codex-g18-rozjazd-s25 — 1492442830
- C: codex-g18-wylot-s25 — 1492442530
- C: codex-g18-objazd-s25 — 1492442480
- C: codex-g18-powrot-s25 — 1492442296
- C: codex-g18-petla-s25 — 1492441602
- C: codex-g18-wycena-s25 — 1492440300
- C: codex-g18-wiata-s25 — 1492440298
- C: codex-traffic-03-s25 — 1492221472
- C: codex-g16-wyplata-s25 — 1492206142
- C: codex-traffic-02-s25 — 1492141228
- C: codex-g18-osie-s25 — 603806631
- C: codex-g18-wsie-s25 — 603804471
- C: codex-g18-luka-s25 — 603803851
- C: codex-g17-osie-s25 — 603556723
