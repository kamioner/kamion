Sprawdzono gałąź, rejestr 1608–1611, kartę i źródła lokalne. Brak pliku ADR 0366 w tej rewizji.
Następnie: Get-FileHash Data/raw/osm/podlaskie-261108.osm.pbf
PBF → 3624 obiekty liniowe (w tym działka), 1413 punktów, 61 relacji. Miasto 138 obiektów tylko w dowodach. Orto 4096².
Następnie: Import-Csv research/refs-bialystok-piaski/drogi.csv | Where-Object way -eq 389107264
Obejrzano 61 zdjęć. W manifeście 56 różnych SHA-256 z autorstwem i licencją. Pliki w Data/raw/refs/refs-bialystok-piaski.
Następnie: Import-Csv research/refs-bialystok-piaski/manifest.csv | Group-Object licencja
