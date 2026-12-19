# Porządki 19.12.2026

## Pomiar przed pracami

Wolne bajty według Get-PSDrive tuż przed skanowaniem (po pierwszym orientacyjnym odczycie).
- C 327289847808 B
- D 90279645184 B
- E 199026122752 B

Rozmiary logiczne w bajtach. Pominięto linki wewnętrzne i chronione katalogi. Aliasy z .claude/worktrees liczono raz na dysku docelowym, także C:\kamion-wt. Skan w trakcie innych prac, znikające katalogi mogą mieć niepełny pomiar.

### Worktree – 30 największych

| Katalog | B |
|---|---:|
| E:\kamion-wt\codex-podlasie-produkty27-s25 | 8518407701 |
| C:\kamion-wt\codex-g91-b6713-s25 | 6082929937 |
| C:\kamion-wt\codex-g91-b6710-s25 | 6082715818 |
| C:\kamion-wt\codex-g91-b6704-s25 | 6082396004 |
| C:\kamion-wt\codex-g91-b6708-s25 | 6079939625 |
| D:\kamion-wt\codex-g91-b6707-s25 | 6079867373 |
| D:\kamion-wt\codex-g98-b7411-s25 | 6079740014 |
| C:\kamion-wt\codex-g91-b6714-s25 | 6079189424 |
| C:\kamion-wt\codex-g91-b6715-s25 | 6078658852 |
| D:\kamion-wt\codex-g91-b6701-s25 | 6078627812 |
| D:\kamion-wt\codex-g91-b6702-s25 | 6078610271 |
| C:\kamion-wt\codex-g91-b6711-s25 | 6078488280 |
| C:\kamion-wt\codex-g91-b6709-s25 | 6078395622 |
| C:\kamion-wt\codex-g91-b6712-s25 | 6078235230 |
| D:\kamion-wt\codex-g91-b6706-s25 | 6078210547 |
| D:\kamion-wt\codex-game-triage96-s25 | 6078182642 |
| C:\kamion-wt\codex-game-triage95-s25 | 6078181334 |
| D:\kamion-wt\codex-disk-cleanup45-s25 | 6078175725 |
| C:\kamion-wt\codex-game-triage97-s25 | 6078175650 |
| D:\kamion-wt\codex-g91-b6705-s25 | 6078165492 |
| D:\kamion-wt\codex-g91-b6703-s25 | 6078098322 |
| C:\kamion-wt\codex-g98-b7410-s25 | 6077650332 |
| C:\kamion-wt\codex-g98-b7412-s25 | 6077650105 |
| C:\kamion-wt\codex-g98-b7415-s25 | 6077649872 |
| C:\kamion-wt\codex-g98-b7414-s25 | 6077648293 |
| D:\kamion-wt\codex-g98-b7413-s25 | 6077642658 |
| C:\kamion-wt\codex-game-triage98-s25 | 6077638800 |
| D:\kamion-wt\codex-podlasie-produkty31-s25 | 6077634280 |
| C:\kamion-wt\codex-podlasie-produkty30-s25 | 6070210563 |
| E:\kamion-wt\codex-podlasie-produkty29-s25 | 6069426508 |

### artifacts – 30 największych

| Katalog | B |
|---|---:|
| .\artifacts\lead-s25 | 347956146 |
| .\artifacts\codex-truck-merge-s25 | 208673016 |
| .\artifacts\neon-paving-s24-out | 206379960 |
| .\artifacts\fields2-s24 | 206299015 |
| .\artifacts\codex-odbior-g39-g41-s25 | 202977956 |
| .\artifacts\neon-farfield-s24 | 198531550 |
| .\artifacts\codex-b268-s25 | 197774293 |
| .\artifacts\codex-odbior-g45-g47-s25 | 195728315 |
| .\artifacts\codex-b975-s25 | 192484708 |
| .\artifacts\codex-odbior-g42-g44-s25 | 188812201 |
| .\artifacts\codex-odbior-g48-g50-s25 | 187588295 |
| .\artifacts\monument2-s24 | 186736383 |
| .\artifacts\codex-pc-low-ab-s25 | 186196232 |
| .\artifacts\codex-odbior-g51-g53-s25 | 185509156 |
| .\artifacts\codex-odbior-g36-g38-s25 | 180890447 |
| .\artifacts\rut-far-s24 | 179462662 |
| .\artifacts\tykocin-plaza-s24 | 178892185 |
| .\artifacts\codex-b978-s25 | 178779649 |
| .\artifacts\codex-odbior-g21-s25 | 175055351 |
| .\artifacts\codex-backlog-r305-s25 | 174603901 |
| .\artifacts\codex-dash-items-s24 | 173781149 |
| .\artifacts\forest-height-s24 | 172929424 |
| .\artifacts\night-polish-s24 | 172330530 |
| .\artifacts\codex-g5-opor-s25 | 171589777 |
| .\artifacts\neon-tykocin-facades-s24 | 171577099 |
| .\artifacts\forest2-s24 | 170834746 |
| .\artifacts\neon-bales-s24 | 170500730 |
| .\artifacts\odbior-bialystok-dojlidy-izabelin-s25 | 170070757 |
| .\artifacts\codex-b073-tyre-s25 | 168275273 |
| .\artifacts\codex-low-trees-s25 | 166264145 |

### game/Library
Nie znaleziono lokalnych katalogów.

D:\kamion-archive i D:\kamion-backup nie istnieją.

## Usunięte przez rmwt.ps1

Przywrócono brakujące aliasy trzech zarejestrowanych worktree. Każde miało exit=1, czysty git status i potwierdzony merge-base --is-ancestor względem main. Sprawdzono kolejki i wykonano DryRun. Gałęzie zachowano.
- E:\kamion-wt\codex-g82-b5802-s25 — 4903638814 B
- E:\kamion-wt\codex-g82-b5803-s25 — 4903683096 B
- C:\kamion-wt\codex-g82-b5805-s25 — 4903799144 B
Po pustej próbie wykonano git worktree prune. Poza rejestrem znaleziono tylko chroniony tile-bialystok-dojlidy-gorne-s25. Pozostawiono go bez zmian. Równoległych usunięć, m.in. triage91 i triage98, nie wliczono.

## Cache i logi

Skan wykazał 22 katalogi .pytest_cache (143160 B łącznie przed filtrowaniem). Automatyczna kontrola odrzuciła rekurencyjne usuwanie cache (blocked by policy). Brak lokalnych game/Temp, game/obj, __pycache__ i cli-try*.log powyżej 50 MB w skanowanym zakresie. Cache uv leży w AppData poza repo, więc go pozostawiono. Bez zmian gry, Unity, visual-qa i testów GIS.
