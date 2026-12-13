# B-163 — odzyskanie ustawień PC
Gałąź codex-g2-kopia-ustawien-s25. Baza 49e99845a490cd856d6cfcef67fd4998707821a0, poprawka d4c1ad4a8, rozszerzony pomiar a6bb30231.
PcSettingsStore.cs wybiera cel rotacji przed odczytem kopii. Replace i fallback przenoszą błędny plik do .bad, poprawny do .bak. PcSettingsTests.cs sprawdza restart i zachowanie dodatkowego pola.
Windows x64, prywatne katalogi, nowy magazyn w każdej próbie. Przed 5/10 poprawnych, 3 resety do 60 FPS. Po 10/10, 0 resetów, 8 odczytów 75 FPS i 2 odczyty 120 FPS, schemat 9, future=123 i .bad zachowane.
Odmowa Replace i końcowego Move dawała Defaults, teraz Backup 75. Udany zapis daje File 120.
Dowody before.log, after.log, probe.ps1. Próba .NET instrumentuje źródło w pamięci, zastępuje JsonUtility przez System.Text.Json i symuluje przerwanie wyjątkiem. Fizyczna utrata zasilania UNVERIFIED.
Unity EditMode Win64 31/31 (tests/editmode-20261212-024431.xml), GIS 77/77 w 138,90 s (gis.log). Slot zwolniony, brak ubocznych zmian. git diff --check OK.
VQA High clear/overcast przed i po oraz PNG UNVERIFIED — brak Tractor4x2_TRAKT.prefab. Player Win64 UNVERIFIED — brak lokalnego Kamion.exe, runtime zapisuje w Application.persistentDataPath poza listą zapisu. Nie zmieniano profilu gracza.
Lider po sprawdzeniu PHONE_RUN i zajęciu heavy w pełnym projekcie z izolowanym profilem może uruchomić pwsh scripts/build-windows.ps1 -Run -Scene DrivingLab -Tier High i sprawdzić restart oraz VQA.
Powtórzenie pomiaru z katalogu worktree przez pwsh -NoProfile -File artifacts/s25-g2-kopia-ustawien/probe.ps1 -Before (oczekiwany exit 5), następnie bez -Before (exit 0).
