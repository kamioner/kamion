# Porządek na dyskach • 18.12.2026

## Wolne przed pomiarem (GB, 10⁹ B)
- C 413.202
- D 154.258
- E 155.697

## 30 największych katalogów (GB logiczne)
Pomiar sekwencyjny bez dowiązań. Library zawiera się w worktree. Aliasy C uwzględniono według lokalizacji fizycznej. Podczas skanu trwały inne prace.

- 203.836 GB — E:\kamion-wt\build12-s25
- 67.417 GB — repo\.claude\worktrees\win-build
- 48.942 GB — E:\kamion-wt\build12-s25\game\Library
- 18.831 GB — repo\.claude\worktrees\win-build\game\Library
- 16.638 GB — repo\artifacts\codex-podlasie-odbior3-s25
- 11.824 GB — repo\.claude\worktrees\agent-a492e5af856a32ed3
- 8.75 GB — E:\kamion-wt\tile-podlaskie-063-098-s25
- 8.484 GB — repo\.claude\worktrees\agent-a1e9a7a0a869fb425
- 8.03 GB — C:\kamion-wt\tile-podlaskie-091-151-s25
- 7.876 GB — E:\kamion-wt\tile-podlaskie-072-081-s25
- 7.834 GB — E:\kamion-wt\tile-podlaskie-089-153-s25
- 7.819 GB — D:\kamion-wt\tile-podlaskie-058-113-s25
- 7.804 GB — C:\kamion-wt\tile-podlaskie-090-148-s25
- 7.798 GB — C:\kamion-wt\tile-podlaskie-115-080-s25
- 7.758 GB — E:\kamion-wt\tile-podlaskie-072-082-s25
- 7.747 GB — repo\.claude\worktrees\tile-podlaskie-090-138-s25
- 7.538 GB — C:\kamion-wt\tile-podlaskie-068-116-s25
- 7.494 GB — repo\.claude\worktrees\tile-podlaskie-101-144-s25
- 7.464 GB — D:\kamion-wt\tile-podlaskie-063-099-s25
- 7.463 GB — D:\kamion-wt\tile-podlaskie-071-086-s25
- 7.395 GB — D:\kamion-wt\tile-podlaskie-066-110-s25
- 7.376 GB — D:\kamion-wt\tile-podlaskie-107-067-s25
- 7.305 GB — repo\.claude\worktrees\tile-podlaskie-060-110-s25
- 6.927 GB — D:\kamion-wt\tile-podlaskie-104-152-s25
- 6.416 GB — E:\kamion-wt\tile-podlaskie-116-080-s25
- 6.41 GB — C:\kamion-wt\tile-podlaskie-106-153-s25
- 6.319 GB — C:\kamion-wt\tile-podlaskie-095-160-s25
- 6.226 GB — repo\.claude\worktrees\tile-bialystok-dojlidy-gorne-s25
- 6.199 GB — C:\kamion-wt\tile-podlaskie-074-079-s25
- 6.058 GB — E:\kamion-wt\tile-podlaskie-058-111-s25

## Worktree i katalogi bez rejestracji
W pierwszym spisie 80 wpisów Git wraz z main. Oba katalogi poza rejestrem były chronione (tile-bialystok-dojlidy-gorne-s25 i tile-podlaskie-116-078-s25). Nie usuwałem katalogów ani gałęzi na tym etapie.

Po skanie trzy zakończone zlecenia przeszły merge-base --is-ancestor względem main, kontrolę kolejek i rmwt -DryRun. Inny proces rozpoczął usuwanie. Pomiary w bajtach, bez zaliczania ich do własnych oszczędności.
- C:\kamion-wt\codex-game-triage65-s25 — 5943037744 B
- D:\kamion-wt\codex-game-triage66-s25 — 5943031949 B
- D:\kamion-wt\codex-game-triage64-s25 — 5943039047 B

## Weryfikacja usunięć i cache
Wszystkie trzy ścieżki triage zniknęły z dysków i rejestru w trakcie równoległego rmwt. git worktree prune -n -v nie wykazał pozostałości. Własne usunięcia worktree i gałęzi — 0.

Automatyczna kontrola odrzuciła usuwanie cache, również pojedynczych plików (blocked by policy). Pozostało 35 790 B w pięciu katalogach .pytest_cache po 7158 B w codex-podlasie-produkty16–20-s25.

W skanie brak cli-try*.log powyżej 50 MB. Brak kwalifikujących się Library, Temp, obj lub __pycache__ w sprawdzonych zakończonych worktree. Globalny cache uv leży poza repo w AppData, więc zgodnie z zakazem pozostawiono go bez zmian. D:\kamion-archive i D:\kamion-backup nie istnieją pod wskazanymi ścieżkami.

### Library (B, wszystkie chronione)
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425\game\Library — 580964730
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3\game\Library — 2878327423
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build\game\Library — 18830890837
- E:\kamion-wt\build12-s25\game\Library — 48942055242

## Bilans końcowy GB • 04:25:15
Zmiana netto obejmuje równoległe zadania. Potwierdzone zwolnienie przez tę sesję wynosi 0 GB na każdym dysku.

| Dysk | Przed | Po | Zmiana wolnego |
|---|---:|---:|---:|
| C | 413.202 | 420.807 | 7.605 |
| D | 154.258 | 136.657 | -17.601 |
| E | 155.697 | 128.288 | -27.409 |

## Decyzje lidera
Sprawdzić odbiór produktów podlaskich i integrację gałęzi przed kolejnym rmwt. Po decyzji o retencji rozważyć archiwizację artifacts/codex-podlasie-odbior3-s25 (16,64 GB). Chronione buildy i ich Library pozostają wyłączone. Brak zmian gry, bez Unity, visual-qa i testów GIS.

## Niescalone lokalne gałęzie z końcowym exit — 160
Stan względem main 6c833b0bec, dopasowanie po nazwie gałęzi w artifacts, także poza rejestrem worktree. Kod wyjścia wymaga oceny przed integracją.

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
- codex-g11-polskie-nazwy-s25 (exit=0)
- codex-g50-b2609-s25 (exit=0)
- codex-g51-b2701-s25 (exit=0)
- codex-g51-b2702-s25 (exit=0)
- codex-g51-b2715-s25 (exit=0)
- codex-g54-b3001-s25 (exit=0)
- codex-g56-b3201-s25 (exit=0)
- codex-g56-b3207-s25 (exit=0)
- codex-g56-b3210-s25 (exit=0)
- codex-g56-b3214-s25 (exit=0)
- codex-g63-b3903-s25 (exit=0)
- codex-g63-b3907-s25 (exit=0)
- codex-podlasie-produkty13-s25 (exit=0)
- codex-podlasie-produkty15-s25 (exit=0)
- codex-podlasie-produkty16-s25 (exit=0)
- codex-podlasie-produkty17-s25 (exit=0)
- codex-podlasie-produkty18-s25 (exit=0)
- codex-podlasie-produkty19-s25 (exit=0)
- codex-podlasie-produkty20-s25 (exit=0)
- codex-podlasie-produkty4-s25 (exit=0)
- codex-podlasie-produkty5-s25 (exit=0)
- codex-podlasie-produkty6-s25 (exit=0)
- codex-podlasie-produkty8-s25 (exit=0)
- codex-podlasie-produkty9-s25 (exit=0)
- codex-post12-integ-s25 (exit=0)
- codex-post12-integ2-s25 (exit=0)
- codex-post12-integ3-s25 (exit=0)
- codex-post12-integ4-s25 (exit=0)
- mistral-review-integration2-s25 (exit=0)
- mistral-review-w20-vqa-s25 (exit=0)
- tile-podlaskie-060-110-s25 (exit=0)
- tile-podlaskie-063-098-s25 (exit=0)
- tile-podlaskie-063-099-s25 (exit=0)
- tile-podlaskie-066-110-s25 (exit=0)
- tile-podlaskie-067-114-s25 (exit=0)
- tile-podlaskie-068-100-s25 (exit=0)
- tile-podlaskie-068-115-s25 (exit=0)
- tile-podlaskie-068-116-s25 (exit=0)
- tile-podlaskie-071-086-s25 (exit=0)
- tile-podlaskie-071-087-s25 (exit=0)
- tile-podlaskie-088-145-s25 (exit=0)
- tile-podlaskie-089-153-s25 (exit=0)
- tile-podlaskie-090-138-s25 (exit=0)
- tile-podlaskie-093-158-s25 (exit=0)
- tile-podlaskie-094-134-s25 (exit=0)
- tile-podlaskie-101-144-s25 (exit=0)
- tile-podlaskie-104-074-s25 (exit=0)
- tile-podlaskie-107-067-s25 (exit=0)

## C:\Users\matma\Documents\Claude\kamion\.claude\worktrees — do 30 największych (GB)

- 67.417 — win-build
- 11.824 — agent-a492e5af856a32ed3
- 8.484 — agent-a1e9a7a0a869fb425
- 7.747 — tile-podlaskie-090-138-s25
- 7.494 — tile-podlaskie-101-144-s25
- 7.305 — tile-podlaskie-060-110-s25
- 6.226 — tile-bialystok-dojlidy-gorne-s25
- 5.822 — codex-g56-b3210-s25
- 5.822 — codex-g56-b3207-s25
- 5.822 — codex-g56-b3214-s25
- 5.798 — tile-podlaskie-104-074-s25
- 5.794 — codex-g54-b3001-s25
- 5.779 — codex-g51-b2715-s25
- 5.779 — codex-g51-b2702-s25
- 5.779 — codex-g51-b2701-s25
- 5.779 — codex-g50-b2609-s25
- 5.778 — codex-podlasie-produkty5-s25
- 5.778 — codex-podlasie-produkty4-s25
- 5.778 — codex-podlasie-produkty8-s25
- 5.778 — codex-podlasie-produkty9-s25
- 5.778 — codex-podlasie-produkty6-s25

## D:\kamion-wt — do 30 największych (GB)

- 7.819 — tile-podlaskie-058-113-s25
- 7.464 — tile-podlaskie-063-099-s25
- 7.463 — tile-podlaskie-071-086-s25
- 7.395 — tile-podlaskie-066-110-s25
- 7.376 — tile-podlaskie-107-067-s25
- 6.927 — tile-podlaskie-104-152-s25
- 5.916 — codex-podlasie-produkty20-s25
- 5.907 — tile-podlaskie-093-158-s25
- 5.905 — codex-podlasie-produkty18-s25
- 5.864 — codex-podlasie-produkty16-s25
- 5.815 — codex-g56-b3201-s25
- 4.754 — codex-post12-integ4-s25
- 4.746 — codex-post12-integ3-s25

## E:\kamion-wt — do 30 największych (GB)

- 203.836 — build12-s25
- 8.75 — tile-podlaskie-063-098-s25
- 7.876 — tile-podlaskie-072-081-s25
- 7.834 — tile-podlaskie-089-153-s25
- 7.758 — tile-podlaskie-072-082-s25
- 6.416 — tile-podlaskie-116-080-s25
- 6.058 — tile-podlaskie-058-111-s25
- 6.036 — tile-podlaskie-118-077-s25
- 6 — tile-podlaskie-092-151-s25
- 5.93 — tile-podlaskie-061-114-s25
- 5.93 — tile-podlaskie-059-113-s25
- 5.878 — codex-podlasie-produkty17-s25
- 5.873 — tile-podlaskie-063-094-s25
- 5.873 — tile-podlaskie-063-095-s25
- 5.873 — tile-podlaskie-094-137-s25
- 5.873 — tile-podlaskie-091-136-s25
- 5.873 — tile-podlaskie-090-136-s25
- 5.873 — tile-podlaskie-089-136-s25
- 5.871 — codex-podlasie-produkty15-s25
- 5.859 — tile-podlaskie-068-115-s25
- 5.859 — tile-podlaskie-067-114-s25
- 5.859 — tile-podlaskie-068-100-s25
- 5.827 — tile-podlaskie-088-145-s25
- 5.816 — codex-podlasie-produkty13-s25
- 5.808 — tile-podlaskie-094-134-s25
- 5.784 — tile-podlaskie-071-087-s25
- 4.949 — codex-g11-polskie-nazwy-s25
- 0 — tile-podlaskie-116-078-s25

## C:\kamion-wt — do 30 największych (GB)

- 8.03 — tile-podlaskie-091-151-s25
- 7.804 — tile-podlaskie-090-148-s25
- 7.798 — tile-podlaskie-115-080-s25
- 7.538 — tile-podlaskie-068-116-s25
- 6.41 — tile-podlaskie-106-153-s25
- 6.319 — tile-podlaskie-095-160-s25
- 6.199 — tile-podlaskie-074-079-s25
- 6.015 — tile-podlaskie-067-121-s25
- 5.952 — tile-podlaskie-074-077-s25
- 5.943 — codex-game-triage65-s25
- 5.938 — codex-podlasie-produkty21-s25
- 5.934 — codex-disk-cleanup37-s25
- 5.93 — tile-podlaskie-085-141-s25
- 5.929 — tile-podlaskie-088-148-s25
- 5.912 — codex-podlasie-produkty19-s25
- 5.89 — codex-g63-b3907-s25
- 5.89 — tile-podlaskie-092-058-s25
- 5.89 — tile-podlaskie-058-112-s25
- 5.88 — codex-g63-b3903-s25

## C:\Users\matma\Documents\Claude\kamion\artifacts — do 30 największych (GB)

- 16.638 — codex-podlasie-odbior3-s25
- 0.495 — tile-podlaskie-072-101-s25
- 0.479 — tile-podlaskie-086-136-s25
- 0.348 — lead-s25
- 0.284 — codex-odbior-g34-g35-s25
- 0.244 — codex-odbior-g34-s25
- 0.231 — codex-build12-petla2-s25
- 0.209 — codex-truck-merge-s25
- 0.206 — neon-paving-s24-out
- 0.206 — fields2-s24
- 0.203 — codex-odbior-g39-g41-s25
- 0.199 — neon-farfield-s24
- 0.198 — codex-b268-s25
- 0.196 — codex-odbior-g45-g47-s25
- 0.192 — codex-b975-s25
- 0.189 — codex-odbior-g42-g44-s25
- 0.188 — codex-odbior-g48-g50-s25
- 0.187 — monument2-s24
- 0.186 — codex-pc-low-ab-s25
- 0.186 — codex-odbior-g51-g53-s25
- 0.181 — codex-odbior-g36-g38-s25
- 0.179 — rut-far-s24
- 0.179 — tykocin-plaza-s24
- 0.179 — codex-b978-s25
- 0.175 — codex-odbior-g21-s25
- 0.175 — codex-backlog-r305-s25
- 0.174 — codex-dash-items-s24
- 0.173 — forest-height-s24
- 0.172 — night-polish-s24
- 0.172 — codex-g5-opor-s25
