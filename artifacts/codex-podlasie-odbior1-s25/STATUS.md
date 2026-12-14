Inwentaryzacja 01–08. 104-095 ma tylko sources.authored.json, 105-093 bez generated. Dostępne prywatne źródła dla obu.
Dalej: uv run --no-project python artifacts/codex-podlasie-odbior1-s25/archive.py
Kopie SHA poza worktree. 1040 GLB zgodnych. Sprawdzić overrides.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/qa/seams.py --tiles bialystok-dojlidy-zabludowska,podlaskie-104-096,podlaskie-104-095,podlaskie-105-095,podlaskie-105-094,podlaskie-105-093,podlaskie-106-093,podlaskie-106-092,podlaskie-106-091
Szwy z prywatnym 104-095: 8/51, 0 FAIL, 1 UWAGA. SHA overrides po LF zgodne. Po zapisie JSON i MD konsola cp1250 odrzuciła deltę, poprawiono UTF-8.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
77 testów PASS, materiały High gotowe bez opcjonalnego zdjęcia asfaltu.
Dalej: pwsh artifacts/codex-podlasie-odbior1-s25/unity.ps1
Import Win64 8/8. VQA 1860 PNG, 28/32 przebiegów kompletnych. Powtórzone way-129260235-1 na 106-091. Slot zwolniony i QualitySettings przywrócone.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-podlasie-odbior1-s25/audit.py
BDOT 2002, 2653/2653 punktów High i Low. Obejrzano zestawienia orto i VQA, statystyki 1864 renderów.
Dalej: Get-Content artifacts/codex-podlasie-odbior1-s25/WYNIKI.md
Raport WYNIKI.md, 2 PASS, 6 DO POPRAWY. 0 FAIL na szwach, 4 przebiegi z nadpisaniem kamery.
Dalej: Get-ChildItem C:\Users\matma\Documents\Claude\kamion\artifacts\codex-podlasie-odbior1-s25/podlaskie-???-???.csv | Import-Csv | Where-Object checkout -eq missing
