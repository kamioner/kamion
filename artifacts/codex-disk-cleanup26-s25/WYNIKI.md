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
