Baza 49e99845a490cd856d6cfcef67fd4998707821a0. Próba .NET z odmową Replace, dwa restarty Defaults, 4/6 naruszeń łącznie z diagnostyką.
Następnie po zmianie rotacji: pwsh -NoProfile -File artifacts/s25-g2-kopia-ustawien/probe.ps1
Rotacja do .bad dla uszkodzonego pliku, test EditMode i 6/6 prób .NET OK. Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-kopia-ustawien
GIS exit 0. Następnie w zajętym slocie heavy: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.PcSettingsTests
GIS 77/77, EditMode Win64 31/31. Slot zwolniony, brak zmian ubocznych. Następnie: pwsh -NoProfile -File artifacts/s25-g2-kopia-ustawien/probe.ps1
Rozszerzona próba Windows x64 przed/po: 5/10 → 10/10, odmowa końcowego Move odtwarza 75 FPS. Następnie: git diff --check 49e99845a HEAD
Raport gotowy. Lider: git diff 49e99845a...codex-g2-kopia-ustawien-s25 -- game/Assets/_Project
