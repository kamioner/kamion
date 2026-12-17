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
