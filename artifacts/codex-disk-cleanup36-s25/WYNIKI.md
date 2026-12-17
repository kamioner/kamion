# Przegląd dysków 18.12.2026 — codex-disk-cleanup36-s25
## Pomiar przed sprzątaniem
Wolne bajty według Get-PSDrive
"Name","Free"
"C","352123715584"
"D","187122442240"
"E","135789674496"

Rozmiary logiczne bez przechodzenia przez junctiony i dowiązania. Pominięto aktywne i chronione katalogi. Aliasy C: rozliczono pod fizycznym adresem. Zmierzono 24 worktree oraz 3431 katalogów artifacts. Skan nie zgłosił błędów. D:/kamion-archive i D:/kamion-backup nie istnieją.
## 30 największych katalogów przed sprzątaniem
| GB | Ścieżka |
|---:|---|
| 16.6376 | .\artifacts\codex-podlasie-odbior3-s25 |
| 5.8909 | C:\kamion-wt\codex-podlasie-auto-kafle-08-s25 |
| 5.8904 | C:\kamion-wt\codex-g63-b3907-s25 |
| 5.8801 | C:\kamion-wt\codex-g63-b3903-s25 |
| 5.8708 | E:\kamion-wt\codex-podlasie-produkty15-s25 |
| 5.864 | D:\kamion-wt\codex-podlasie-produkty16-s25 |
| 5.8586 | C:\kamion-wt\codex-disk-cleanup35-s25 |
| 5.822 | .\.claude\worktrees\codex-g56-b3210-s25 |
| 5.822 | .\.claude\worktrees\codex-g56-b3207-s25 |
| 5.822 | .\.claude\worktrees\codex-g56-b3214-s25 |
| 5.8158 | E:\kamion-wt\codex-podlasie-produkty13-s25 |
| 5.8152 | D:\kamion-wt\codex-g56-b3201-s25 |
| 5.7936 | .\.claude\worktrees\codex-g54-b3001-s25 |
| 5.7795 | .\.claude\worktrees\codex-g51-b2715-s25 |
| 5.7795 | .\.claude\worktrees\codex-g51-b2702-s25 |
| 5.7795 | .\.claude\worktrees\codex-g51-b2701-s25 |
| 5.7794 | .\.claude\worktrees\codex-g50-b2609-s25 |
| 5.7785 | .\.claude\worktrees\codex-podlasie-produkty5-s25 |
| 5.7785 | .\.claude\worktrees\codex-podlasie-produkty4-s25 |
| 5.7784 | .\.claude\worktrees\codex-podlasie-produkty8-s25 |
| 5.7784 | .\.claude\worktrees\codex-podlasie-produkty9-s25 |
| 5.7784 | .\.claude\worktrees\codex-podlasie-produkty6-s25 |
| 4.9493 | E:\kamion-wt\codex-g11-polskie-nazwy-s25 |
| 4.754 | D:\kamion-wt\codex-post12-integ4-s25 |
| 4.7464 | D:\kamion-wt\codex-post12-integ3-s25 |
| 0.3478 | .\artifacts\lead-s25 |
| 0.2844 | .\artifacts\codex-odbior-g34-g35-s25 |
| 0.2441 | .\artifacts\codex-odbior-g34-s25 |
| 0.2315 | .\artifacts\codex-build12-petla2-s25 |
| 0.2087 | .\artifacts\codex-truck-merge-s25 |
## Worktree i osierocone katalogi
Nie usuwano worktree ani gałęzi. Podgląd git worktree prune był pusty. Jedyny katalog poza rejestrem to chroniony tile-bialystok-dojlidy-gorne-s25. Kolejki queue.txt i research-pending.txt odczytano z artifacts/lead-s25. Git Bash mapuje /tmp na TEMP. Plików p i p2 brak.
## Niescalone gałęzie z exit=0 poza ochroną
Dla każdego wpisu git merge-base --is-ancestor z main zwrócił 1. Stan main 1a6efcfe8f.
- codex-disk-cleanup35-s25 — C — 5858636389 B
- codex-g63-b3903-s25 — C — 5880097798 B
- codex-g63-b3907-s25 — C — 5890431075 B
- codex-podlasie-auto-kafle-08-s25 — C — 5890888669 B
- codex-g50-b2609-s25 — C — 5779375280 B
- codex-g51-b2701-s25 — C — 5779453990 B
- codex-g51-b2702-s25 — C — 5779458975 B
- codex-g51-b2715-s25 — C — 5779464480 B
- codex-g54-b3001-s25 — C — 5793643900 B
- codex-g56-b3207-s25 — C — 5821964388 B
- codex-g56-b3210-s25 — C — 5821965227 B
- codex-g56-b3214-s25 — C — 5821960578 B
- codex-podlasie-produkty4-s25 — C — 5778466102 B
- codex-podlasie-produkty5-s25 — C — 5778467244 B
- codex-podlasie-produkty6-s25 — C — 5778436812 B
- codex-podlasie-produkty8-s25 — C — 5778447346 B
- codex-podlasie-produkty9-s25 — C — 5778446602 B
- codex-g56-b3201-s25 — D — 5815172345 B
- codex-podlasie-produkty16-s25 — D — 5864003881 B
- codex-post12-integ3-s25 — D — 4746410713 B
- codex-post12-integ4-s25 — D — 4754037599 B
- codex-g11-polskie-nazwy-s25 — E — 4949317221 B
- codex-podlasie-produkty13-s25 — E — 5815764666 B
- codex-podlasie-produkty15-s25 — E — 5870818067 B
## Cache i logi
Brak niepustych game/Library, game/Temp, game/obj i __pycache__ w zmierzonych worktree. Automatyczna kontrola odrzuciła usunięcie D:/kamion-wt/codex-podlasie-produkty16-s25/.pytest_cache (7158 B) także dla samych plików. Komunikat blocked by policy nie podał szczegółów. Przerwano własne uv cache prune podczas oczekiwania na blokadę innego procesu. Brak cli-try*.log powyżej 50 MB w sprawdzonych artifacts.
## Bilans w GB dziesiętnych
| Dysk | Przed | Po | Zmiana wolnego miejsca | Odzyskano w zadaniu |
|---|---:|---:|---:|---:|
| C | 352.123716 | 349.604741 | -2.518974 | 0 |
| D | 187.122442 | 175.083274 | -12.039168 | 0 |
| E | 135.789674 | 150.503313 | 14.713639 | 0 |
Zmiany wolnego miejsca obejmują równoległą pracę. Nie uruchamiano Unity, visual-qa ani testów GIS. Zmiany dotyczą tylko raportu.
## Decyzja lidera
24 worktree zajmują łącznie 136.605129347 GB logicznie. Po odbiorze produktów i scaleniu powtórzyć kwalifikację do rmwt. Najpierw sprawdzić git log --oneline main..codex-disk-cleanup35-s25. Ponowić uv cache prune po zwolnieniu blokady.
