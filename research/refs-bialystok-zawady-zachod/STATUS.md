Etap 1. Bbox potwierdzony w regions.py. ADR 0375 brak w bazie. Dostępny PBF i manifest ORTO.
Następnie: Get-ChildItem Data/raw/osm
Etap 2. Wyciąg OSM i 30 obejrzanych kadrów ORTO, SHA trzech arkuszy zgodne.
Następnie: Import-Csv research/refs-bialystok-zawady-zachod/osie.csv | Group-Object osm
Etap 3. 38 kadrów lotniczych, 5 naziemnych, metadane w manifest.csv. Porównanie 8 wycinków z OSM w check.jpg.
Następnie: Import-Csv research/refs-bialystok-zawady-zachod/manifest.csv | Group-Object źródło
Etap 4. README, porównanie OSM/ORTO, 7 kamer, raport, testy 77/77. Brakuje 25 naziemnych zdjęć.
Następnie: Import-Csv research/refs-bialystok-zawady-zachod/osie.csv | Where-Object osm -eq 1226453950
