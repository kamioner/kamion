# Porządki 17–18.12.2026 — codex-disk-cleanup35-s25
## Bilans
Usunięto 27 scalonych worktree i 14 katalogów cache. Zweryfikowano brak ścieżek i rejestracji po usunięciu. Gałęzie zachowane. Odczyt rejestru 18.12 o 00:14 — 83 katalogi fizyczne, 60 chronionych, 1 aktywny poza ochroną, 22 oczekujące, 0 osieroconych i 0 pozostałych kandydatów po filtrach.

| Dysk | Wolne przed GiB | Wolne po GiB | Zmiana GiB | Usunięte GB logiczne z cache | Worktree |
|---|---:|---:|---:|---:|---:|
| C | 82.194 | 326.627 | 244.433 | 70.507259061 | 12 |
| D | 55.443 | 174.271 | 118.828 | 23.409064234 | 4 |
| E | 38.548 | 113.102 | 74.554 | 64.310569032 | 11 |

Razem 158226892327 B. Zmiana wolnego miejsca obejmuje cudze operacje. Rozmiary logiczne nie uwzględniają alokacji, kompresji ani współdzielenia bloków. Początek 17.12 ok. 19:21, koniec 18.12 00:14.
## Usunięte przez rmwt.ps1
Sprawdzano exit=0, kolejki lidera i dostępną lokalizację /tmp, scalenie z main, czystość Git, junction derived i DryRun. Wykonano git worktree prune po czystym podglądzie. W trakcie równoległych usunięć część prób DryRun przerwał brak ścieżek. Nie doliczono ich do wyniku. Katalog b2901 znikał podczas cudzego rmwt i ostatecznie zniknął. Nie usuwano ręcznie sierot.
- D:\kamion-wt\codex-g60-b3615-s25 — 5854210179 B
- C:\kamion-wt\codex-g60-b3612-s25 — 5854661839 B
- C:\kamion-wt\codex-g60-b3613-s25 — 5854661282 B
- C:\kamion-wt\codex-g60-b3614-s25 — 5854676277 B
- D:\kamion-wt\codex-podlasie-auto-kafle-05-s25 — 5858131750 B
- D:\kamion-wt\codex-podlasie-produkty14-s25 — 5825488469 B
- E:\kamion-wt\codex-g60-b3611-s25 — 5854657283 B
- C:\kamion-wt\codex-game-triage62-s25 — 5866889125 B
- C:\kamion-wt\codex-game-triage63-s25 — 5866936622 B
- C:\kamion-wt\codex-podlasie-auto-kafle-06-s25 — 5866883972 B
- D:\kamion-wt\codex-game-triage61-s25 — 5866888487 B
- E:\kamion-wt\codex-g60-b3601-s25 — 5856269821 B
- E:\kamion-wt\codex-g60-b3610-s25 — 5854194307 B
- E:\kamion-wt\codex-g56-b3202-s25 — 5815491945 B
- E:\kamion-wt\codex-g55-b3104-s25 — 5811339863 B
- E:\kamion-wt\codex-g55-b3103-s25 — 5811346201 B
- E:\kamion-wt\codex-g53-b2911-s25 — 5779687945 B
- E:\kamion-wt\codex-g61-b3715-s25 — 5878823367 B
- C:\kamion-wt\codex-g61-b3701-s25 — 5890070791 B
- C:\kamion-wt\codex-g61-b3702-s25 — 5890069516 B
- C:\kamion-wt\codex-g61-b3704-s25 — 5890073577 B
- C:\kamion-wt\codex-g61-b3706-s25 — 5892173838 B
- C:\kamion-wt\codex-g61-b3709-s25 — 5890071276 B
- C:\kamion-wt\codex-podlasie-auto-kafle-07-s25 — 5890055156 B
- E:\kamion-wt\codex-g62-b3802-s25 — 5878345639 B
- E:\kamion-wt\codex-g62-b3804-s25 — 5878345114 B
- E:\kamion-wt\codex-g63-b3914-s25 — 5892053231 B
## Cache i logi
Usunięte nieśledzone cache w bajtach po sprawdzeniu linków i .meta. W sprawdzonych zakończonych niechronionych worktree nie stwierdzono Library, Temp ani obj wymagających czyszczenia. W skanie dozwolonych artifacts brak cli-try*.log > 50 MB. Cache uv poza repo w AppData pozostawiono zgodnie z ograniczeniem katalogów użytkownika.
- 7158 D:\kamion-wt\codex-podlasie-produkty14-s25\.pytest_cache
- 432801 D:\kamion-wt\codex-podlasie-produkty14-s25\tests\gis\__pycache__
- 28486 D:\kamion-wt\codex-podlasie-produkty14-s25\tools\worldgen\__pycache__
- 18087 D:\kamion-wt\codex-podlasie-produkty14-s25\tools\worldgen\qa\__pycache__
- 1100203 D:\kamion-wt\codex-podlasie-produkty14-s25\tools\worldgen\roads\__pycache__
- 2691290 D:\kamion-wt\codex-podlasie-produkty14-s25\tools\worldgen\streetscape\__pycache__
- 67324 D:\kamion-wt\codex-podlasie-produkty14-s25\tools\worldgen\terrain_mesh\__pycache__
- 7158 E:\kamion-wt\codex-g62-b3803-s25\.pytest_cache
- 7158 E:\kamion-wt\codex-podlasie-produkty15-s25\.pytest_cache
- 7158 C:\kamion-wt\codex-g61-b3701-s25\.pytest_cache
- 7158 C:\kamion-wt\codex-g61-b3703-s25\.pytest_cache
- 7158 C:\kamion-wt\codex-g61-b3706-s25\.pytest_cache
- 7158 C:\kamion-wt\codex-g61-b3707-s25\.pytest_cache
- 7158 C:\kamion-wt\codex-g61-b3708-s25\.pytest_cache
## Niescalone zakończone w rejestrze (42)
Stan względem main 1a6efcfe8f. Protect oznacza wyłączenie niezależne od scalenia.
- codex-g50-b2609-s25 (exit=0, pending)
- codex-g51-b2701-s25 (exit=0, pending)
- codex-g51-b2702-s25 (exit=0, pending)
- codex-g51-b2715-s25 (exit=0, pending)
- codex-g54-b3001-s25 (exit=0, pending)
- codex-g56-b3207-s25 (exit=0, pending)
- codex-g56-b3210-s25 (exit=0, pending)
- codex-g56-b3214-s25 (exit=0, pending)
- codex-podlasie-produkty4-s25 (exit=0, pending)
- codex-podlasie-produkty5-s25 (exit=0, pending)
- codex-podlasie-produkty6-s25 (exit=0, pending)
- codex-podlasie-produkty8-s25 (exit=0, pending)
- codex-podlasie-produkty9-s25 (exit=0, pending)
- tile-podlaskie-060-110-s25 (exit=0, protect)
- tile-podlaskie-090-138-s25 (exit=0, protect)
- tile-podlaskie-101-144-s25 (exit=0, protect)
- tile-podlaskie-104-074-s25 (exit=0, protect)
- codex-g56-b3201-s25 (exit=0, pending)
- codex-podlasie-produkty16-s25 (exit=0, pending)
- codex-post12-integ3-s25 (exit=0, pending)
- codex-post12-integ4-s25 (exit=0, pending)
- tile-podlaskie-063-099-s25 (exit=0, protect)
- tile-podlaskie-066-110-s25 (exit=0, protect)
- tile-podlaskie-071-086-s25 (exit=0, protect)
- tile-podlaskie-107-067-s25 (exit=0, protect)
- codex-g11-polskie-nazwy-s25 (exit=0, pending)
- codex-podlasie-produkty13-s25 (exit=0, pending)
- codex-podlasie-produkty15-s25 (exit=0, pending)
- tile-podlaskie-063-098-s25 (exit=0, protect)
- tile-podlaskie-067-114-s25 (exit=0, protect)
- tile-podlaskie-068-100-s25 (exit=0, protect)
- tile-podlaskie-068-115-s25 (exit=0, protect)
- tile-podlaskie-071-087-s25 (exit=0, protect)
- tile-podlaskie-088-145-s25 (exit=0, protect)
- tile-podlaskie-094-134-s25 (exit=0, protect)
- codex-g63-b3903-s25 (exit=0, pending)
- codex-g63-b3907-s25 (exit=0, pending)
- tile-podlaskie-061-098-s25 (exit=0, protect)
- tile-podlaskie-068-116-s25 (exit=0, protect)
- tile-podlaskie-086-136-s25 (exit=0, protect)
- tile-podlaskie-086-137-s25 (exit=0, protect)
- tile-podlaskie-087-136-s25 (exit=0, protect)
## Pomiar bazowy — 30 największych worktree w bajtach
Pierwszy odczyt 147 fizycznych katalogów, 38 kandydatów, zero sierot. Skan rozciągnięty w czasie, bez punktów ponownej analizy. Uwzględniono fizyczne cele aliasów także na C:\kamion-wt. Część katalogów zniknęła lub zmieniła się podczas pomiaru, więc ranking nie jest jednoczesną migawką. Dla usuwanych pierwszeństwo ma osobny pomiar bezpośrednio przed próbą.
- 203835876722 E:\kamion-wt\build12-s25
- 67416577007 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build
- 12987399139 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-bialystok-dojlidy-gorne-s25
- 11823904239 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3
- 8779040394 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-089-078-s25
- 8749629290 E:\kamion-wt\tile-podlaskie-063-098-s25
- 8484099738 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425
- 8047141583 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-099-143-s25
- 7863938374 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-098-143-s25
- 7773218442 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-100-144-s25
- 7746923892 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-090-138-s25
- 7670479172 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-102-145-s25
- 7651159858 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-103-150-s25
- 7624956671 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-101-145-s25
- 7608634622 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-088-078-s25
- 7542939256 E:\kamion-wt\tile-podlaskie-084-081-s25
- 7519455912 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-103-149-s25
- 7496781731 E:\kamion-wt\tile-podlaskie-074-101-s25
- 7493709993 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-101-144-s25
- 7484208919 D:\kamion-wt\tile-podlaskie-103-146-s25
- 7468279188 C:\kamion-wt\tile-podlaskie-083-081-s25
- 7464151403 D:\kamion-wt\tile-podlaskie-063-099-s25
- 7459186899 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-089-077-s25
- 7305226295 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-060-110-s25
- 7228579664 E:\kamion-wt\tile-podlaskie-082-083-s25
- 7065381741 E:\kamion-wt\tile-podlaskie-072-101-s25
- 6684664368 D:\kamion-wt\tile-podlaskie-081-083-s25
- 5859048978 D:\kamion-wt\codex-g60-b3606-s25
- 5859014843 D:\kamion-wt\codex-g60-b3609-s25
- 5859008605 E:\kamion-wt\codex-g60-b3608-s25
## Niepuste game/Library — wszystkie chronione, bajty
- 48942055242 E:\kamion-wt\build12-s25
- 18830890837 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build
- 2878327423 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3
- 580964730 C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425
## 30 największych katalogów artifacts w bajtach
Pierwszy ukończony skan poza build11-s25, build12-s25, record i codex-redo-runner-s25. D:\kamion-archive i D:\kamion-backup nie znaleziono.
- codex-podlasie-odbior2-s25 38756125486
- codex-podlasie-odbior3-s25 16637649753
- codex-podlasie-prep2-s25 10039926117
- codex-gpu-vqa-podlasie-s25 4226637645
- codex-podlasie-prep-s25 3269479129
- codex-disk-cleanup17-s25 2082305155
- budget-w7-s24 1638993631
- fields-s24 1483576783
- s8-north-s24 1393570120
- banks-verges-s24 1248827546
- tile-bialystok-pieczurki-s25 1196130782
- plaza-barn-fix-s24 1136364102
- regen-wave-15-s25 1005138678
- vegetation-r3 970987956
- odbior-bialystok-bagnowka-s25 921073736
- codex-disk-cleanup19-s25 920142038
- impostor-rebake-s24 919332808
- klattow-s24 904681767
- odbior-bialystok-zawady-zachod-s25 891055711
- full-build-3-s24 870736887
- road-surface-s24 852185885
- tile-podlaskie-091-091-s25 822360325
- full-build-4-s24 816253066
- odbior-bialystok-dojlidy-stoczni-s25 813216793
- hv-wires-s24 804663286
- dk8-s8-s24 799120117
- codex-g25-anulowanie-s25 772779929
- g25-anulowanie-s25 772616176
- tile-podlaskie-104-127-s25 767908117
- codex-g17-osie-s25 767535632
## Do decyzji lidera
Sprawdzić odbiór produktów. Widziano odrębny rmwt dla tile-podlaskie i zniknięcie rejestracji codex-build12-integ3-s25. Rozważyć archiwizację obu największych katalogów odbioru po weryfikacji kopii (55,39 GB). Skoordynować jedno sprzątanie na dysk i przejrzeć niescalone wyniki. Bez zmian gry, Unity, visual-qa i testów GIS.
