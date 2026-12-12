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

## Bilans na 2026-12-12 01:00:33 czasu lokalnego

| Dysk | Przed GB | Po głównym sprzątaniu GB | Na końcu GB | Zmiana netto GB |
|---|---:|---:|---:|---:|
| C | 118,377 | 123,181 | 127,863 | 9,486 |
| D | 73,181 | 98,969 | 22,533 | -50,648 |
| E | 116,665 | 114,465 | 33,792 | -82,873 |

GB = 10⁹ B. Na D usunięto łącznie 25670845449 B logicznych, w tym 1624353 B cache poza usuniętymi katalogami. Na C usunięto 792222 B i cache uv. Na E usunięto tylko puste struktury i dowiązania. Zmiana netto obejmuje wszystkie procesy. Liczba wpisów Git wzrosła w trakcie pracy z 46 do 74.

## Ranking z pomiaru rozpoczętego przed porządkami

Skan objął 49 pozycji worktree i 2002 katalogi artifacts. To pomiar rozłożony w czasie. Trzy puste pozostałości E zweryfikowano osobno przed usunięciem. tile-dw676-suprasl-01-s25 zniknął ze ścieżki podczas skanu, rozmiar UNVERIFIED. Brak cli-try*.log powyżej 50 000 000 B w skanowanych katalogach, bez ZIP.

### 30 największych worktree według rozmiaru fizycznego katalogu bez dowiązań

| Katalog | GB logiczne |
|---|---:|
| D:/kamion-wt/codex-slope2-w669-s25 | 21,421921 |
| E:/kamion-wt/tile-dw676-suprasl-03-s25 | 11,892494 |
| E:/kamion-wt/codex-g-odbior-s25 | 8,097321 |
| ./.claude/worktrees/tile-bialystok-bacieczki-polnoc-s25 | 7,606360 |
| E:/kamion-wt/tile-dw676-suprasl-02-s25 | 7,278925 |
| ./.claude/worktrees/tile-bialystok-pieczurki-s25 | 7,276548 |
| E:/kamion-wt/tile-bialystok-sienkiewicza-s25 | 7,189841 |
| E:/kamion-wt/tile-bialystok-skorupy-s25 | 7,110097 |
| ./.claude/worktrees/tile-bialystok-starosielce-klepacze-s25 | 7,059969 |
| E:/kamion-wt/codex-g-tryb-ekranu-s25 | 7,055387 |
| E:/kamion-wt/codex-g-zapis-przypisan-s25 | 6,962891 |
| ./.claude/worktrees/tile-bialystok-bacieczki-dobrzyniewo-s25 | 6,856790 |
| ./.claude/worktrees/tile-bialystok-piaski-s25 | 6,831257 |
| E:/kamion-wt/tile-bialystok-bema-s25 | 6,804296 |
| E:/kamion-wt/tile-bialystok-dojlidy-kolonia-s25 | 6,767851 |
| E:/kamion-wt/tile-bialystok-bagnowka-s25 | 6,676911 |
| ./.claude/worktrees/tile-bialystok-zawady-zachod-s25 | 6,404191 |
| ./.claude/worktrees/tile-bialystok-dojlidy-gorne-s25 | 5,851350 |
| ./.claude/worktrees/tile-bialystok-dojlidy-solniczki-s25 | 5,834190 |
| ./.claude/worktrees/tile-bialystok-starosielce-zachod-s25 | 5,699948 |
| ./.claude/worktrees/tile-bialystok-dojlidy-izabelin-s25 | 5,624627 |
| ./.claude/worktrees/tile-bialystok-pieczurki-grabowka-s25 | 5,611799 |
| ./.claude/worktrees/tile-bialystok-dojlidy-zabludowska-s25 | 5,604648 |
| ./.claude/worktrees/tile-bialystok-dojlidy-stoczni-s25 | 5,604614 |
| ./.claude/worktrees/tile-bialystok-bagnowka-sowlany-s25 | 5,544961 |
| E:/kamion-wt/tile-bialystok-antoniuk-s25 | 5,517395 |
| ./.claude/worktrees/tile-bialystok-bacieczki-lence-s25 | 5,497120 |
| D:/kamion-wt/codex-build12-integ3-s25 | 5,351530 |
| D:/kamion-wt/codex-post12-integ4-s25 | 4,759598 |
| D:/kamion-wt/codex-post12-integ3-s25 | 4,752572 |

### 30 największych katalogów artifacts

| Katalog | GB logiczne |
|---|---:|
| ./artifacts/record | 25,237597 |
| ./artifacts/codex-redo-runner-s25 | 19,316495 |
| ./artifacts/regen-wave-20-s25 | 14,523318 |
| ./artifacts/regen-wave-19-s25 | 13,879172 |
| ./artifacts/codex-slope2-w669-s25 | 5,830495 |
| ./artifacts/regen-wave-14-s24 | 4,201925 |
| ./artifacts/drive-feel-s24 | 3,486543 |
| ./artifacts/codex-w19-seams-s25 | 2,798496 |
| ./artifacts/codex-gis-fix-s24 | 2,461196 |
| ./artifacts/patches2-s24 | 2,090745 |
| ./artifacts/vqa-wave5 | 1,903314 |
| ./artifacts/fields4-s24 | 1,687874 |
| ./artifacts/budget-w7-s24 | 1,638994 |
| ./artifacts/fields-s24 | 1,483577 |
| ./artifacts/s8-north-s24 | 1,393570 |
| ./artifacts/banks-verges-s24 | 1,248828 |
| ./artifacts/plaza-barn-fix-s24 | 1,136364 |
| ./artifacts/regen-wave-15-s25 | 1,005139 |
| ./artifacts/vegetation-r3 | 0,970988 |
| ./artifacts/impostor-rebake-s24 | 0,919333 |
| ./artifacts/klattow-s24 | 0,904682 |
| ./artifacts/full-build-3-s24 | 0,870737 |
| ./artifacts/road-surface-s24 | 0,852186 |
| ./artifacts/full-build-4-s24 | 0,816253 |
| ./artifacts/hv-wires-s24 | 0,804663 |
| ./artifacts/dk8-s8-s24 | 0,799120 |
| ./artifacts/regen-wave-s24 | 0,718574 |
| ./artifacts/codex-physics-val-s25 | 0,671520 |
| ./artifacts/horizon-ring-s24 | 0,590985 |
| ./artifacts/far-forest-look-s24 | 0,572189 |

### Niepuste game/Library wliczone w worktree

- D:\kamion-wt\codex-slope2-w669-s25 — 3476347575 B
- E:\kamion-wt\codex-g-odbior-s25 — 3149418765 B
- E:\kamion-wt\codex-g-tryb-ekranu-s25 — 2345483115 B
- E:\kamion-wt\codex-g-zapis-przypisan-s25 — 2255716688 B

## Decyzje lidera

- Sprawdzić 98 pozycji lokalnych zmian w scalonym codex-build12-integ3-s25 przed usunięciem (5,352 GB). Polecenie kontroli git --no-optional-locks -C D:/kamion-wt/codex-build12-integ3-s25 status --short.
- Ustalić retencję artifacts/record i artifacts/codex-redo-runner-s25 (łącznie 44,554 GB). Zachowano oba katalogi.
- D:/kamion-archive 32 161 422 455 B i D:/kamion-backup 92 643 203 977 B zmierzono bez zmian.
- codex-g-tryb-ekranu-s25 był już oznaczony prunable i nie miał .git przy końcowej kontroli. Nie ingerowano w równoległe usuwanie. Nie usuwano gałęzi.
- Bez Unity, visual QA i testów GIS. Zmiany dotyczą wyłącznie porządków i raportu.

## Niescalone lokalne gałęzie z końcowym exit (119)

Porównanie z main 6da433c56. Lider powinien sprawdzić wynik przed scaleniem. Status dotyczy ostatniego uruchomienia zadania o nazwie gałęzi.

- codex-b092-s25 (exit=0)
- codex-b092fix-s25 (exit=0)
- codex-b103-s25 (exit=0)
- codex-b106-s25 (exit=0)
- codex-b113-s25 (exit=0)
- codex-b113fix-s25 (exit=0)
- codex-b116-s25 (exit=0)
- codex-b116fix-s25 (exit=0)
- codex-b131-s25 (exit=0)
- codex-b134-s25 (exit=0)
- codex-b135-s25 (exit=0)
- codex-b135fix-s25 (exit=0)
- codex-b136-s25 (exit=0)
- codex-b136fix-s25 (exit=0)
- codex-b137-s25 (exit=0)
- codex-b137fix-s25 (exit=0)
- codex-b138-s25 (exit=0)
- codex-b139-s25 (exit=0)
- codex-b141-s25 (exit=0)
- codex-b142-s25 (exit=0)
- codex-b144-s25 (exit=0)
- codex-b146-s25 (exit=0)
- codex-b147-s25 (exit=0)
- codex-b152-s25 (exit=0)
- codex-b153-s25 (exit=0)
- codex-b154-s25 (exit=0)
- codex-b155-s25 (exit=0)
- codex-b155fix-s25 (exit=0)
- codex-b156-s25 (exit=0)
- codex-b156fix-s25 (exit=0)
- codex-b157-s25 (exit=0)
- codex-b157fix-s25 (exit=0)
- codex-b158-s25 (exit=0)
- codex-b158fix-s25 (exit=0)
- codex-b162-s25 (exit=0)
- codex-b163-s25 (exit=0)
- codex-b165-s25 (exit=0)
- codex-b165fix-s25 (exit=0)
- codex-b167-s25 (exit=0)
- codex-b168-s25 (exit=0)
- codex-b169-s25 (exit=0)
- codex-b169fix-s25 (exit=0)
- codex-b170-s25 (exit=0)
- codex-b171-s25 (exit=0)
- codex-b171fix-s25 (exit=0)
- codex-b172-s25 (exit=0)
- codex-b173-s25 (exit=0)
- codex-b174-s25 (exit=0)
- codex-b175-s25 (exit=0)
- codex-b176-s25 (exit=0)
- codex-b177-s25 (exit=0)
- codex-b181-s25 (exit=0)
- codex-b186-s25 (exit=0)
- codex-b188-s25 (exit=0)
- codex-b189-s25 (exit=0)
- codex-b189fix-s25 (exit=0)
- codex-b190-s25 (exit=0)
- codex-b191-s25 (exit=0)
- codex-b192-s25 (exit=0)
- codex-b193-s25 (exit=0)
- codex-b194-s25 (exit=0)
- codex-b195-s25 (exit=0)
- codex-b195fix-s25 (exit=0)
- codex-b196-s25 (exit=0)
- codex-b197-s25 (exit=0)
- codex-b198-s25 (exit=0)
- codex-b199-s25 (exit=0)
- codex-b199fix-s25 (exit=0)
- codex-b200-s25 (exit=0)
- codex-b201-s25 (exit=0)
- codex-b206-s25 (exit=0)
- codex-b207-s25 (exit=0)
- codex-b208-s25 (exit=0)
- codex-b209-s25 (exit=0)
- codex-b210-s25 (exit=0)
- codex-b211-s25 (exit=0)
- codex-b212-s25 (exit=0)
- codex-b213-s25 (exit=0)
- codex-b229-s25 (exit=0)
- codex-b231-s25 (exit=0)
- codex-b234-s25 (exit=0)
- codex-b239-s25 (exit=0)
- codex-b240-s25 (exit=0)
- codex-b241-s25 (exit=0)
- codex-b243-s25 (exit=0)
- codex-b246-s25 (exit=0)
- codex-b247-s25 (exit=0)
- codex-b249-s25 (exit=0)
- codex-b250-s25 (exit=0)
- codex-b252-s25 (exit=0)
- codex-b254-s25 (exit=0)
- codex-b255-s25 (exit=0)
- codex-b256-s25 (exit=0)
- codex-b257-s25 (exit=0)
- codex-b258-s25 (exit=0)
- codex-b259-s25 (exit=0)
- codex-b260-s25 (exit=0)
- codex-b261-s25 (exit=0)
- codex-b262-s25 (exit=0)
- codex-b263-s25 (exit=0)
- codex-b264-s25 (exit=0)
- codex-b266-s25 (exit=0)
- codex-b267-s25 (exit=0)
- codex-b268-s25 (exit=0)
- codex-b269-s25 (exit=0)
- codex-b270-s25 (exit=0)
- codex-b271-s25 (exit=0)
- codex-b272-s25 (exit=0)
- codex-b455-s25 (exit=0)
- codex-b549-s25 (exit=0)
- codex-b551-s25 (exit=0)
- codex-b556-s25 (exit=0)
- codex-post12-integ-s25 (exit=0)
- codex-post12-integ2-s25 (exit=0)
- codex-post12-integ3-s25 (exit=0)
- codex-post12-integ4-s25 (exit=0)
- mistral-review-integration2-s25 (exit=0)
- mistral-review-w20-vqa-s25 (exit=0)
- tile-bialystok-dojlidy-kolonia-s25 (exit=0)
