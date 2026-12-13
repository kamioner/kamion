Baza 49e99845a. Naprawiono rozmiar tablicy osi sondy. Low clear/overcast 0,04952675 / 0,040846765 lx, High 0 / 0. Win-x64.
Dalej po korekcie obu pętli: pwsh -File tools/lamp-check/b185-offline.ps1 -OutputDir artifacts/s25-g2-nocna-pula-low/after
Obie ścieżki HLSL ograniczają fade wagą. Testy wag 0/1 i granicy Low/High OK (0 lx).
Dalej: & C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
GIS 77/77, raport gotowy. Unity UNVERIFIED, brak prefabu. Po zwolnieniu PHONE_RUN i uzupełnieniu prefabu lider uruchamia blok z WYNIKI.md.
Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-nocna-pula-low
