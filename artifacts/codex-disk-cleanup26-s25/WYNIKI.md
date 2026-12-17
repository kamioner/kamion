# Audyt dysków 2026-12-17T06:24:23 • codex-disk-cleanup26-s25

Wolne przed (B) C 55357186048, D 223554101248, E 288745144320. Pomiar Get-PSDrive. Rozmiary logiczne w bajtach bez punktów ponownej analizy. Równolegle działają inne zadania porządkowe.

## C:\Users\matma\Documents\Claude\kamion\.claude\worktrees

Top 30 z 78 katalogów. Ostatnia kolumna to game/Library wliczone w rozmiar (0 dla artifacts).

- win-build  67416577007  18830890837
- codex-podlasie-prep5-s25  39257314297  0
- codex-podlasie-popraw3-s25  15184842954  0
- tile-bialystok-dojlidy-gorne-s25  12987399139  0
- agent-a492e5af856a32ed3  11823904239  2878327423
- codex-odbior-g39-g41-s25  8928267070  2672213556
- agent-a1e9a7a0a869fb425  8484099738  580964730
- codex-g45-b2105-s25  5782828744  0
- codex-g45-b2113-s25  5782826880  0
- codex-g45-b2109-s25  5782826672  0
- codex-g45-b2111-s25  5782825411  0
- codex-g45-b2114-s25  5782824437  0
- codex-g45-b2104-s25  5782823333  0
- codex-g45-b2101-s25  5782819580  0
- codex-g45-b2103-s25  5782819024  0
- codex-g45-b2106-s25  5782818412  0
- codex-g45-b2110-s25  5782817385  0
- codex-g45-b2107-s25  5782817314  0
- codex-g45-b2112-s25  5782816858  0
- codex-g45-b2108-s25  5782812122  0
- codex-g45-b2102-s25  5782808107  0
- codex-g43-b1911-s25  5782406499  0
- codex-g44-b2015-s25  5778480161  0
- codex-g44-b2008-s25  5778479788  0
- codex-g44-b2010-s25  5778477559  0
- codex-g44-b2013-s25  5778476331  0
- codex-g44-b2014-s25  5778475044  0
- codex-g44-b2011-s25  5778474054  0
- codex-disk-cleanup24-s25  5778470257  0
- codex-g44-b2009-s25  5778468702  0
## D:\kamion-wt

Top 30 z 3 katalogów. Ostatnia kolumna to game/Library wliczone w rozmiar (0 dla artifacts).

- codex-build12-integ3-s25  5351529866  0
- codex-post12-integ4-s25  4754037599  0
- codex-post12-integ3-s25  4746410713  0
## E:\kamion-wt

Top 30 z 2 katalogów. Ostatnia kolumna to game/Library wliczone w rozmiar (0 dla artifacts).

- build12-s25  203835876722  48942055242
- codex-g11-polskie-nazwy-s25  4949317221  0
## C:\Users\matma\Documents\Claude\kamion\artifacts

Top 30 z 3461 katalogów. Ostatnia kolumna to game/Library wliczone w rozmiar (0 dla artifacts).

- codex-podlasie-odbior2-s25  38756125486  0
- codex-podlasie-odbior3-s25  16637649753  0
- codex-podlasie-prep2-s25  10039926117  0
- codex-gpu-vqa-podlasie-s25  4226637645  0
- codex-podlasie-prep-s25  3269479129  0
- codex-disk-cleanup17-s25  2082305155  0
- build12-s25  1643733354  0
- budget-w7-s24  1638993631  0
- fields-s24  1483576783  0
- s8-north-s24  1393570120  0
- banks-verges-s24  1248827546  0
- tile-bialystok-pieczurki-s25  1196130782  0
- plaza-barn-fix-s24  1136364102  0
- regen-wave-15-s25  1005138678  0
- vegetation-r3  970987956  0
- odbior-bialystok-bagnowka-s25  921073736  0
- codex-disk-cleanup19-s25  920142038  0
- impostor-rebake-s24  919332808  0
- klattow-s24  904681767  0
- odbior-bialystok-zawady-zachod-s25  891055711  0
- full-build-3-s24  870736887  0
- road-surface-s24  852185885  0
- tile-podlaskie-091-091-s25  822360325  0
- full-build-4-s24  816253066  0
- odbior-bialystok-dojlidy-stoczni-s25  813216793  0
- hv-wires-s24  804663286  0
- dk8-s8-s24  799120117  0
- codex-g25-anulowanie-s25  772779929  0
- g25-anulowanie-s25  772616176  0
- tile-podlaskie-104-127-s25  767908117  0
## D:\kamion-archive
Brak katalogu
## D:\kamion-backup
Brak katalogu

## Kontrola worktree

W chwili pierwszego porównania brak osieroconych katalogów fizycznych. Podczas ponownej kontroli poza rejestrem pojawił się codex-odbior-g39-g41-s25. Przedtem miał nieśledzone .gemini/ i error.log. W codex-podlasie-popraw3-s25 wykryto nieśledzone .meta.

W pierwszej pętli brak potwierdzonych usunięć. Przerwano pętlę po kolizjach odczytu rmwt z innymi zadaniami przy codex-game-triage44-s25 i codex-game-triage45-s25. Prune w trybie kontrolnym wykrył trwające usuwanie. Gałęzie pozostawiono.

## Usunięte przez to zadanie na C

Po ponownej kontroli wybranych zleceń G44 (exit=0, czysty status, poza kolejkami, merge-base --is-ancestor względem main, rmwt -DryRun i rmwt). Suma logiczna 23113905590 B.

- codex-g44-b2013-s25 5778476331 B
- codex-g44-b2014-s25 5778475044 B
- codex-g44-b2015-s25 5778480161 B
- codex-g44-b2011-s25 5778474054 B

## Cache i logi

Usunięto 22 katalogi cache (53 545 785 B na C, szczegóły w cache.txt obok raportu), po kontroli ścieżek i .meta. uv cache prune nie znalazł zbędnych wpisów. Brak cli-try*.log powyżej 50 000 000 B w drzewie artifacts bez junctionów. Nie utworzono ZIP.

Osierocony codex-odbior-g39-g41-s25 miał 1 982 453 487 B przed czyszczeniem cache. Pozostawiono resztę ze względu na 12 827 plików .meta i game/ProjectSettings. rmwt obsługuje tylko zarejestrowane worktree.

## Wynik końcowy

Pomiar 2026-12-17T06:39:06. Usunięte przez tę instancję łącznie 23 167 451 375 B logicznie na C. Zmiana wolnego miejsca obejmuje wszystkie procesy.

Dysk | Przed (B) | Po (B) | Zmiana (GB)
---|---:|---:|---:
C | 55357186048 | 367270572032 | 311.913
D | 223554101248 | 223554101248 | 0
E | 288745144320 | 288745144320 | 0

## Niescalone gałęzie lokalne z exit=

Dopasowanie po nazwie katalogu zlecenia. Łącznie 127. Do odbioru w pierwszej kolejności exit=0. Inne kody wymagają sprawdzenia.

- codex-b092-s25 (exit=0 2026-12-03T21:24:57)
- codex-b092fix-s25 (exit=0 2026-12-03T22:27:07)
- codex-b103-s25 (exit=0 2026-12-03T21:23:58)
- codex-b106-s25 (exit=0 2026-12-03T21:23:22)
- codex-b113-s25 (exit=0 2026-12-03T21:26:00)
- codex-b113fix-s25 (exit=0 2026-12-03T22:25:57)
- codex-b116-s25 (exit=0 2026-12-03T21:25:45)
- codex-b116fix-s25 (exit=0 2026-12-03T22:25:32)
- codex-b131-s25 (exit=0 2026-12-03T21:31:01)
- codex-b134-s25 (exit=0 2026-12-03T21:46:08)
- codex-b135-s25 (exit=0 2026-12-03T21:39:06)
- codex-b135fix-s25 (exit=0 2026-12-03T22:30:11)
- codex-b136-s25 (exit=0 2026-12-03T21:46:06)
- codex-b136fix-s25 (exit=0 2026-12-03T22:41:30)
- codex-b137-s25 (exit=0 2026-12-03T21:51:44)
- codex-b137fix-s25 (exit=0 2026-12-03T23:06:51)
- codex-b138-s25 (exit=0 2026-12-03T21:38:08)
- codex-b139-s25 (exit=0 2026-12-03T21:51:23)
- codex-b141-s25 (exit=0 2026-12-03T21:46:45)
- codex-b142-s25 (exit=0 2026-12-03T21:49:45)
- codex-b144-s25 (exit=0 2026-12-03T21:48:49)
- codex-b146-s25 (exit=0 2026-12-03T21:38:22)
- codex-b147-s25 (exit=0 2026-12-03T21:48:30)
- codex-b152-s25 (exit=0 2026-12-03T21:52:14)
- codex-b153-s25 (exit=0 2026-12-03T21:54:35)
- codex-b154-s25 (exit=0 2026-12-03T22:27:41)
- codex-b155-s25 (exit=0 2026-12-03T22:29:53)
- codex-b155fix-s25 (exit=0 2026-12-03T23:04:32)
- codex-b156-s25 (exit=0 2026-12-03T22:31:38)
- codex-b156fix-s25 (exit=0 2026-12-03T23:53:52)
- codex-b157-s25 (exit=0 2026-12-03T22:30:10)
- codex-b157fix-s25 (exit=0 2026-12-03T23:05:30)
- codex-b158-s25 (exit=0 2026-12-03T22:33:13)
- codex-b158fix-s25 (exit=0 2026-12-03T23:53:07)
- codex-b162-s25 (exit=0 2026-12-03T22:28:21)
- codex-b163-s25 (exit=0 2026-12-03T22:30:41)
- codex-b165-s25 (exit=0 2026-12-03T22:34:25)
- codex-b165fix-s25 (exit=0 2026-12-03T23:55:29)
- codex-b167-s25 (exit=0 2026-12-03T22:39:46)
- codex-b168-s25 (exit=0 2026-12-03T22:39:05)
- codex-b169-s25 (exit=0 2026-12-03T22:28:57)
- codex-b169fix-s25 (exit=0 2026-12-03T23:06:31)
- codex-b170-s25 (exit=0 2026-12-03T22:33:19)
- codex-b171-s25 (exit=0 2026-12-03T22:29:08)
- codex-b171fix-s25 (exit=0 2026-12-03T23:06:06)
- codex-b172-s25 (exit=0 2026-12-03T22:36:20)
- codex-b173-s25 (exit=0 2026-12-03T22:33:06)
- codex-b174-s25 (exit=0 2026-12-03T23:08:09)
- codex-b175-s25 (exit=0 2026-12-03T23:09:56)
- codex-b176-s25 (exit=0 2026-12-03T23:09:21)
- codex-b177-s25 (exit=0 2026-12-03T23:09:47)
- codex-b181-s25 (exit=0 2026-12-03T23:15:47)
- codex-b186-s25 (exit=0 2026-12-03T23:28:15)
- codex-b188-s25 (exit=0 2026-12-03T23:13:09)
- codex-b189-s25 (exit=0 2026-12-03T23:13:52)
- codex-b189fix-s25 (exit=0 2026-12-03T23:54:55)
- codex-b190-s25 (exit=0 2026-12-03T23:10:19)
- codex-b191-s25 (exit=0 2026-12-03T23:23:45)
- codex-b192-s25 (exit=0 2026-12-03T23:24:02)
- codex-b193-s25 (exit=0 2026-12-03T23:23:55)
- codex-b194-s25 (exit=0 2026-12-03T23:54:40)
- codex-b195-s25 (exit=0 2026-12-03T23:55:40)
- codex-b195fix-s25 (exit=0 2026-12-04T00:54:00)
- codex-b196-s25 (exit=0 2026-12-03T23:58:02)
- codex-b197-s25 (exit=0 2026-12-03T23:58:15)
- codex-b198-s25 (exit=0 2026-12-04T00:01:09)
- codex-b199-s25 (exit=0 2026-12-04T00:00:52)
- codex-b199fix-s25 (exit=0 2026-12-04T00:52:55)
- codex-b200-s25 (exit=0 2026-12-04T00:04:39)
- codex-b201-s25 (exit=0 2026-12-04T00:03:20)
- codex-b206-s25 (exit=0 2026-12-03T23:58:17)
- codex-b207-s25 (exit=0 2026-12-04T00:06:58)
- codex-b208-s25 (exit=0 2026-12-04T00:13:19)
- codex-b209-s25 (exit=0 2026-12-04T00:15:10)
- codex-b210-s25 (exit=0 2026-12-04T00:15:17)
- codex-b211-s25 (exit=0 2026-12-04T00:11:49)
- codex-b212-s25 (exit=0 2026-12-04T00:15:30)
- codex-b213-s25 (exit=0 2026-12-04T00:13:39)
- codex-b229-s25 (exit=0 2026-12-04T00:38:43)
- codex-b231-s25 (exit=0 2026-12-04T00:48:42)
- codex-b234-s25 (exit=0 2026-12-04T01:29:27)
- codex-b239-s25 (exit=0 2026-12-04T01:38:43)
- codex-b240-s25 (exit=0 2026-12-04T01:40:17)
- codex-b241-s25 (exit=0 2026-12-04T01:36:51)
- codex-b243-s25 (exit=0 2026-12-04T01:34:55)
- codex-b246-s25 (exit=0 2026-12-04T01:39:28)
- codex-b247-s25 (exit=0 2026-12-04T01:41:23)
- codex-b249-s25 (exit=0 2026-12-04T01:40:58)
- codex-b250-s25 (exit=0 2026-12-04T01:41:32)
- codex-b252-s25 (exit=0 2026-12-04T01:42:34)
- codex-b254-s25 (exit=0 2026-12-04T02:07:30)
- codex-b255-s25 (exit=0 2026-12-04T02:13:52)
- codex-b256-s25 (exit=0 2026-12-04T02:05:07)
- codex-b257-s25 (exit=0 2026-12-04T02:12:13)
- codex-b258-s25 (exit=0 2026-12-04T02:14:42)
- codex-b259-s25 (exit=0 2026-12-04T02:17:44)
- codex-b260-s25 (exit=0 2026-12-04T02:03:43)
- codex-b261-s25 (exit=0 2026-12-04T02:02:10)
- codex-b262-s25 (exit=0 2026-12-04T02:13:50)
- codex-b263-s25 (exit=0 2026-12-04T02:20:17)
- codex-b264-s25 (exit=0 2026-12-04T02:14:09)
- codex-b266-s25 (exit=0 2026-12-04T01:59:32)
- codex-b267-s25 (exit=0 2026-12-04T02:06:28)
- codex-b268-s25 (exit=0 2026-12-04T02:16:29)
- codex-b269-s25 (exit=0 2026-12-04T02:18:08)
- codex-b270-s25 (exit=0 2026-12-04T02:23:17)
- codex-b271-s25 (exit=0 2026-12-04T02:28:46)
- codex-b272-s25 (exit=0 2026-12-04T02:22:40)
- codex-b455-s25 (exit=0 2026-12-05T01:52:51)
- codex-b549-s25 (exit=0 2026-12-06T04:57:27)
- codex-b551-s25 (exit=0 2026-12-06T05:25:54)
- codex-b556-s25 (exit=0 2026-12-06T06:53:38)
- codex-g11-polskie-nazwy-s25 (exit=0 2026-12-12T14:57:09)
- codex-g40-b1606-s25 (exit=0 2026-12-17T06:30:47)
- codex-g40-b1607-s25 (exit=0 2026-12-17T06:32:06)
- codex-g40-b1608-s25 (exit=0 2026-12-17T06:33:40)
- codex-g40-b1609-s25 (exit=0 2026-12-17T06:35:13)
- codex-g40-b1610-s25 (exit=0 2026-12-17T06:37:10)
- codex-g40-b1612-s25 (exit=0 2026-12-17T06:38:51)
- codex-g40-b1613-s25 (exit=0 2026-12-17T06:37:07)
- codex-g45-b2114-s25 (exit=0 2026-12-17T04:46:49)
- codex-post12-integ-s25 (exit=0 2026-12-03T23:15:56)
- codex-post12-integ2-s25 (exit=0 2026-12-04T00:52:24)
- codex-post12-integ3-s25 (exit=0 2026-12-04T03:30:48)
- codex-post12-integ4-s25 (exit=0 2026-12-04T05:34:49)
- mistral-review-integration2-s25 (exit=0 2026-12-02T22:11:57)
- mistral-review-w20-vqa-s25 (exit=0 2026-12-02T20:18:32)

## Zmiany w trakcie pomiaru

Poniższe katalogi z początkowej listy C zniknęły z dysku i rejestru Git. Lista obejmuje również inne procesy oraz cztery potwierdzone usunięcia powyżej.

- codex-g41-b1714-s25 5777826522 B
- codex-g41-b1715-s25 5777818439 B
- codex-g42-b1801-s25 5777479957 B
- codex-g42-b1802-s25 5777807220 B
- codex-g42-b1803-s25 5777833309 B
- codex-g42-b1804-s25 5777816624 B
- codex-g42-b1805-s25 5777813658 B
- codex-g42-b1806-s25 5777834674 B
- codex-g42-b1807-s25 5777490008 B
- codex-g42-b1808-s25 5777895851 B
- codex-g42-b1809-s25 5778046781 B
- codex-g42-b1810-s25 5778034291 B
- codex-g42-b1811-s25 5777718342 B
- codex-g42-b1812-s25 5778044135 B
- codex-g42-b1813-s25 5778048495 B
- codex-g42-b1814-s25 5778039857 B
- codex-g42-b1815-s25 5778051702 B
- codex-g43-b1901-s25 5778052407 B
- codex-g43-b1902-s25 5778041650 B
- codex-g43-b1903-s25 5778057995 B
- codex-g43-b1904-s25 5778035110 B
- codex-g43-b1906-s25 5778037469 B
- codex-g43-b1907-s25 5778059958 B
- codex-g43-b1908-s25 5778051829 B
- codex-g43-b1909-s25 5778056485 B
- codex-g43-b1910-s25 5778052889 B
- codex-g43-b1911-s25 5782406499 B
- codex-g43-b1912-s25 5778048660 B
- codex-g43-b1913-s25 5778065987 B
- codex-g43-b1914-s25 5778042548 B
- codex-g43-b1915-s25 5778052599 B
- codex-g44-b2001-s25 5777724737 B
- codex-g44-b2002-s25 5778056689 B
- codex-g44-b2003-s25 5778046363 B
- codex-g44-b2004-s25 5778037265 B
- codex-g44-b2005-s25 5778101263 B
- codex-g44-b2006-s25 5778239613 B
- codex-g44-b2007-s25 5778399039 B
- codex-g44-b2008-s25 5778479788 B
- codex-g44-b2009-s25 5778468702 B
- codex-g44-b2010-s25 5778477559 B
- codex-g44-b2011-s25 5778474054 B
- codex-g44-b2012-s25 5778468118 B
- codex-g44-b2013-s25 5778476331 B
- codex-g44-b2014-s25 5778475044 B
- codex-g44-b2015-s25 5778480161 B
- codex-g45-b2101-s25 5782819580 B
- codex-g45-b2102-s25 5782808107 B
- codex-g45-b2103-s25 5782819024 B
- codex-g45-b2104-s25 5782823333 B
- codex-g45-b2105-s25 5782828744 B
- codex-g45-b2106-s25 5782818412 B
- codex-g45-b2107-s25 5782817314 B
- codex-g45-b2108-s25 5782812122 B
- codex-g45-b2109-s25 5782826672 B
- codex-g45-b2110-s25 5782817385 B
- codex-g45-b2111-s25 5782825411 B
- codex-g45-b2112-s25 5782816858 B
- codex-g45-b2113-s25 5782826880 B
- codex-game-triage42-s25 5777425373 B
- codex-game-triage43-s25 5777593831 B
- codex-game-triage44-s25 5777593607 B
- codex-game-triage45-s25 5778056286 B

## Decyzje lidera

- Po odbiorze wyników sprawdzić archiwizację codex-podlasie-odbior2-s25 i codex-podlasie-odbior3-s25 (łącznie 55,39 GB w pomiarze początkowym).
- Zweryfikować pozostałości codex-odbior-g39-g41-s25 i nieśledzone .meta w codex-podlasie-popraw3-s25. Uruchamiać jedną instancję sprzątania naraz.
- Bez Unity, visual-qa i testów GIS. Zakres obejmował porządki i raport, bez zmian generatora i gry.
