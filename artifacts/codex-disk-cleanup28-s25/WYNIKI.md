# Porządkowanie C, D i E — 17.12.2026
Wolne przed skanem w bajtach — C 59780136960, D 223554101248, E 288745144320. Pomiary logiczne bez junctionów, podczas równoległych operacji. Pominięto chronione artefakty build11, build12, record i redo-runner. Brak D:\kamion-archive i D:\kamion-backup.
## Największe katalogi przed sprzątaniem
### C — do 30 pozycji w bajtach (arts = artifacts, libs = game/Library)
- win-build — 67416577007
- codex-podlasie-prep5-s25 — 39499962858
- codex-podlasie-popraw3-s25 — 15184842954
- tile-bialystok-dojlidy-gorne-s25 — 12987399139
- agent-a492e5af856a32ed3 — 11823904239
- codex-odbior-g39-g41-s25 — 8928267070
- agent-a1e9a7a0a869fb425 — 8484099738
- codex-g45-b2105-s25 — 5782828744
- codex-g45-b2113-s25 — 5782826880
- codex-g45-b2109-s25 — 5782826672
- codex-g45-b2111-s25 — 5782825411
- codex-g45-b2114-s25 — 5782824437
- codex-g45-b2104-s25 — 5782823333
- codex-g45-b2101-s25 — 5782819580
- codex-g45-b2103-s25 — 5782819024
- codex-g45-b2106-s25 — 5782818412
- codex-g45-b2110-s25 — 5782817385
- codex-g45-b2107-s25 — 5782817314
- codex-g45-b2112-s25 — 5782816858
- codex-g45-b2108-s25 — 5782812122
- codex-g45-b2102-s25 — 5782808107
- codex-g43-b1911-s25 — 5782406499
- codex-disk-cleanup24-s25 — 5778733727
- codex-g44-b2015-s25 — 5778480161
- codex-g44-b2008-s25 — 5778479788
- codex-g44-b2010-s25 — 5778477559
- codex-g44-b2013-s25 — 5778476331
- codex-g44-b2014-s25 — 5778475044
- codex-g44-b2011-s25 — 5778474054
- codex-g44-b2009-s25 — 5778468702
### D — do 30 pozycji w bajtach (arts = artifacts, libs = game/Library)
- codex-build12-integ3-s25 — 5351529866
- codex-post12-integ4-s25 — 4754037599
- codex-post12-integ3-s25 — 4746410713
### E — do 30 pozycji w bajtach (arts = artifacts, libs = game/Library)
- build12-s25 — 203835876722
- codex-g11-polskie-nazwy-s25 — 4949317221
### arts — do 30 pozycji w bajtach (arts = artifacts, libs = game/Library)
- codex-podlasie-odbior2-s25 — 38756125486
- codex-podlasie-odbior3-s25 — 16637649753
- codex-podlasie-prep2-s25 — 10039926117
- codex-gpu-vqa-podlasie-s25 — 4226637645
- codex-podlasie-prep-s25 — 3269479129
- codex-disk-cleanup17-s25 — 2082305155
- budget-w7-s24 — 1638993631
- fields-s24 — 1483576783
- s8-north-s24 — 1393570120
- banks-verges-s24 — 1248827546
- tile-bialystok-pieczurki-s25 — 1196130782
- plaza-barn-fix-s24 — 1136364102
- regen-wave-15-s25 — 1005138678
- vegetation-r3 — 970987956
- odbior-bialystok-bagnowka-s25 — 921073736
- codex-disk-cleanup19-s25 — 920142038
- impostor-rebake-s24 — 919332808
- klattow-s24 — 904681767
- odbior-bialystok-zawady-zachod-s25 — 891055711
- full-build-3-s24 — 870736887
- road-surface-s24 — 852185885
- tile-podlaskie-091-091-s25 — 822360325
- full-build-4-s24 — 816253066
- odbior-bialystok-dojlidy-stoczni-s25 — 813216793
- hv-wires-s24 — 804663286
- dk8-s8-s24 — 799120117
- codex-g25-anulowanie-s25 — 772779929
- g25-anulowanie-s25 — 772616176
- tile-podlaskie-104-127-s25 — 767908117
- codex-g17-osie-s25 — 767535632
### libs — do 30 pozycji w bajtach (arts = artifacts, libs = game/Library)
- build12-s25 — 48942055242
- win-build — 18830890837
- agent-a492e5af856a32ed3 — 2878327423
- codex-odbior-g39-g41-s25 — 2672213556
- agent-a1e9a7a0a869fb425 — 580964730
## Usunięcia potwierdzone przez rmwt.ps1 na C (po sprawdzeniu exit=0, kolejek, czystości i is-ancestor main)
- codex-game-triage44-s25 — 5777593607 B
- codex-game-triage42-s25 — 5777425373 B
## Katalogi osierocone
Na początku brak. Po równoległych operacjach pozostał codex-odbior-g39-g41-s25 (1 939 594 182 B, exit=0, scalony, bez .git i junctionów). Automatyczna kontrola odrzuciła Remove-Item -Recurse jako blocked by policy. Nie przypisuję sobie usunięcia. W trakcie pracy inne katalogi znikały podczas skanowania rmwt, nie zaliczam niepotwierdzonych prób. Wykonano git worktree prune. Gałęzie zachowane.
## Cache i logi
uv cache prune nie znalazł zbędnych wpisów. Brak cli-try*.log powyżej 50 MB w skanowanym zakresie. Bez osobnych usunięć Library, Temp, obj ani cache Pythona poza usuniętymi drzewami. Pominięto m.in. popraw3 z nieśledzonymi .meta. Bez zmian gry, Unity, visual-qa i testów GIS.
