# P3 HUD — PASS
Gałąź `codex-hud-p3-s25`, zmiana HUD `b028cc91e`. Grafitowa minimapa wtapia się w deskę. Jasna strzałka zachowuje kierunek, a napis „Klakson” mieści się z zapasem również na 1280×720.
| Pomiar | Przed | Po |
|---|---:|---:|
| Średnia szarość mapy przy clear i overcast, skala 0–255 | 224,3 | 32,7 |
| Ten sam obszar nocą | 32,7 | 32,7 |
| Rozmiar etykiety, jednostki HUD | 20 | 28 |
| Rozmiar przycisku, jednostki HUD | 136×52 | 156×60 |

Pomiar z PNG 1920×1080, ten sam prostokąt 180×150 od (140,770) od lewej góry, średnia Pillow po konwersji RGB do L.
Dowody w `before/` i `after/` — po 9 oryginalnych PNG. Wiersze arkuszy [przed](przed.jpg) i [po](po.jpg) odpowiadają 1280×720, 1920×1080, 2560×1080. Kolumny to clear, night, overcast. [Klakson w skali 1:1](klakson.png).
Oględziny autora i niezależny visual-critic — PASS. Źródłem jest edytor Win64, PC High, kamera DrivingLab z mapą Industrial-C w stałej pozycji. Nie wykonano przebiegu w playerze buildu #11.
[Testy PlayMode GC](PcHudGc0244Tests.xml) — 2/2. Cztery zestawy budżetowe GIS — [63/63 przed](budzety.txt) i [63/63 po](budzety-po.txt).
Pliki gry — DesktopHudLayout.cs, DrivingHud.Desktop.cs, MiniMapView.cs. Generator dowodów — VisualQaRunner.cs. Zapis pracy — STATUS.md.
Odtworzenie na świeżym worktree pod slotem heavy — `pwsh scripts/build-lab.ps1 -SkipAudio -BuildTarget Win64`, następnie ustaw `$env:KAMION_QA_NAV_MATRIX='1'` i uruchom `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Cameras cab-view-b-fov70-hud -Pc -Tier High -BuildTarget Win64 -OutputDir artifacts/codex-hud-p3-s25/replay`.
Następny krok dla lidera — `git diff main...codex-hud-p3-s25` i integracja gałęzi.
