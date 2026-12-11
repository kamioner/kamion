1. PBF 261108 i WMS 4096 px. Rondo poza E, lokalny wycinek osi miasta bez przecięć.
Dalej: Import-Csv research/refs-dw676-suprasl-01/osm.csv | Measure-Object
2. Obejrzano 35 kadrów w polu z Mapillary i 12 z Commons. Dodano 6 WMS.
Dalej: Import-Csv research/refs-dw676-suprasl-01/manifest.csv | Group-Object autor
3. Zweryfikowano 53 sumy, 47 miniatur, dojazdy i relacje. Testy 77/77.
Dalej: Import-Csv research/refs-dw676-suprasl-01/dojazdy.csv | Select-Object way,tagi
4. Pakiet i raport gotowe. 3 relacje ograniczeń, 8 przecięć W, 11 kamer. Odbiór lidera.
Dalej: Get-Content -Encoding utf8 artifacts/research-dw676-suprasl-01-s25/WYNIKI.md
