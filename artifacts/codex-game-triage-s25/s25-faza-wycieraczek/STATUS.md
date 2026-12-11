# B-181 · status

- Baza uruchomionego przez lidera worktree to `fc8c85a75`. Sonda .NET z plikiem produkcyjnym odtworzyła po wspólnym starcie fazy Fast 0,78125 oraz 0,859375 i po 13 parkowań. Zapis wejść i pozostałych prób w `proba-przed.log`.
- Następny krok. Dokończyć `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear|overcast` pod slotem heavy, następnie zmienić zegar w `game/Assets/_Project/Vehicle/Runtime/WiperDrive.cs`.
