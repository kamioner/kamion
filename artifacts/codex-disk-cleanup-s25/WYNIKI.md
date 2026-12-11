# Porządki C, D i E — codex-disk-cleanup-s25

## Pomiar początkowy

Wolne bajty według Get-PSDrive przed czyszczeniem. C 118377009152, D 73180753920, E 116665470976.
Pomiar katalogów sumuje długości plików bez punktów ponownej analizy. Dane zmieniały się w trakcie skanowania. Wykluczono chronione nazwy i aliasy.

## Przebieg

- uv cache prune usunął 10 371 plików (443,3 MiB).
- Usunięto przez rmwt.ps1 D:/kamion-wt/codex-slope2-w669-s25 (21 421 921 131 B). Gałąź zachowana.
- codex-game-triage2-s25 (4 724 097 181 B) zniknął z rejestru podczas pomiaru bez mojego udziału.
- Usunięta pozostałość C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a13a4ba7b73214d27 (0 B, pliki 0, dowiązania 0).
- Usunięta pozostałość C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agy-critic-heroes-s25 (0 B, pliki 0, dowiązania 0).
- Usunięta pozostałość C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-jobs-etap26-s25 (792222 B, pliki 1, dowiązania 0).
- Usunięta pozostałość C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\regen-wave-7-s24 (0 B, pliki 0, dowiązania 0).
- Usunięta pozostałość D:\kamion-wt\codex-g-faza-wycieraczek-s25 (830363289 B, pliki 25415, dowiązania 0).
- Usunięta pozostałość D:\kamion-wt\codex-g-latarnie-na-szwie-s25 (3416936676 B, pliki 45039, dowiązania 0).
- Usunięta pozostałość E:\kamion-wt\redo-build12-seamfix-1 (0 B, pliki 0, dowiązania 7).
- Usunięta pozostałość E:\kamion-wt\redo-build12-seamfix-2 (0 B, pliki 0, dowiązania 7).
- Usunięta pozostałość E:\kamion-wt\w18-c4ba86cd-A-40990A3B7DD7 (0 B, pliki 0, dowiązania 162).
- Usunięto martwe dowiązanie redo-build12-redo2-1 (0 B danych).
- Usunięto martwe dowiązanie redo-build12-redo2-2 (0 B danych).
- Usunięto martwe dowiązanie redo-build12-redo2-3 (0 B danych).
- Usunięto martwe dowiązanie redo-build12-redo2-4 (0 B danych).

### Usunięte cache w zakończonych zleceniach (B)

- codex-post12-integ3-s25 .pytest_cache 436012
- codex-post12-integ3-s25 tools/audio/.pytest_cache 9958
- codex-post12-integ3-s25 tools/perf/.pytest_cache 2140
- codex-post12-integ3-s25 tools/worldgen/.pytest_cache 3878
- codex-post12-integ3-s25 tools/blender/truck/exterior/__pycache__ 679131
- codex-post12-integ4-s25 .pytest_cache 446856
- codex-post12-integ4-s25 tools/audio/.pytest_cache 10743
- codex-post12-integ4-s25 tools/perf/.pytest_cache 2140
- codex-post12-integ4-s25 tools/worldgen/.pytest_cache 4431
- codex-post12-integ4-s25 tools/blender/truck/exterior/__pycache__ 29064
