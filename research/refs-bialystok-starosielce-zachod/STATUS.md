# Stan prac
Potwierdzono bbox 2048 × 2048 m i PBF 261108. Brak pliku ADR 0369 w git ls-files. Zakres badawczy.
Dalej: git ls-files '*starosielce*' i pomiary PBF.
© OpenStreetMap contributors, ODbL 1.0 https://www.openstreetmap.org/copyright
PBF 261108. Wyciąg obejmuje 371 linii oraz 165 punktów. Kopia miejska bez przecięć w 11 warstwach.
Dalej: `& C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd artifacts/research-bialystok-starosielce-zachod-s25/get.py` (WMS).
Obejrzano 32 kadry Mapillary i 16 wycinków GUGiK, zapisano manifest i SHA-256.
Dalej: `Import-Csv research/refs-bialystok-starosielce-zachod/drogi.csv | Where-Object junction` oraz analiza BDOT.
BDOT10k obejmuje 1740 środków obwiedni. Dodano 17 relacji ograniczeń i 4 wycinki, razem 52 kadry.
Dalej: `Import-Csv research/refs-bialystok-starosielce-zachod/relacje.csv | Group-Object restriction` i kontrola wjazdów.
Opisano 7 osi, 3 place, 14 kamer. Testy budżetowe 77/77.
Dalej: `git diff --check HEAD~4 HEAD` i walidacja SHA-256 manifestu.
Odbiór lokalny 52/52 SHA-256, 6 poprawnych strukturalnie CSV. Raport w artifacts/research-bialystok-starosielce-zachod-s25/WYNIKI.md.
Dalej dla lidera: `Import-Csv research/refs-bialystok-starosielce-zachod/kamery.csv | Where-Object id -eq P1`
