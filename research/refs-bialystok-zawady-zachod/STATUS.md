Etap 1. Bbox potwierdzony w regions.py. ADR 0375 brak w bazie. Dostępny PBF i manifest ORTO.
Następnie: Get-ChildItem Data/raw/osm
Etap 2. Wyciąg OSM i 30 obejrzanych kadrów ORTO, SHA trzech arkuszy zgodne.
Następnie: Import-Csv research/refs-bialystok-zawady-zachod/osie.csv | Group-Object osm
