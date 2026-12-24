# Porządki 24.12.2026
Wolne miejsce w GB dziesiętnych. Zmiana obejmuje równoległe operacje innych procesów. Ostatnia kolumna to suma długości usuniętych plików, bez gwarancji fizycznego odzysku.

Dysk | Przed | Po | Zmiana | Usunięto GB
---|---:|---:|---:|---:
C | 49.334 | 78.231 | +28.898 | 0.007833
D | 83.263 | 76.943 | -6.320 | 0.076638
E | 81.968 | 81.965 | -0.003 | 0.000259

Nie usunięto worktree ani gałęzi. Brak zakończonych scalonych kandydatów w rejestrze. git worktree prune --dry-run bez wpisów. Brak cli-try*.log >50 MB oraz dostępnych cache Pythona i game/Library poza ochroną. uv cache prune usunął 4 pliki (54 B). Brak D:/kamion-archive i D:/kamion-backup.

## Osierocone katalogi i decyzje lidera
- C codex-game-triage126-s25 (0,483 GB) niescalony. tile-bialystok-dojlidy-gorne-s25 chroniony.
- D codex-dwie-usterki-widoku-s25 (8,962 GB przed) scalony. Usunięto część przeniesionej Library. Pozostawiono PackageCache z .meta i katalog z 6936 plikami Assets/_Generated poza drzewem commita. Lider powinien potwierdzić odbiór prywatnych eksportów i metadanych przed likwidacją.
- W trakcie pomiaru z rejestru zniknęły też codex-playmode-ktl-s25, codex-szerokosci-reszta-s25 i chroniony codex-szersze-drogi-s25. Sprawdzić stan prywatnych produktów. Największe oszczędności wymagają decyzji o archiwizacji build12-s25 i win-build.
- Bez Unity, visual-qa i testów GIS. Zmiany dotyczą cache i raportu.

## 30 największych worktree
Rozmiary logiczne w GB przed sprzątaniem, bez junctionów.

- 203.8359 GB — `E:\kamion-wt\build12-s25`
- 67.4166 GB — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build`
- 57.9278 GB — `E:\kamion-wt\codex-oferty-przebudowa-s25`
- 27.1480 GB — `D:\kamion-wt\codex-publikacja13-s25`
- 20.2786 GB — `C:\kamion-wt\codex-szersze-drogi-s25`
- 17.6101 GB — `E:\kamion-wt\codex-ktl-q13-player-s25`
- 13.5148 GB — `E:\kamion-wt\codex-grajewo-build-s25`
- 13.1827 GB — `E:\kamion-wt\codex-ktl-q16-zimny-start-s25`
- 11.8239 GB — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3`
- 11.4646 GB — `D:\kamion-wt\codex-ktl-q15-ladowanie-s25`
- 11.4626 GB — `E:\kamion-wt\codex-ktl-q14-knyszyn-s25`
- 11.2811 GB — `D:\kamion-wt\codex-ktl-odbior-unity-s25`
- 10.3180 GB — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25`
- 10.2017 GB — `D:\kamion-wt\codex-siatki-pomiar-s25`
- 9.3958 GB — `D:\kamion-wt\codex-ktl-q5-19-s25`
- 9.3356 GB — `E:\kamion-wt\codex-main-unity4-s25`
- 8.9624 GB — `D:\kamion-wt\codex-dwie-usterki-widoku-s25`
- 8.7688 GB — `E:\kamion-wt\codex-ktl-q12-obraz-s25`
- 8.4841 GB — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425`
- 8.3533 GB — `C:\kamion-wt\codex-ktl-profile-drog-s25`
- 8.0255 GB — `C:\kamion-wt\tile-podlaskie-062-099-s25`
- 7.9653 GB — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-090-138-s25`
- 7.8965 GB — `E:\kamion-wt\tile-podlaskie-089-153-s25`
- 7.7534 GB — `C:\kamion-wt\tile-podlaskie-088-151-s25`
- 7.7449 GB — `E:\kamion-wt\tile-podlaskie-091-136-s25`
- 7.6332 GB — `C:\kamion-wt\tile-podlaskie-062-099-r2-s25`
- 7.3853 GB — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-22-s25`
- 7.3731 GB — `D:\kamion-wt\tile-podlaskie-067-106-r2-s25`
- 7.3320 GB — `D:\kamion-wt\tile-podlaskie-079-085-r2-s25`
- 7.1762 GB — `D:\kamion-wt\tile-podlaskie-063-107-r2-s25`

## 30 największych artifacts
Rozmiary logiczne w GB przed sprzątaniem, bez junctionów.

- 29.1133 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-oferty-przebudowa-s25`
- 13.5017 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-kafle-przebudowa12-s25`
- 4.9348 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-dw669-publikacja-s25`
- 4.5864 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity-s25`
- 3.1575 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-przeglad-szerokosci3-s25`
- 2.8805 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-siatki-integracja-s25`
- 2.4289 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-bramy-dw669-s25`
- 2.4185 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity2-s25`
- 2.2243 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-petla-odbior3-s25`
- 1.8253 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-limity-predkosci-s25`
- 1.0750 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-tekstury-wspolne-s25`
- 0.9790 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-115-077-s25`
- 0.9039 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q10-odbior-s25`
- 0.7568 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q5-02-s25`
- 0.7552 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-dojazd-do-doku-s25`
- 0.7237 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-siatki-pomiar-s25`
- 0.6467 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-097-122-r2-s25`
- 0.4950 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-072-101-s25`
- 0.4788 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-086-136-s25`
- 0.3974 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity4-s25`
- 0.3666 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q4-05-s25`
- 0.3544 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25`
- 0.3141 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-grajewo-naprawa-s25`
- 0.2334 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q15-ladowanie-s25`
- 0.2140 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-disk-cleanup73-s25`
- 0.2087 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-truck-merge-s25`
- 0.2064 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\neon-paving-s24-out`
- 0.2063 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\fields2-s24`
- 0.2030 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-g39-g41-s25`
- 0.1985 GB — `C:\Users\matma\Documents\Claude\kamion\artifacts\neon-farfield-s24`

## game/Library w worktree
Rozmiary logiczne w GB przed sprzątaniem, bez junctionów.

- 48.9421 GB — `E:\kamion-wt\build12-s25\game\Library`
- 18.8309 GB — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build\game\Library`
- 2.8783 GB — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3\game\Library`
- 2.7054 GB — `E:\kamion-wt\codex-main-unity4-s25\game\Library`
- 0.5810 GB — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425\game\Library`
- 0.0069 GB — `C:\kamion-wt\codex-playmode-ktl-s25\game\Library`

## Niescalone z exit= w badanych katalogach (103)
Kod zakończenia nie przesądza o jakości wyniku.
- codex-etap3-plan-s25 (exit=0)
- codex-g11-polskie-nazwy-s25 (exit=0)
- codex-g121-b9712-s25 (exit=0)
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
- codex-g70-b4614-s25 (exit=0)
- codex-g71-b4703-s25 (exit=0)
- codex-g80-b5601-s25 (exit=0)
- codex-g91-b6703-s25 (exit=0)
- codex-game-triage126-s25 (exit=0)
- codex-grajewo-build-s25 (exit=0)
- codex-ktl-eksport-001-s25 (exit=0)
- codex-ktl-eksport-002-s25 (exit=0)
- codex-ktl-eksport-004-s25 (exit=0)
- codex-ktl-eksport-007-s25 (exit=0)
- codex-ktl-eksport-008-s25 (exit=0)
- codex-ktl-eksport-010-s25 (exit=0)
- codex-ktl-eksport-012-s25 (exit=0)
- codex-ktl-eksport-014-s25 (exit=0)
- codex-ktl-eksport-016-s25 (exit=0)
- codex-ktl-eksport-018-s25 (exit=0)
- codex-ktl-eksport-020-s25 (exit=0)
- codex-ktl-eksport-027-s25 (exit=0)
- codex-ktl-eksport-030-s25 (exit=0)
- codex-ktl-eksport-031-s25 (exit=0)
- codex-ktl-eksport-032-s25 (exit=0)
- codex-ktl-eksport-033-s25 (exit=0)
- codex-ktl-eksport-034-s25 (exit=0)
- codex-ktl-eksport-035-s25 (exit=0)
- codex-ktl-eksport-036-s25 (exit=0)
- codex-ktl-eksport-037-s25 (exit=0)
- codex-ktl-eksport-038-s25 (exit=0)
- codex-ktl-eksport-039-s25 (exit=0)
- codex-ktl-eksport-040-s25 (exit=0)
- codex-ktl-eksport-042-s25 (exit=0)
- codex-ktl-luki-naprawa-s25 (exit=1)
- codex-ktl-odbior-unity-s25 (exit=0)
- codex-ktl-profile-drog-s25 (exit=0)
- codex-ktl-q11-las-szwy-s25 (exit=0)
- codex-ktl-q12-obraz-s25 (exit=0)
- codex-ktl-q13-player-s25 (exit=0)
- codex-ktl-q14-knyszyn-s25 (exit=0)
- codex-ktl-q15-ladowanie-s25 (exit=0)
- codex-ktl-q16-zimny-start-s25 (exit=0)
- codex-ktl-q5-19-s25 (exit=0)
- codex-oferty-przebudowa-s25 (exit=0)
- codex-petla-fix-01-s25 (exit=0)
- codex-playmode-ktl-s25 (exit=0)
- codex-podlasie-produkty57-s25 (exit=0)
- codex-post12-integ3-s25 (exit=0)
- codex-post12-integ4-s25 (exit=0)
- codex-publikacja13-s25 (exit=0)
- codex-siatki-pomiar-s25 (exit=0)
- codex-siatki-wspolne-s25 (exit=0)
- codex-slepe-pasy-s25 (exit=0)
- codex-szerokosci-reszta-s25 (exit=0)
- grok-przeglad-tekstury-s25 (exit=0)
- helium-budynki-na-jezdni-s25 (exit=0)
- helium-dzialki-szybkosc-s25 (exit=0)
- helium-ktl-092-092-s25 (exit=0)
- helium-ktl-droga-teren-s25 (exit=0)
- helium-starty-ofert-s25 (exit=0)
- helium-strzalki-pasow-s25 (exit=0)
- helium-znaki-miejsca-s25 (exit=0)
- helium-znaki-naprawa-s25 (exit=0)
- mistral-backlog-stan-s25 (exit=0)
- mistral-domy-na-drodze-s25 (exit=0)
- mistral-limity-tras-s25 (exit=0)
- mistral-place-odbioru-s25 (exit=0)
- mistral-runnery-net-s25 (exit=0)
- mistral-start-kursu-przeglad-s25 (exit=0)
- mistral-szerokosc-poprawki-s25 (exit=0)
- mistral-szerokosc-poprawki2-s25 (exit=0)
- mistral-waskie-drogi-pomiar-s25 (exit=0)
- mistral-zatrzymania-obrazu-s25 (exit=0)
- mistral-zdjecia-kafli-a-s25 (exit=0)
- mistral-zdjecia-kafli-b-s25 (exit=0)
- mistral-zdjecia-kafli-c-s25 (exit=0)
- mistral-znaki-oferty-s25 (exit=3)
- mistral-znaki-poprawki-s25 (exit=0)
- opus-przeglad-dzialki-s25 (exit=3)
- tile-dk65-grajewo-22-s25 (exit=0)
- tile-dk65-grajewo-23-s25 (exit=3)
- tile-podlaskie-062-099-r2-s25 (exit=0)
- tile-podlaskie-062-099-s25 (exit=0)
- tile-podlaskie-063-107-r2-s25 (exit=0)
- tile-podlaskie-067-106-r2-s25 (exit=0)
- tile-podlaskie-069-118-s25 (exit=0)
- tile-podlaskie-079-085-r2-s25 (exit=0)
- tile-podlaskie-088-151-s25 (exit=0)
- tile-podlaskie-089-153-s25 (exit=0)
- tile-podlaskie-090-138-s25 (exit=0)
- tile-podlaskie-091-136-s25 (exit=0)
- tile-podlaskie-104-151-r2-s25 (exit=0)

## Usunięte cache w bajtach
- 253213 — `C:\kamion-wt\codex-g63-b3903-s25\artifacts\codex-g63-b3903-s25\proba\obj`
- 253154 — `C:\kamion-wt\codex-g63-b3907-s25\artifacts\codex-g63-b3907-s25\proba\obj`
- 197157 — `C:\kamion-wt\codex-g70-b4614-s25\artifacts\codex-g70-b4614-s25\proba\obj`
- 267302 — `C:\kamion-wt\codex-g80-b5601-s25\artifacts\codex-g80-b5601-s25\proba\obj`
- 98257 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g121-b9712-s25\artifacts\codex-g121-b9712-s25\obj`
- 445138 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g121-b9712-s25\artifacts\codex-g121-b9712-s25\proba\obj`
- 255900 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g50-b2609-s25\artifacts\codex-g50-b2609-s25\proba\obj`
- 248721 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g51-b2701-s25\artifacts\codex-g51-b2701-s25\proba\obj`
- 249871 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g51-b2702-s25\artifacts\codex-g51-b2702-s25\proba\obj`
- 251837 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g51-b2715-s25\artifacts\codex-g51-b2715-s25\proba\obj`
- 252436 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g54-b3001-s25\artifacts\codex-g54-b3001-s25\proba\obj`
- 252217 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g56-b3207-s25\artifacts\codex-g56-b3207-s25\proba\obj`
- 253381 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g56-b3210-s25\artifacts\codex-g56-b3210-s25\proba\obj`
- 251541 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g56-b3214-s25\artifacts\codex-g56-b3214-s25\proba\obj`
- 173614 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\about-runner\Tests\obj`
- 200349 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\audio\wiper-runner\obj`
- 276398 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\clock-runner\obj`
- 227525 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\controls-runner\Tests\obj`
- 238834 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\hud-runner\Tests\obj`
- 174229 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\lamp-check\obj`
- 259188 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\loop-runner\Tests\obj`
- 243099 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\nav-runner\Runner\obj`
- 175880 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\nav-runner\Sim\obj`
- 358459 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\nav-runner\Tests\obj`
- 220053 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\physics-runner\Runner\obj`
- 495156 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\physics-runner\Sim\obj`
- 440565 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\physics-runner\Tests\obj`
- 205683 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\rendering\cloud-tile-runner\obj`
- 133614 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\spawn-runner\Sim\obj`
- 198315 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\spawn-runner\Tests\obj`
- 281876 — `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25\tools\tilelab\MarginAudit\obj`
- 90435 — `D:\kamion-wt\codex-g56-b3201-s25\artifacts\codex-g56-b3201-s25\proba\obj`
- 253663 — `D:\kamion-wt\codex-g91-b6703-s25\artifacts\codex-g91-b6703-s25\proba\obj`
- 310978 — `D:\kamion-wt\codex-post12-integ3-s25\artifacts\codex-post12-integ3-s25\b177-proba\obj`
- 259458 — `E:\kamion-wt\codex-g71-b4703-s25\artifacts\codex-g71-b4703-s25\proba\obj`
- 187717 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\PackageManager`
- 0 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\PreviousActionData.bin`
- 0 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\PreviousActionStack.bin`
- 4300 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\SceneVisibilityState.asset`
- 35493668 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\ScriptAssemblies`
- 24781 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\ScriptMapper`
- 6364040 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\ShaderCache`
- 36864 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\ShaderCache.db`
- 33554432 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\SourceAssetDB`
- 65664 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\SourceAssetDB-lock`
- 3176 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\SpriteAtlasDatabase.asset`
- 248142 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\Style.catalog`
- 0 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\TempArtifacts`
- 0 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\UndoData.bin`
- 0 — `D:\kamion-wt\codex-dwie-usterki-widoku-s25\artifacts\codex-dwie-usterki-widoku-s25\UnityCache\UndoStack.bin`
