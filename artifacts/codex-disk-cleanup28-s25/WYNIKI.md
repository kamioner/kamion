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
## Wynik 2026-12-17T06:40:58
Dwa potwierdzone usunięcia na C — 11 555 018 980 B logicznie. Bilans dysków obejmuje inne procesy, w tym równoległe sprzątanie. GB dziesiętne.

| Dysk | Przed GB | Po GB | Zmiana GB |
|---|---:|---:|---:|
| C | 59,780 | 370,254 | 310,474 |
| D | 223,554 | 223,554 | 0,000 |
| E | 288,745 | 288,745 | 0,000 |
## Decyzje lidera
Sprawdzić pozostałość odbior-g39-g41 i ograniczyć disk-guard do jednej instancji na repo. Po odbiorze rozważyć archiwizację artifacts/codex-podlasie-odbior2-s25 i odbior3-s25 (łącznie 55,39 GB logicznie). Przejrzeć wyniki przed scaleniem.
## Niescalone względem main z końcowym exit — 133, w tym 133 z kodem 0
Lista według nazw lokalnych gałęzi i ostatniej linii cli.status. Kod różny od zera wymaga sprawdzenia.
- codex-b092-s25 — exit=0
- codex-b092fix-s25 — exit=0
- codex-b103-s25 — exit=0
- codex-b106-s25 — exit=0
- codex-b113-s25 — exit=0
- codex-b113fix-s25 — exit=0
- codex-b116-s25 — exit=0
- codex-b116fix-s25 — exit=0
- codex-b131-s25 — exit=0
- codex-b134-s25 — exit=0
- codex-b135-s25 — exit=0
- codex-b135fix-s25 — exit=0
- codex-b136-s25 — exit=0
- codex-b136fix-s25 — exit=0
- codex-b137-s25 — exit=0
- codex-b137fix-s25 — exit=0
- codex-b138-s25 — exit=0
- codex-b139-s25 — exit=0
- codex-b141-s25 — exit=0
- codex-b142-s25 — exit=0
- codex-b144-s25 — exit=0
- codex-b146-s25 — exit=0
- codex-b147-s25 — exit=0
- codex-b152-s25 — exit=0
- codex-b153-s25 — exit=0
- codex-b154-s25 — exit=0
- codex-b155-s25 — exit=0
- codex-b155fix-s25 — exit=0
- codex-b156-s25 — exit=0
- codex-b156fix-s25 — exit=0
- codex-b157-s25 — exit=0
- codex-b157fix-s25 — exit=0
- codex-b158-s25 — exit=0
- codex-b158fix-s25 — exit=0
- codex-b162-s25 — exit=0
- codex-b163-s25 — exit=0
- codex-b165-s25 — exit=0
- codex-b165fix-s25 — exit=0
- codex-b167-s25 — exit=0
- codex-b168-s25 — exit=0
- codex-b169-s25 — exit=0
- codex-b169fix-s25 — exit=0
- codex-b170-s25 — exit=0
- codex-b171-s25 — exit=0
- codex-b171fix-s25 — exit=0
- codex-b172-s25 — exit=0
- codex-b173-s25 — exit=0
- codex-b174-s25 — exit=0
- codex-b175-s25 — exit=0
- codex-b176-s25 — exit=0
- codex-b177-s25 — exit=0
- codex-b181-s25 — exit=0
- codex-b186-s25 — exit=0
- codex-b188-s25 — exit=0
- codex-b189-s25 — exit=0
- codex-b189fix-s25 — exit=0
- codex-b190-s25 — exit=0
- codex-b191-s25 — exit=0
- codex-b192-s25 — exit=0
- codex-b193-s25 — exit=0
- codex-b194-s25 — exit=0
- codex-b195-s25 — exit=0
- codex-b195fix-s25 — exit=0
- codex-b196-s25 — exit=0
- codex-b197-s25 — exit=0
- codex-b198-s25 — exit=0
- codex-b199-s25 — exit=0
- codex-b199fix-s25 — exit=0
- codex-b200-s25 — exit=0
- codex-b201-s25 — exit=0
- codex-b206-s25 — exit=0
- codex-b207-s25 — exit=0
- codex-b208-s25 — exit=0
- codex-b209-s25 — exit=0
- codex-b210-s25 — exit=0
- codex-b211-s25 — exit=0
- codex-b212-s25 — exit=0
- codex-b213-s25 — exit=0
- codex-b229-s25 — exit=0
- codex-b231-s25 — exit=0
- codex-b234-s25 — exit=0
- codex-b239-s25 — exit=0
- codex-b240-s25 — exit=0
- codex-b241-s25 — exit=0
- codex-b243-s25 — exit=0
- codex-b246-s25 — exit=0
- codex-b247-s25 — exit=0
- codex-b249-s25 — exit=0
- codex-b250-s25 — exit=0
- codex-b252-s25 — exit=0
- codex-b254-s25 — exit=0
- codex-b255-s25 — exit=0
- codex-b256-s25 — exit=0
- codex-b257-s25 — exit=0
- codex-b258-s25 — exit=0
- codex-b259-s25 — exit=0
- codex-b260-s25 — exit=0
- codex-b261-s25 — exit=0
- codex-b262-s25 — exit=0
- codex-b263-s25 — exit=0
- codex-b264-s25 — exit=0
- codex-b266-s25 — exit=0
- codex-b267-s25 — exit=0
- codex-b268-s25 — exit=0
- codex-b269-s25 — exit=0
- codex-b270-s25 — exit=0
- codex-b271-s25 — exit=0
- codex-b272-s25 — exit=0
- codex-b455-s25 — exit=0
- codex-b549-s25 — exit=0
- codex-b551-s25 — exit=0
- codex-b556-s25 — exit=0
- codex-disk-cleanup23-s25 — exit=0
- codex-disk-cleanup24-s25 — exit=0
- codex-disk-cleanup25-s25 — exit=0
- codex-disk-cleanup26-s25 — exit=0
- codex-disk-cleanup30-s25 — exit=0
- codex-g11-polskie-nazwy-s25 — exit=0
- codex-g40-b1606-s25 — exit=0
- codex-g40-b1607-s25 — exit=0
- codex-g40-b1608-s25 — exit=0
- codex-g40-b1609-s25 — exit=0
- codex-g40-b1610-s25 — exit=0
- codex-g40-b1612-s25 — exit=0
- codex-g40-b1613-s25 — exit=0
- codex-g40-b1615-s25 — exit=0
- codex-g45-b2114-s25 — exit=0
- codex-post12-integ-s25 — exit=0
- codex-post12-integ2-s25 — exit=0
- codex-post12-integ3-s25 — exit=0
- codex-post12-integ4-s25 — exit=0
- mistral-review-integration2-s25 — exit=0
- mistral-review-w20-vqa-s25 — exit=0
