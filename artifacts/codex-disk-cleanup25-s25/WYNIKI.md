# Przegląd dysków 17.12.2026

Wolne przed pomiarem w GB (10⁹ B) — C 53,252325376 · D 223,554101248 · E 288,745144320. D:\kamion-archive i D:\kamion-backup nie istnieją.

## 30 największych katalogów

Rozmiary logiczne bez punktów ponownej analizy. Skan podczas równoległych prac. Ścieżki C względem repo.

~~~
   203835876722 B  E:\kamion-wt\build12-s25
    67416577007 B  .claude\worktrees\win-build
    39181887805 B  .claude\worktrees\codex-podlasie-prep5-s25
    38756125486 B  artifacts\codex-podlasie-odbior2-s25
    16637649753 B  artifacts\codex-podlasie-odbior3-s25
    15184842954 B  .claude\worktrees\codex-podlasie-popraw3-s25
    12987399139 B  .claude\worktrees\tile-bialystok-dojlidy-gorne-s25
    11823904239 B  .claude\worktrees\agent-a492e5af856a32ed3
    10039926117 B  artifacts\codex-podlasie-prep2-s25
     8928267070 B  .claude\worktrees\codex-odbior-g39-g41-s25
     8484099738 B  .claude\worktrees\agent-a1e9a7a0a869fb425
     5782828744 B  .claude\worktrees\codex-g45-b2105-s25
     5782826880 B  .claude\worktrees\codex-g45-b2113-s25
     5782826672 B  .claude\worktrees\codex-g45-b2109-s25
     5782825411 B  .claude\worktrees\codex-g45-b2111-s25
     5782824437 B  .claude\worktrees\codex-g45-b2114-s25
     5782823333 B  .claude\worktrees\codex-g45-b2104-s25
     5782819580 B  .claude\worktrees\codex-g45-b2101-s25
     5782819024 B  .claude\worktrees\codex-g45-b2103-s25
     5782818412 B  .claude\worktrees\codex-g45-b2106-s25
     5782817385 B  .claude\worktrees\codex-g45-b2110-s25
     5782817314 B  .claude\worktrees\codex-g45-b2107-s25
     5782816858 B  .claude\worktrees\codex-g45-b2112-s25
     5782812122 B  .claude\worktrees\codex-g45-b2108-s25
     5782808107 B  .claude\worktrees\codex-g45-b2102-s25
     5782406499 B  .claude\worktrees\codex-g43-b1911-s25
     5778480161 B  .claude\worktrees\codex-g44-b2015-s25
     5778479788 B  .claude\worktrees\codex-g44-b2008-s25
     5778477559 B  .claude\worktrees\codex-g44-b2010-s25
     5778476331 B  .claude\worktrees\codex-g44-b2013-s25
~~~

## Niepuste game/Library w bajtach (część powyższego pomiaru)

~~~
.claude\worktrees\agent-a1e9a7a0a869fb425\game\Library|580964730
.claude\worktrees\agent-a492e5af856a32ed3\game\Library|2878327423
.claude\worktrees\codex-odbior-g39-g41-s25\game\Library|2672213556
.claude\worktrees\win-build\game\Library|18830890837
E:\kamion-wt\build12-s25\game\Library|48942055242
~~~

## Usunięte przez to zlecenie z C

rmwt.ps1, exit=0, czysty status Git i merge-base --is-ancestor względem main. Zachowano gałęzie. Razem 13 katalogów, 75176659842 B logicznie.

~~~
codex-g45-b2113-s25 5782826880
codex-g45-b2112-s25 5782816858
codex-g45-b2111-s25 5782825411
codex-g45-b2110-s25 5782817385
codex-g45-b2109-s25 5782826672
codex-g45-b2108-s25 5782812122
codex-g45-b2107-s25 5782817314
codex-g45-b2106-s25 5782818412
codex-g45-b2105-s25 5782828744
codex-g45-b2104-s25 5782823333
codex-g45-b2103-s25 5782819024
codex-g45-b2102-s25 5782808107
codex-g45-b2101-s25 5782819580
~~~

## Rejestr i osierocone katalogi

Po git worktree prune usunięto martwe dowiązanie codex-g32-b906-s25 na C (brak celu na D, 0 B danych celu). W trakcie kontroli równolegle znikały pliki codex-odbior-g39-g41-s25. Nie przypisuję ich do wyniku.

## Cache i logi

Usunięto 7 ignorowanych katalogów pytest i Pythona w codex-g45-b2114-s25 po podglądzie git clean -ndX. uv cache prune nie znalazł zbędnych wpisów. Brak cli-try*.log powyżej 50 MB w skanie, bez ZIP.

## Niescalone gałęzie z końcowym exit= (128)

Stan main d3589a9100. Dopasowanie po nazwie gałęzi i zadania, także bez worktree. Kody różne od zera wymagają sprawdzenia.

~~~
codex-b092-s25 exit=0
codex-b092fix-s25 exit=0
codex-b103-s25 exit=0
codex-b106-s25 exit=0
codex-b113-s25 exit=0
codex-b113fix-s25 exit=0
codex-b116-s25 exit=0
codex-b116fix-s25 exit=0
codex-b131-s25 exit=0
codex-b134-s25 exit=0
codex-b135-s25 exit=0
codex-b135fix-s25 exit=0
codex-b136-s25 exit=0
codex-b136fix-s25 exit=0
codex-b137-s25 exit=0
codex-b137fix-s25 exit=0
codex-b138-s25 exit=0
codex-b139-s25 exit=0
codex-b141-s25 exit=0
codex-b142-s25 exit=0
codex-b144-s25 exit=0
codex-b146-s25 exit=0
codex-b147-s25 exit=0
codex-b152-s25 exit=0
codex-b153-s25 exit=0
codex-b154-s25 exit=0
codex-b155-s25 exit=0
codex-b155fix-s25 exit=0
codex-b156-s25 exit=0
codex-b156fix-s25 exit=0
codex-b157-s25 exit=0
codex-b157fix-s25 exit=0
codex-b158-s25 exit=0
codex-b158fix-s25 exit=0
codex-b162-s25 exit=0
codex-b163-s25 exit=0
codex-b165-s25 exit=0
codex-b165fix-s25 exit=0
codex-b167-s25 exit=0
codex-b168-s25 exit=0
codex-b169-s25 exit=0
codex-b169fix-s25 exit=0
codex-b170-s25 exit=0
codex-b171-s25 exit=0
codex-b171fix-s25 exit=0
codex-b172-s25 exit=0
codex-b173-s25 exit=0
codex-b174-s25 exit=0
codex-b175-s25 exit=0
codex-b176-s25 exit=0
codex-b177-s25 exit=0
codex-b181-s25 exit=0
codex-b186-s25 exit=0
codex-b188-s25 exit=0
codex-b189-s25 exit=0
codex-b189fix-s25 exit=0
codex-b190-s25 exit=0
codex-b191-s25 exit=0
codex-b192-s25 exit=0
codex-b193-s25 exit=0
codex-b194-s25 exit=0
codex-b195-s25 exit=0
codex-b195fix-s25 exit=0
codex-b196-s25 exit=0
codex-b197-s25 exit=0
codex-b198-s25 exit=0
codex-b199-s25 exit=0
codex-b199fix-s25 exit=0
codex-b200-s25 exit=0
codex-b201-s25 exit=0
codex-b206-s25 exit=0
codex-b207-s25 exit=0
codex-b208-s25 exit=0
codex-b209-s25 exit=0
codex-b210-s25 exit=0
codex-b211-s25 exit=0
codex-b212-s25 exit=0
codex-b213-s25 exit=0
codex-b229-s25 exit=0
codex-b231-s25 exit=0
codex-b234-s25 exit=0
codex-b239-s25 exit=0
codex-b240-s25 exit=0
codex-b241-s25 exit=0
codex-b243-s25 exit=0
codex-b246-s25 exit=0
codex-b247-s25 exit=0
codex-b249-s25 exit=0
codex-b250-s25 exit=0
codex-b252-s25 exit=0
codex-b254-s25 exit=0
codex-b255-s25 exit=0
codex-b256-s25 exit=0
codex-b257-s25 exit=0
codex-b258-s25 exit=0
codex-b259-s25 exit=0
codex-b260-s25 exit=0
codex-b261-s25 exit=0
codex-b262-s25 exit=0
codex-b263-s25 exit=0
codex-b264-s25 exit=0
codex-b266-s25 exit=0
codex-b267-s25 exit=0
codex-b268-s25 exit=0
codex-b269-s25 exit=0
codex-b270-s25 exit=0
codex-b271-s25 exit=0
codex-b272-s25 exit=0
codex-b455-s25 exit=0
codex-b549-s25 exit=0
codex-b551-s25 exit=0
codex-b556-s25 exit=0
codex-disk-cleanup26-s25 exit=0
codex-g11-polskie-nazwy-s25 exit=0
codex-g40-b1606-s25 exit=0
codex-g40-b1607-s25 exit=0
codex-g40-b1608-s25 exit=0
codex-g40-b1609-s25 exit=0
codex-g40-b1610-s25 exit=0
codex-g40-b1612-s25 exit=0
codex-g40-b1613-s25 exit=0
codex-g45-b2114-s25 exit=0
codex-post12-integ-s25 exit=0
codex-post12-integ2-s25 exit=0
codex-post12-integ3-s25 exit=0
codex-post12-integ4-s25 exit=0
mistral-review-integration2-s25 exit=0
mistral-review-w20-vqa-s25 exit=0
~~~

## Wolne miejsce po sprzątaniu

Zmiana netto obejmuje wszystkie równoległe operacje. GB dziesiętne.

| Dysk | Przed | Po | Zmiana |
|---|---:|---:|---:|
| C | 53.252 | 367.12 | 313.868 |
| D | 223.554 | 223.554 | 0 |
| E | 288.745 | 288.745 | 0 |

## Decyzje lidera

- Zweryfikować odbiór i retencję artifacts/codex-podlasie-odbior2-s25 i odbior3-s25 (łącznie 55,39 GB w skanie).
- W codex-podlasie-popraw3-s25 wykryto nieśledzone .meta. Osierocony codex-odbior-g39-g41-s25 miał przy ponownej kontroli 1 939 594 182 B i 12 827 plików .meta. Nie usuwałem tych katalogów.
- Sprawdzić niescalone wyniki przed zwolnieniem kolejnych worktree. Nie zmieniano gry, nie uruchamiano Unity, visual-qa ani testów GIS.
