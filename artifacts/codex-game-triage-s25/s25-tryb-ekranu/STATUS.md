# B-162 · Stan prac

- Baza bieżącego main przypięta do `48a16e20fd73b1d8ef07158a6e3c6cee156b8a2c`. Na bazie `Apply` podaje pełne `Pending` do `Commit` przed `OpenConfirm`; `KeepDisplay` nie wykonuje zapisu.
- Następny krok: `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-tryb-ekranu`, a pod slotem `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Lighting clear`.
