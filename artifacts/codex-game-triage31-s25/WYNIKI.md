# Fala 31 · codex-game-triage31-s25

Z 42 pozycji B-901–942 w docs/owner/BACKLOG-S28.md wybrano 11 bez otwartych decyzji. Baza a2ff3f385, dobór cbbe885ec, karty 1c45d78ec z końcowym zawężeniem B-904. Wszystkie można uruchomić równolegle. Kolejność poniżej służy przeglądowi przez lidera.

| Kolejność | Karta | Kontrakt obecny w bazie |
|---|---|---|
| 1 | [B-902 · wyłączenie GPS](zadania/b902.md) | B-801 · 5ad614363 |
| 2 | [B-904 · granice paczek](zadania/b904.md) | ADR 0288 (Proposed), RouteLinks, RegionPageCache |
| 3 | [B-937 · powtórny zjazd](zadania/b937.md) | B-401 · d8fc3d268 i B-805 · 7fe7738b9 |
| 4 | [B-907 · integralność zapisu](zadania/b907.md) | B-514 · 197d0c8bf |
| 5 | [B-905 · paragon i wypłata](zadania/b905.md) | D102 |
| 6 | [B-908 · zaległe zdarzenie rampy](zadania/b908.md) | B-319 · 2c7765e48 i D102 |
| 7 | [B-921 · seria dni](zadania/b921.md) | D102 |
| 8 | [B-922 · zarobek na godzinę](zadania/b922.md) | B-705 · 026b29575 i D102 |
| 9 | [B-923 · historia trasy](zadania/b923.md) | B-401 · d8fc3d268 i D102 |
| 10 | [B-912 · stuk siodła](zadania/b912.md) | B-314 · 0cf7f5bd5 i FifthWheel.KingpinLoadLocal |
| 11 | [B-934 · mokre osie](zadania/b934.md) | B-183 · 85d36586e i TireModel |

## Kontrola zakresu

Przed triage 0 kart, po nim 11. Z 44 ścieżek pozostały 43 unikalne (21 istniejących plików produkcyjnych, 11 nowych testów EditMode i 11 .meta). B-904 korzysta z cache B-845 tylko do odczytu. B-912 pobiera sygnał w części CabMechanisms kontrolera. B-913 pozostawiono na później ze względu na wspólny plik z B-840. B-845 i B-840 są już scalone. Dla przyszłej B-906 wykorzystać format odcisku uzgodniony przy odbiorze B-907.

Porównano nazwy plików zapisu z treścią 116 dokumentów fali 30, UI, planu AI, świata runtime, zadań KTL i kierownic. Po korekcie 0 trafień. Wspólna nazwa STATUS.md dotyczy osobnych worktree. Przy scalaniu zachować wszystkie wpisy. Kryteria odbioru zgodne z 11 wierszami S28.

## Dowody i następny krok

Cztery zestawy GIS przez wgpy.cmd (test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge) dały 77/77 w 144,55 s. Log gis.log obok raportu w katalogu dowodów. Zmiany tylko w STATUS.md, zadania/*.md i WYNIKI.md. Bez implementacji, Unity, importu, renderów i pomiarów playera. Gotowość regionów UNVERIFIED.

Lider może zacząć od przydzielenia karty GPS po sprawdzeniu zmian poleceniem `git diff --stat a2ff3f385 codex-game-triage31-s25`. Treść `zadania/b902.md` skopiować do `artifacts/g31-b902-s25/task.md` przed użyciem launchera. Po integracji ponowić EditMode, szczególnie odczyt kwitu B-923 z B-907 i rozliczenia B-905 z B-908.
