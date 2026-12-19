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

## Bilans 2026-12-19T03:08:36

GB = 10⁹ B. Zmiana netto obejmuje wszystkie procesy. Usunięto 14,711 GB logicznie.

| Dysk | Przed GB | Po GB | Zmiana netto GB | Usunięte logicznie GB |
|---|---:|---:|---:|---:|
| C | 327,290 | 269,226 | -58,064 | 4,904 |
| D | 90,280 | 53,270 | -37,010 | 0,000 |
| E | 199,026 | 233,854 | 34,828 | 9,807 |

## Niescalone względem a259c2330356ea391f0c734f54321033086fa007

Zakończone gałęzie z cli.status poza wyłączeniami imiennymi (196). Lider powinien przejrzeć wyniki z kodem 0, scalić zaakceptowane i powtórzyć kontrolę. Przy kodzie błędu sprawdzić log. Warto uzgodnić jeden proces usuwający worktree oraz osobno zdecydować o uv cache prune poza repo.

| Gałąź | exit | Worktree |
|---|---:|---|
| codex-b092-s25 | 0 | nie |
| codex-b092fix-s25 | 0 | nie |
| codex-b103-s25 | 0 | nie |
| codex-b106-s25 | 0 | nie |
| codex-b113-s25 | 0 | nie |
| codex-b113fix-s25 | 0 | nie |
| codex-b116-s25 | 0 | nie |
| codex-b116fix-s25 | 0 | nie |
| codex-b131-s25 | 0 | nie |
| codex-b134-s25 | 0 | nie |
| codex-b135-s25 | 0 | nie |
| codex-b135fix-s25 | 0 | nie |
| codex-b136-s25 | 0 | nie |
| codex-b136fix-s25 | 0 | nie |
| codex-b137-s25 | 0 | nie |
| codex-b137fix-s25 | 0 | nie |
| codex-b138-s25 | 0 | nie |
| codex-b139-s25 | 0 | nie |
| codex-b141-s25 | 0 | nie |
| codex-b142-s25 | 0 | nie |
| codex-b144-s25 | 0 | nie |
| codex-b146-s25 | 0 | nie |
| codex-b147-s25 | 0 | nie |
| codex-b152-s25 | 0 | nie |
| codex-b153-s25 | 0 | nie |
| codex-b154-s25 | 0 | nie |
| codex-b155-s25 | 0 | nie |
| codex-b155fix-s25 | 0 | nie |
| codex-b156-s25 | 0 | nie |
| codex-b156fix-s25 | 0 | nie |
| codex-b157-s25 | 0 | nie |
| codex-b157fix-s25 | 0 | nie |
| codex-b158-s25 | 0 | nie |
| codex-b158fix-s25 | 0 | nie |
| codex-b162-s25 | 0 | nie |
| codex-b163-s25 | 0 | nie |
| codex-b165-s25 | 0 | nie |
| codex-b165fix-s25 | 0 | nie |
| codex-b167-s25 | 0 | nie |
| codex-b168-s25 | 0 | nie |
| codex-b169-s25 | 0 | nie |
| codex-b169fix-s25 | 0 | nie |
| codex-b170-s25 | 0 | nie |
| codex-b171-s25 | 0 | nie |
| codex-b171fix-s25 | 0 | nie |
| codex-b172-s25 | 0 | nie |
| codex-b173-s25 | 0 | nie |
| codex-b174-s25 | 0 | nie |
| codex-b175-s25 | 0 | nie |
| codex-b176-s25 | 0 | nie |
| codex-b177-s25 | 0 | nie |
| codex-b181-s25 | 0 | nie |
| codex-b186-s25 | 0 | nie |
| codex-b188-s25 | 0 | nie |
| codex-b189-s25 | 0 | nie |
| codex-b189fix-s25 | 0 | nie |
| codex-b190-s25 | 0 | nie |
| codex-b191-s25 | 0 | nie |
| codex-b192-s25 | 0 | nie |
| codex-b193-s25 | 0 | nie |
| codex-b194-s25 | 0 | nie |
| codex-b195-s25 | 0 | nie |
| codex-b195fix-s25 | 0 | nie |
| codex-b196-s25 | 0 | nie |
| codex-b197-s25 | 0 | nie |
| codex-b198-s25 | 0 | nie |
| codex-b199-s25 | 0 | nie |
| codex-b199fix-s25 | 0 | nie |
| codex-b200-s25 | 0 | nie |
| codex-b201-s25 | 0 | nie |
| codex-b206-s25 | 0 | nie |
| codex-b207-s25 | 0 | nie |
| codex-b208-s25 | 0 | nie |
| codex-b209-s25 | 0 | nie |
| codex-b210-s25 | 0 | nie |
| codex-b211-s25 | 0 | nie |
| codex-b212-s25 | 0 | nie |
| codex-b213-s25 | 0 | nie |
| codex-b229-s25 | 0 | nie |
| codex-b231-s25 | 0 | nie |
| codex-b234-s25 | 0 | nie |
| codex-b239-s25 | 0 | nie |
| codex-b240-s25 | 0 | nie |
| codex-b241-s25 | 0 | nie |
| codex-b243-s25 | 0 | nie |
| codex-b246-s25 | 0 | nie |
| codex-b247-s25 | 0 | nie |
| codex-b249-s25 | 0 | nie |
| codex-b250-s25 | 0 | nie |
| codex-b252-s25 | 0 | nie |
| codex-b254-s25 | 0 | nie |
| codex-b255-s25 | 0 | nie |
| codex-b256-s25 | 0 | nie |
| codex-b257-s25 | 0 | nie |
| codex-b258-s25 | 0 | nie |
| codex-b259-s25 | 0 | nie |
| codex-b260-s25 | 0 | nie |
| codex-b261-s25 | 0 | nie |
| codex-b262-s25 | 0 | nie |
| codex-b263-s25 | 0 | nie |
| codex-b264-s25 | 0 | nie |
| codex-b266-s25 | 0 | nie |
| codex-b267-s25 | 0 | nie |
| codex-b268-s25 | 0 | nie |
| codex-b269-s25 | 0 | nie |
| codex-b270-s25 | 0 | nie |
| codex-b271-s25 | 0 | nie |
| codex-b272-s25 | 0 | nie |
| codex-b455-s25 | 0 | nie |
| codex-b549-s25 | 0 | nie |
| codex-b551-s25 | 0 | nie |
| codex-b556-s25 | 0 | nie |
| codex-disk-cleanup44-s25 | 0 | tak |
| codex-g11-polskie-nazwy-s25 | 0 | tak |
| codex-g50-b2609-s25 | 0 | tak |
| codex-g51-b2701-s25 | 0 | tak |
| codex-g51-b2702-s25 | 0 | tak |
| codex-g51-b2715-s25 | 0 | tak |
| codex-g54-b3001-s25 | 0 | tak |
| codex-g56-b3201-s25 | 0 | tak |
| codex-g56-b3207-s25 | 0 | tak |
| codex-g56-b3210-s25 | 0 | tak |
| codex-g56-b3214-s25 | 0 | tak |
| codex-g63-b3903-s25 | 0 | tak |
| codex-g63-b3907-s25 | 0 | tak |
| codex-g70-b4614-s25 | 0 | tak |
| codex-g71-b4703-s25 | 0 | tak |
| codex-g80-b5601-s25 | 0 | tak |
| codex-g91-b6701-s25 | 0 | tak |
| codex-g91-b6702-s25 | 0 | tak |
| codex-g91-b6703-s25 | 0 | tak |
| codex-g91-b6704-s25 | 0 | tak |
| codex-g91-b6705-s25 | 0 | tak |
| codex-g91-b6706-s25 | 0 | tak |
| codex-g91-b6707-s25 | 0 | tak |
| codex-g91-b6708-s25 | 0 | tak |
| codex-g91-b6709-s25 | 0 | tak |
| codex-g91-b6710-s25 | 0 | tak |
| codex-g91-b6711-s25 | 0 | tak |
| codex-g91-b6712-s25 | 0 | tak |
| codex-g91-b6713-s25 | 0 | tak |
| codex-g91-b6714-s25 | 0 | tak |
| codex-g91-b6715-s25 | 0 | tak |
| codex-g95-b7101-s25 | 0 | tak |
| codex-g95-b7102-s25 | 0 | tak |
| codex-g95-b7103-s25 | 0 | tak |
| codex-g95-b7104-s25 | 0 | tak |
| codex-g95-b7105-s25 | 0 | tak |
| codex-g95-b7108-s25 | 0 | tak |
| codex-g95-b7109-s25 | 0 | tak |
| codex-g95-b7110-s25 | 0 | tak |
| codex-g95-b7111-s25 | 0 | tak |
| codex-g95-b7112-s25 | 0 | tak |
| codex-g95-b7113-s25 | 0 | tak |
| codex-g98-b7410-s25 | 0 | tak |
| codex-g98-b7411-s25 | 0 | tak |
| codex-g98-b7412-s25 | 0 | tak |
| codex-g98-b7413-s25 | 0 | tak |
| codex-g98-b7414-s25 | 0 | tak |
| codex-g98-b7415-s25 | 0 | tak |
| codex-game-triage100-s25 | 0 | tak |
| codex-game-triage101-s25 | 0 | tak |
| codex-game-triage102-s25 | 0 | tak |
| codex-game-triage95-s25 | 0 | tak |
| codex-game-triage96-s25 | 0 | tak |
| codex-game-triage97-s25 | 0 | tak |
| codex-game-triage99-s25 | 0 | tak |
| codex-podlasie-produkty13-s25 | 0 | tak |
| codex-podlasie-produkty15-s25 | 0 | tak |
| codex-podlasie-produkty16-s25 | 0 | tak |
| codex-podlasie-produkty17-s25 | 0 | tak |
| codex-podlasie-produkty18-s25 | 0 | tak |
| codex-podlasie-produkty19-s25 | 0 | tak |
| codex-podlasie-produkty20-s25 | 0 | tak |
| codex-podlasie-produkty21-s25 | 0 | tak |
| codex-podlasie-produkty22-s25 | 0 | tak |
| codex-podlasie-produkty23-s25 | 0 | tak |
| codex-podlasie-produkty24-s25 | 0 | tak |
| codex-podlasie-produkty25-s25 | 0 | tak |
| codex-podlasie-produkty26-s25 | 0 | tak |
| codex-podlasie-produkty27-s25 | 0 | tak |
| codex-podlasie-produkty28-s25 | 0 | tak |
| codex-podlasie-produkty29-s25 | 0 | tak |
| codex-podlasie-produkty30-s25 | 0 | tak |
| codex-podlasie-produkty31-s25 | 0 | tak |
| codex-podlasie-produkty4-s25 | 0 | tak |
| codex-podlasie-produkty5-s25 | 0 | tak |
| codex-podlasie-produkty6-s25 | 0 | tak |
| codex-podlasie-produkty8-s25 | 0 | tak |
| codex-podlasie-produkty9-s25 | 0 | tak |
| codex-post12-integ-s25 | 0 | nie |
| codex-post12-integ2-s25 | 0 | nie |
| codex-post12-integ3-s25 | 0 | tak |
| codex-post12-integ4-s25 | 0 | tak |
| mistral-review-integration2-s25 | 0 | nie |
| mistral-review-w20-vqa-s25 | 0 | nie |
