# B-183 · Status

- Baza startowa gałęzi: `fc8c85a75` (triage: `1fae0ade2`). Odczytano kontrakt i ADR-y. W tej bazie odczyt tarcia nie zależy od sygnału pogody. W worktree nie ma zaimportowanego świata regionu.
- Następnie: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter RouteGroundTests` pod slotem heavy.
