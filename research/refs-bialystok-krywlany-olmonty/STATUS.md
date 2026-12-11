Rejestr zgodny z kartą. Brak pliku ADR 0376 w git ls-files. Tylko research.
Dalej: Get-Content Data/SourceManifests/wave-offline-orto-bialystok-krywlany-olmonty.json
PBF wycięty do osm.json. Commons 2 fotografie. Mapillary i Panoramax zwróciły puste listy.
Dalej: & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' -B artifacts/research-bialystok-krywlany-olmonty-s25/b.py
36 obejrzanych kadrów ORTO, 688 rekordów BUBD. Rozbieżność nawierzchni na zachodzie Olmont.
Dalej: & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' -B artifacts/research-bialystok-krywlany-olmonty-s25/k.py
Manifest 38 unikalnych SHA, ORTO 4/4 zgodne. 77 testów zaliczonych, 3 relacje skrętu.
Dalej: Import-Csv research/refs-bialystok-krywlany-olmonty/manifest.csv | Group-Object autor
README i WYNIKI gotowe. 9 kamer, 2 lokalizacje warunkowe, brak 28 zdjęć ulicznych do 30.
Dalej: git diff --stat cebf25f6e~1 HEAD -- research/refs-bialystok-krywlany-olmonty artifacts/research-bialystok-krywlany-olmonty-s25
