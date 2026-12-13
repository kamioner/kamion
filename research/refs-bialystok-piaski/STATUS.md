Sprawdzono gałąź, rejestr 1608–1611, kartę i źródła lokalne. Brak pliku ADR 0366 w tej rewizji.
Następnie: Get-FileHash Data/raw/osm/podlaskie-261108.osm.pbf
PBF → 3624 obiekty liniowe (w tym działka), 1413 punktów, 61 relacji. Miasto 138 obiektów tylko w dowodach. Orto 4096².
Następnie: Import-Csv research/refs-bialystok-piaski/drogi.csv | Where-Object way -eq 389107264
Obejrzano 61 zdjęć. W manifeście 56 różnych SHA-256 z autorstwem i licencją. Pliki w Data/raw/refs/refs-bialystok-piaski.
Następnie: Import-Csv research/refs-bialystok-piaski/manifest.csv | Group-Object licencja
Porównano 9 wycinków i 4 zbliżenia, opisano osie, ograniczenia i zatokę. Budżety 77/77.
Następnie: Import-Csv research/refs-bialystok-piaski/punkty.csv | Where-Object node -eq 3923391801
Dodano 2 miejsca, pomiary łuków, 11 kamer i raport. Odbiór ciężkiego zestawu pozostaje otwarty.
Następnie lider: Get-Content research/refs-bialystok-piaski/README.md
Kontrola wektorów wjazdu od wschodu dała zmianę kursu 88,66°. Poprawiono zaokrąglenie i format.
Następnie: git diff --check HEAD~6 HEAD
