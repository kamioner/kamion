# Porządki 17.12.2026 — codex-disk-cleanup35-s25

Wolne przed pomiarem w GiB (C, D, E) — 82,194 / 55,443 / 38,548.
Pierwszy odczyt obejmował 147 katalogów fizycznych, w tym 38 kandydatów po filtrach. Brak osieroconych katalogów w tej próbie. Aliasów nie sumuję. W trakcie pomiaru inne procesy usuwają worktree i tworzą nowe. Widziano też niezależne rmwt dla tile-podlaskie oraz zniknięcie rejestracji codex-build12-integ3-s25. Lider powinien sprawdzić odbiór.
## Usunięte przez to zadanie po DryRun, kontroli statusu, kolejek, junction i scalenia
- D:\kamion-wt\codex-g60-b3615-s25 — 5854210179 B
- C:\kamion-wt\codex-g60-b3612-s25 — 5854661839 B
- C:\kamion-wt\codex-g60-b3613-s25 — 5854661282 B
- C:\kamion-wt\codex-g60-b3614-s25 — 5854676277 B
## Cache i logi
Po kontroli Git i wykluczeniu linków oraz .meta usunięto poniższe katalogi (bajty). W dozwolonych artifacts brak cli-try*.log > 50 MB. Cache uv jest poza repo w AppData, więc zostaje.
- 7158 D:\kamion-wt\codex-podlasie-produkty14-s25\.pytest_cache
- 432801 D:\kamion-wt\codex-podlasie-produkty14-s25\tests\gis\__pycache__
- 28486 D:\kamion-wt\codex-podlasie-produkty14-s25\tools\worldgen\__pycache__
- 18087 D:\kamion-wt\codex-podlasie-produkty14-s25\tools\worldgen\qa\__pycache__
- 1100203 D:\kamion-wt\codex-podlasie-produkty14-s25\tools\worldgen\roads\__pycache__
- 2691290 D:\kamion-wt\codex-podlasie-produkty14-s25\tools\worldgen\streetscape\__pycache__
- 67324 D:\kamion-wt\codex-podlasie-produkty14-s25\tools\worldgen\terrain_mesh\__pycache__
## Kolejne potwierdzone usunięcia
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
