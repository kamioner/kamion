# Pomiar dysków • 18.12.2026
GB dziesiętne. Wolne przed pomiarem według Get-PSDrive.
- C 207.398805504 GB
- D 131.91596032 GB
- E 83.193417728 GB
## Największe worktree (63 zmierzonych)
Rozmiar logiczny bez punktów ponownej analizy. Pominięto nazwy chronione. W trakcie pomiaru zmieniał się rejestr Git. W próbie brak lokalnych game/Library, game/Temp i game/obj.
- C codex-g65-b4113-s25 — 5.9572 GB
- C codex-g65-b4115-s25 — 5.9571 GB
- C codex-g65-b4106-s25 — 5.9571 GB
- C codex-g65-b4104-s25 — 5.956 GB
- C codex-g65-b4112-s25 — 5.956 GB
- C codex-g65-b4108-s25 — 5.9555 GB
- C codex-g65-b4102-s25 — 5.9555 GB
- C codex-g65-b4105-s25 — 5.9555 GB
- C codex-g65-b4110-s25 — 5.9555 GB
- C codex-g65-b4114-s25 — 5.9551 GB
- C codex-g65-b4111-s25 — 5.9551 GB
- C codex-g65-b4107-s25 — 5.9551 GB
- C codex-g65-b4109-s25 — 5.9551 GB
- C codex-g65-b4103-s25 — 5.9551 GB
- C codex-game-triage67-s25 — 5.955 GB
- C codex-g66-b4215-s25 — 5.9538 GB
- E codex-g64-b4011-s25 — 5.9538 GB
- D codex-g66-b4214-s25 — 5.9537 GB
- E codex-g64-b4012-s25 — 5.9521 GB
- E codex-g64-b4013-s25 — 5.9521 GB
- E codex-g64-b4015-s25 — 5.9518 GB
- E codex-g65-b4101-s25 — 5.9517 GB
- C codex-g66-b4212-s25 — 5.9517 GB
- D codex-g64-b4010-s25 — 5.9517 GB
- C codex-g64-b4014-s25 — 5.9517 GB
- C codex-g66-b4213-s25 — 5.9517 GB
- C codex-g64-b4009-s25 — 5.9516 GB
- C codex-g66-b4209-s25 — 5.9512 GB
- C codex-g66-b4211-s25 — 5.9491 GB
- C codex-g66-b4210-s25 — 5.9491 GB
## Największe artifacts (3535 zmierzonych)
-  lead-s25 — 0.3479 GB
-  codex-truck-merge-s25 — 0.2087 GB
-  neon-paving-s24-out — 0.2064 GB
-  fields2-s24 — 0.2063 GB
-  codex-odbior-g39-g41-s25 — 0.203 GB
-  neon-farfield-s24 — 0.1985 GB
-  codex-b268-s25 — 0.1978 GB
-  codex-odbior-g45-g47-s25 — 0.1957 GB
-  codex-b975-s25 — 0.1925 GB
-  codex-odbior-g42-g44-s25 — 0.1888 GB
-  codex-odbior-g48-g50-s25 — 0.1876 GB
-  monument2-s24 — 0.1867 GB
-  codex-pc-low-ab-s25 — 0.1862 GB
-  codex-odbior-g51-g53-s25 — 0.1855 GB
-  codex-odbior-g36-g38-s25 — 0.1809 GB
-  rut-far-s24 — 0.1795 GB
-  tykocin-plaza-s24 — 0.1789 GB
-  codex-b978-s25 — 0.1788 GB
-  codex-odbior-g21-s25 — 0.1751 GB
-  codex-backlog-r305-s25 — 0.1746 GB
-  codex-dash-items-s24 — 0.1738 GB
-  forest-height-s24 — 0.1729 GB
-  night-polish-s24 — 0.1723 GB
-  codex-g5-opor-s25 — 0.1716 GB
-  neon-tykocin-facades-s24 — 0.1716 GB
-  forest2-s24 — 0.1708 GB
-  neon-bales-s24 — 0.1705 GB
-  odbior-bialystok-dojlidy-izabelin-s25 — 0.1701 GB
-  codex-b073-tyre-s25 — 0.1683 GB
-  codex-low-trees-s25 — 0.1663 GB
## Worktree
Siedem scalonych z exit=0 (codex-g66-b4209-s25 do b4215) zniknęło z rejestru podczas pomiaru. Przy ponownej kontroli brak kandydatów. Nie usunąłem worktree ani gałęzi. Próbne prune wcześniej obejmowało chroniony wpis, później lista była pusta. Jedyny niezarejestrowany katalog to chroniony tile-bialystok-dojlidy-gorne-s25. D:/kamion-archive i D:/kamion-backup nie znaleziono.
## Późniejsze scalenia i usunięcia przez rmwt.ps1
Rozmiary logiczne z pomiaru przed usunięciem. Sprawdzono czystość Git, junction derived, exit=0, kolejki i merge-base --is-ancestor względem main. Gałęzie zachowano.
- C:\kamion-wt\codex-g64-b4009-s25 — 5951649898 B
- C:\kamion-wt\codex-g64-b4014-s25 — 5951657315 B
- C:\kamion-wt\codex-g65-b4102-s25 — 5955517605 B
- C:\kamion-wt\codex-g65-b4103-s25 — 5955054282 B
- D:\kamion-wt\codex-g64-b4010-s25 — 5951659329 B
- E:\kamion-wt\codex-g64-b4011-s25 — 5953750952 B
- E:\kamion-wt\codex-g64-b4012-s25 — 5952117892 B (Git zakończył usuwanie, katalog i wpis zniknęły, pozostał pusty junction na C:)
## Kolizja i cache
Inny proces czyścił b4013 i b4015. Skan b4013 zgłosił brak katalogu, przy b4015 zatrzymałem swoją zdublowaną serię. Nie zaliczam tych katalogów. Prune odłożone, bo próbny przebieg wskazał trwające usunięcia. Automatyczna kontrola odrzuciła odpięcie martwego junction b4012 i zbiorcze kasowanie cache (blocked by policy). Usunąłem tylko poniższe nieśledzone pliki nodeids. Pozostały pliki opisowe i cache pominięte ze względu na równoległe sprzątanie. Nie znaleziono __pycache__ w skanowanej grupie. uv cache prune nie znalazł zbędnych wpisów. Brak cli-try*.log powyżej 50 MB w pomiarze bez junctionów i nazw chronionych.
- C:\kamion-wt\codex-podlasie-produkty19-s25\.pytest_cache\v\cache\nodeids — 6628 B
- C:\kamion-wt\codex-podlasie-produkty21-s25\.pytest_cache\v\cache\nodeids — 6628 B
- D:\kamion-wt\codex-podlasie-produkty16-s25\.pytest_cache\v\cache\nodeids — 6628 B
- D:\kamion-wt\codex-podlasie-produkty18-s25\.pytest_cache\v\cache\nodeids — 6628 B
- D:\kamion-wt\codex-podlasie-produkty20-s25\.pytest_cache\v\cache\nodeids — 6628 B
- E:\kamion-wt\codex-podlasie-produkty17-s25\.pytest_cache\v\cache\nodeids — 6628 B
