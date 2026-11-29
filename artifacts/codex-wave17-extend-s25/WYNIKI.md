# Fala 17 — raport dla lidera

- Gałąź `codex-wave17-extend-s25`. Commit skryptów i instrukcji `51c5f2abd`.
- Regeneracja 1 → 4 kafle, 1 → 2 łańcuchy, 2 → 6 kamer. Plan High clear/overcast obejmuje 8 → 24 PNG w obu fazach razem. Finał i reimport obejmują 54 kafle.
- D: `bialystok-industrial-c` → `tykocin` (1867 s build, 2622 s razem). B: `dk65-01` → `dk8-s8-jeroniki` (1899 s build, 2615 s razem). To sumy historyczne z inwentarza fali 16. W Jeronikach wybrano `route_s0159` na jezdni S8. `s8_corner_eye` znajduje się w `dk65-01`.
- Zmieniono `queue.csv`, `common.ps1`, `chain.ps1`, `commit.ps1`, `prepare.ps1`, `final.ps1`, `vqa.ps1` i `README.md` fali 17 oraz `STATUS.md`.
- Dowody obok raportu: `whatif.log` (9/9, w tym 4 kafle i 2 łańcuchy), `budgets.log` (62/62), `static-checks.log` (składnia i czasy). Regeneracja, Unity, reimport i odbiór PNG przed/po pozostają do wykonania przez lidera.

Po integracji gałęzi wykonaj poniższe polecenia. Szczegółowa kolejność i kryteria odbioru są w `artifacts/regen-wave-17-s25/README.md`.

```powershell
pwsh -NoProfile -File scripts/new-agent-worktree.ps1 -Name regen-wave-17-s25 -Base main
Set-Location .claude/worktrees/regen-wave-17-s25
pwsh -NoProfile -File artifacts/regen-wave-17-s25/prepare.ps1
pwsh -NoProfile -File artifacts/regen-wave-17-s25/chain.ps1 -Chain D # terminal 1 po obejrzeniu bazy
pwsh -NoProfile -File artifacts/regen-wave-17-s25/chain.ps1 -Chain B # terminal 2 równolegle, ten sam worktree
pwsh -NoProfile -File artifacts/regen-wave-17-s25/final.ps1 # po zakończeniu obu łańcuchów
pwsh -NoProfile -File artifacts/regen-wave-17-s25/reimport-all.ps1 # po obejrzeniu PNG i zamknięciu Unity
```
