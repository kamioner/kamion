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
