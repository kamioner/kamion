1. Sprawdzono bbox i pobrano OSM oraz ortofoto. Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd Data/raw/refs/refs-dw676-suprasl-03/roads.py
2. Obejrzano 30 zdjęć i trzy wycinki ortofoto. Dalej: Import-Csv research/refs-dw676-suprasl-03/osm.csv | Group-Object typ
3. Porównano A0–A4, opisano szwy i bramy, 77 testów OK. Dalej: git diff --check HEAD~2
4. Raport i kontrola manifestu gotowe. Odbiór: Get-Content artifacts/research-dw676-suprasl-03-s25/WYNIKI.md
