1. PBF 261108 i WMS 4096 px. Rondo poza E, lokalny wycinek osi miasta bez przecięć.
Dalej: Import-Csv research/refs-dw676-suprasl-01/osm.csv | Measure-Object
2. Obejrzano 35 kadrów w polu z Mapillary i 12 z Commons. Dodano 6 WMS.
Dalej: Import-Csv research/refs-dw676-suprasl-01/manifest.csv | Group-Object autor
3. Zweryfikowano 53 sumy, 47 miniatur, dojazdy i relacje. Testy 77/77.
Dalej: Import-Csv research/refs-dw676-suprasl-01/dojazdy.csv | Select-Object way,tagi
