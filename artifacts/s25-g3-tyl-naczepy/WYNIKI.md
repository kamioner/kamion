# B-083 · Tył naczepy — UNVERIFIED
Gałąź codex-g3-tyl-naczepy-s25. Badany HEAD 092d75bec63f9fb220541c5949dbab42acc19908. Kontrola wstępna 6620e2871.
## Co sprawdzono
DrivingLab.unity zawiera lab-trailer-rear. Test-Path game/Assets/_Generated/Truck/Tractor4x2_TRAKT.prefab → False. Brak gotowego zestawu. Unity nie uruchamiano.
TruckExterior.shader ma identyczny obiekt Git b34f0d3b036214889c1a204c85e6760032069c8a na 6da433c56, c4ba86cd503d (#12) i badanym HEAD. Kontrola przez git rev-parse <SHA>:game/Assets/_Project/Rendering/Shaders/TruckExterior.shader.
Wiersze 70, 325–340 i 563–568 potwierdzają domyślną barwę liniową (0,17 / 0,13 / 0,08), film przy progu i bazową szansę zacieku 0,03. Bez zmian w grze.
## Przed i po
Historycznie wg BACKLOG-S21.md B-083 i ADR 0182 liczba kolumn zacieków spadła z 12 do 4, a parametr z 0,08 do 0,03 (WORKING_VALUE). To wynik offline.
Bieżąca próba DrivingLab — 0 PNG przed i 0 po. Widoczność osadu na progu, belce RUPD i ryglach, rytm zacieków oraz czytelność kloszy pozostają UNVERIFIED we wszystkich kadrach. Brak podstaw do PASS/FAIL i oznaczenia wad.
Budżety GIS PASS — 77 testów w 80,98 s, exit 0.
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
## Odbiór przez lidera na gotowym zestawie
Po sprawdzeniu nieobecności PHONE_RUN w centralnym artifacts/locks zająć slot poleceniem `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-tyl-naczepy`. Po udanym zajęciu wykonać w try, zwolnić w finally przez -Release z tym samym Pool i Owner.
`foreach ($l in 'clear','overcast','dusk') { pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Tier High -Lighting $l -Cameras lab-trailer-rear -OutputDir "artifacts/codex-g3-tyl-naczepy-s25/$l" }`
To kadr skośny (DrivingLabSceneBuilder.cs, w. 272). Uzupełnić widok na wprost i zbliżenia obu ujęć. Porównać pełne kadry i detale z M61-FIX P18-121 i P18-182 przy stałej pozie i ekspozycji w obrębie pary.
Sprawdzić ciągłość filmu bez twardych plam, nieregularność smug pod okuciami oraz rozróżnialność świateł. Przy FAIL zaznaczyć miejsca na kopii PNG, zapisać kamerę i warunki, sprawdzić RearGrime w TruckExterior.shader. Zachować barwę.
