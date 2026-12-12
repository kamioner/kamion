ADR 0379. Odtworzono NMT z potwierdzonym SHA-256, zestawiono 24 pary ORTO i grafu. S/E/W mają 6/1/1 par XY. Testy GIS w toku.
Następny krok po testach i przydziale heavy — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region bialystok-bacieczki-dobrzyniewo --check-route
Przygotowano izolowaną kopię wejść pod artifacts w run. Katalogi wyjściowe nie wskazują na wspólne dane. Obejrzano przegląd 24 par.
Następny krok po przydziale heavy — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/odbior-bialystok-bacieczki-dobrzyniewo-s25/run/tools/worldgen/roads/build_world.py --region bialystok-bacieczki-dobrzyniewo --context
GIS 97 PASS, 3 FAIL. Mediana bez kafla 1,38 m, z kaflem 1,37 m. Dwa błędy DW678. Nie zmieniano testów ani danych wspólnych.
Następny krok — pwsh scripts/unity-slot.ps1 -Status -Pool heavy
Raport offline i 24 pary skopiowane. Oczekiwanie na slot. Następny krok — pwsh scripts/unity-slot.ps1 -Status -Pool heavy
Heavy przydzielony. check-route OK 24 węzły. Uzupełniono kopię o Data/Admin po błędzie odczytu PRG. Następny krok — cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/odbior-bialystok-bacieczki-dobrzyniewo-s25/run/tools/worldgen/roads/build_world.py --region bialystok-bacieczki-dobrzyniewo --context
build_world OK 64 GLB, eksport zgodny po parsowaniu. 1 lane_blind_end na trasie. Następny krok — pwsh C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-bacieczki-dobrzyniewo-s25\artifacts\odbior-bialystok-bacieczki-dobrzyniewo-s25/run/scripts/cab-lod0.ps1
PBR High odbudowane i sprawdzone. Brak zdjęcia asphalt_detail_photo. Następny krok — pwsh C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-bacieczki-dobrzyniewo-s25\artifacts\odbior-bialystok-bacieczki-dobrzyniewo-s25/run/scripts/cab-lod0.ps1
Pierwszy import Win64 FAILED (ścieżka metallic_gloss.png). Następny krok — Test-Path K:/game
Import OK Win64 64 chunks, 29 corridor, Low+High. Następny krok — pwsh K:/scripts/visual-qa.ps1 -Scene World_bialystok-bacieczki-dobrzyniewo_High -Tier High -Pc -Lighting clear -BuildTarget Win64 -OutputDir C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-bacieczki-dobrzyniewo-s25\artifacts\odbior-bialystok-bacieczki-dobrzyniewo-s25/clear
